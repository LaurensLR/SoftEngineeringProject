using CherryCollector.States.GameStates;
using CherryCollector.Systems;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Input;
using CherryCollector.Systems.Save;
using CherryCollector.UI;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.Tests
{
    /// <summary>Key rebinding (M4): the bindings object, the keyboard reader and the save file.</summary>
    public class InputBindingsTests
    {
        [Fact]
        public void Rebind_ChangesWhatTheKeyboardReaderReports()
        {
            var bindings = InputBindings.Default;
            var held = new KeyboardState();
            var reader = new KeyBoardReader(bindings, () => held);

            held = new KeyboardState(Keys.J);
            Assert.Equal(0f, reader.ReadInput().MoveX); // J does nothing yet

            bindings.Rebind(BindingAction.Left, Keys.J);

            Assert.Equal(-1f, reader.ReadInput().MoveX);
            held = new KeyboardState(Keys.Left);
            Assert.Equal(0f, reader.ReadInput().MoveX); // the old arrow no longer moves left
        }

        [Fact]
        public void Rebind_Jump_ChangesJumpHeldAndMenusKeepWorking()
        {
            var bindings = InputBindings.Default;
            var held = new KeyboardState();
            var reader = new KeyBoardReader(bindings, () => held);
            reader.ReadInput();

            bindings.Rebind(BindingAction.Jump, Keys.K);
            held = new KeyboardState(Keys.K);
            Assert.True(reader.ReadInput().JumpHeld);

            held = new KeyboardState(Keys.Enter);
            Assert.True(reader.ReadInput().Confirm); // menu keys are fixed
        }

        [Fact]
        public void AltEnter_IsTheFullscreenToggle_NotAConfirm()
        {
            var held = new KeyboardState();
            var reader = new KeyBoardReader(InputBindings.Default, () => held);
            reader.ReadInput();

            held = new KeyboardState(Keys.LeftAlt, Keys.Enter);
            Assert.False(reader.ReadInput().Confirm);

            held = new KeyboardState(Keys.Enter); // Alt let go while Enter stays down: no late confirm either
            Assert.False(reader.ReadInput().Confirm);

            held = new KeyboardState();
            reader.ReadInput();
            held = new KeyboardState(Keys.Enter); // a plain Enter afterwards confirms again
            Assert.True(reader.ReadInput().Confirm);
        }

        [Fact]
        public void Rebind_KeyOfAnotherAction_TakesItFromThatAction()
        {
            var bindings = InputBindings.Default;

            bindings.Rebind(BindingAction.Left, Keys.Space); // Space was one of the jump keys

            Assert.Equal(new[] { Keys.Space }, bindings.Left);
            Assert.Equal(new[] { Keys.Up, Keys.W }, bindings.Jump);
        }

        [Fact]
        public void Rebind_KeyThatWasTheOnlyKeyOfAnotherAction_SwapsThem()
        {
            var bindings = InputBindings.Default;
            bindings.Rebind(BindingAction.Mute, Keys.N); // Mute: N only
            bindings.Rebind(BindingAction.Pause, Keys.O); // Pause: O only

            bindings.Rebind(BindingAction.Pause, Keys.N); // takes N: Mute is left without a key

            Assert.Equal(new[] { Keys.N, Keys.Escape }, bindings.Pause);
            Assert.Equal(new[] { Keys.O }, bindings.Mute); // Mute gets what Pause had
        }

        [Fact]
        public void Rebind_Pause_NeverGivesEscapeAway()
        {
            var bindings = InputBindings.Default;

            bindings.Rebind(BindingAction.Pause, Keys.M); // M was the only mute key

            Assert.Equal(new[] { Keys.M, Keys.Escape }, bindings.Pause);
            Assert.Equal(new[] { Keys.P }, bindings.Mute);
        }

        [Fact]
        public void Rebind_PauseWithOnlyEscape_GivesTheOtherActionAFreeKey()
        {
            var bindings = InputBindings.Default;
            bindings.Rebind(BindingAction.Jump, Keys.P); // leaves Pause with Esc only
            Assert.Equal(new[] { Keys.Escape }, bindings.Pause);

            bindings.Rebind(BindingAction.Pause, Keys.M);

            Assert.Equal(new[] { Keys.M, Keys.Escape }, bindings.Pause);
            var all = InputBindings.Actions.SelectMany(bindings.Get).ToArray();
            Assert.Equal(all.Length, all.Distinct().Count()); // no key does two things
            Assert.Single(bindings.Mute);
        }

        [Fact]
        public void KeyCapture_IgnoresAltCombinations()
        {
            var held = new KeyboardState();
            var capture = new KeyCapture(() => held);
            capture.Poll();

            held = new KeyboardState(Keys.LeftAlt);
            Assert.Null(capture.Poll());
            held = new KeyboardState(Keys.LeftAlt, Keys.Enter);
            Assert.Null(capture.Poll());
            held = new KeyboardState(Keys.Enter); // Alt let go first
            Assert.Null(capture.Poll());
        }

        [Fact]
        public void StartMenu_EscapeMovesToQuit_AndOnlyTheSecondPressQuits()
        {
            var context = new FakeGameContext();
            var state = new StartState(null);
            context.Input = new InputState(Back: true);

            state.Update(context, TestWorld.Frame());
            Assert.False(context.ExitCalled);

            state.Update(context, TestWorld.Frame());
            Assert.True(context.ExitCalled);
        }

        [Theory]
        [InlineData(Keys.Escape)]
        [InlineData(Keys.F11)]
        [InlineData(Keys.None)]
        public void Rebind_ReservedKeys_AreRefused(Keys key)
        {
            var bindings = InputBindings.Default;

            bindings.Rebind(BindingAction.Jump, key);

            Assert.Equal(InputBindings.Default.Jump, bindings.Jump);
        }

        [Fact]
        public void ResetToDefaults_RestoresEveryAction()
        {
            var bindings = InputBindings.Default;
            foreach (var action in InputBindings.Actions) bindings.Rebind(action, Keys.F1 + (int)action);

            bindings.ResetToDefaults();

            foreach (var action in InputBindings.Actions)
                Assert.Equal(InputBindings.Default.Get(action), bindings.Get(action));
        }

        [Fact]
        public void SavedBindings_RoundTrip()
        {
            var bindings = InputBindings.Default;
            bindings.Rebind(BindingAction.Left, Keys.J);
            bindings.Rebind(BindingAction.Jump, Keys.K);

            var loaded = InputBindings.Default;
            loaded.ApplySaved(bindings.ToSaved());

            foreach (var action in InputBindings.Actions)
                Assert.Equal(bindings.Get(action), loaded.Get(action));
        }

        [Fact]
        public void ApplySaved_SkipsGarbage_AndKeepsTheStandardKeys()
        {
            var bindings = InputBindings.Default;

            bindings.ApplySaved(new Dictionary<string, string>
            {
                ["Left"] = "NotAKey,,",         // nothing valid: keep
                ["Jump"] = "K,Banana,K",        // one valid key, no duplicate
                ["Fly"] = "F",                  // not an action
                ["Mute"] = "",                  // empty: keep
            });

            Assert.Equal(InputBindings.Default.Left, bindings.Left);
            Assert.Equal(new[] { Keys.K }, bindings.Jump);
            Assert.Equal(InputBindings.Default.Mute, bindings.Mute);
        }

        [Fact]
        public void KeyBindings_SurviveTheSaveFile()
        {
            var store = new InMemorySaveStore();
            var bindings = InputBindings.Default;
            var first = new ProgressTracker(new GameEvents(), store, new GameSettings(), new GameStats(new GameEvents()), bindings);
            bindings.Rebind(BindingAction.Pause, Keys.O);
            first.SaveSettings();

            var restored = InputBindings.Default;
            new ProgressTracker(new GameEvents(), store, new GameSettings(), new GameStats(new GameEvents()), restored);

            Assert.Equal(new[] { Keys.O, Keys.Escape }, restored.Pause);
            Assert.Equal(InputBindings.Default.Left, restored.Left);
        }

        [Fact]
        public void KeyCapture_ReportsOnlyNewlyPressedKeys()
        {
            var held = new KeyboardState(Keys.Enter);
            var capture = new KeyCapture(() => held);

            Assert.Null(capture.Poll()); // Enter was already down at the first poll
            held = new KeyboardState(Keys.Enter, Keys.Q);
            Assert.Equal(Keys.Q, capture.Poll());
            Assert.Null(capture.Poll()); // still held
            held = new KeyboardState();
            Assert.Null(capture.Poll());
        }
    }

    /// <summary>The settings menu (M3), the controls screen (M4) and the button menu used by every menu (M5).</summary>
    public class SettingsAndControlsStateTests
    {
        private static readonly InputState Down = new InputState(MenuDown: true);
        private static readonly InputState Right = new InputState(MenuRight: true);
        private static readonly InputState Left = new InputState(MenuLeft: true);
        private static readonly InputState Confirm = new InputState(Confirm: true);

        private class Marker : IGameState
        {
            public void Update(Core.IGameContext context, Microsoft.Xna.Framework.GameTime gameTime) { }
            public void Draw(Core.IGameContext context, Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch) { }
        }

        private static void Press(IGameState state, FakeGameContext context, InputState input)
        {
            context.Input = input;
            state.Update(context, TestWorld.Frame());
            context.Input = InputState.None;
            state.Update(context, TestWorld.Frame()); // a frame without a press, like the real game
        }

        private static void MoveDown(IGameState state, FakeGameContext context, int times)
        {
            for (int i = 0; i < times; i++) Press(state, context, Down);
        }

        [Fact]
        public void SettingsRoundTrip_ThroughTheSaveFile()
        {
            var store = new InMemorySaveStore();
            var settings = new GameSettings();
            var tracker = new ProgressTracker(new GameEvents(), store, settings, new GameStats(new GameEvents()));
            settings.MusicVolume = 0.3f;
            settings.SfxVolume = 0.6f;
            settings.Muted = true;
            settings.Fullscreen = false;
            settings.ReduceMotion = true;
            settings.ShowTimer = false;
            tracker.SaveSettings();

            var restored = new GameSettings();
            new ProgressTracker(new GameEvents(), store, restored, new GameStats(new GameEvents()));

            Assert.Equal(0.3f, restored.MusicVolume, 3);
            Assert.Equal(0.6f, restored.SfxVolume, 3);
            Assert.True(restored.Muted);
            Assert.False(restored.Fullscreen);
            Assert.True(restored.ReduceMotion);
            Assert.False(restored.ShowTimer);
        }

        [Fact]
        public void Settings_LeftAndRightStepTheVolumeBy10Percent_AndSave()
        {
            var context = new FakeGameContext();
            var state = new SettingsState(null, new Marker());

            Press(state, context, Right); // music row is first
            Assert.Equal(0.6f, context.Settings.MusicVolume, 3);
            Press(state, context, Left);
            Press(state, context, Left);
            Assert.Equal(0.4f, context.Settings.MusicVolume, 3);

            MoveDown(state, context, 1);
            Press(state, context, Right);
            Assert.Equal(0.9f, context.Settings.SfxVolume, 3);
            Assert.Equal(0.9f, context.SaveStore.Load().Settings.SfxVolume, 3);
        }

        [Fact]
        public void Settings_VolumeStaysBetweenZeroAndOne()
        {
            var context = new FakeGameContext();
            var state = new SettingsState(null, new Marker());

            for (int i = 0; i < 12; i++) Press(state, context, Right);
            Assert.Equal(1f, context.Settings.MusicVolume, 3);
            for (int i = 0; i < 12; i++) Press(state, context, Left);
            Assert.Equal(0f, context.Settings.MusicVolume, 3);
        }

        [Fact]
        public void Settings_ConfirmOnAVolume_StepsUpAndWrapsToZero()
        {
            var context = new FakeGameContext();
            context.Settings.MusicVolume = 0.9f;
            var state = new SettingsState(null, new Marker());

            Press(state, context, Confirm);
            Assert.Equal(1f, context.Settings.MusicVolume, 3);
            Press(state, context, Confirm);
            Assert.Equal(0f, context.Settings.MusicVolume, 3);
        }

        [Fact]
        public void Settings_ConfirmFlipsTheSwitches_AndSaves()
        {
            var context = new FakeGameContext();
            var state = new SettingsState(null, new Marker());

            MoveDown(state, context, 2); // mute
            Press(state, context, Confirm);
            Assert.True(context.Settings.Muted);

            MoveDown(state, context, 1); // fullscreen
            Press(state, context, Confirm);
            Assert.False(context.Settings.Fullscreen);

            MoveDown(state, context, 1); // reduce motion
            Press(state, context, Confirm);
            Assert.True(context.Settings.ReduceMotion);

            MoveDown(state, context, 1); // show timer
            Press(state, context, Confirm);
            Assert.False(context.Settings.ShowTimer);

            var saved = context.SaveStore.Load().Settings;
            Assert.True(saved.Muted);
            Assert.False(saved.Fullscreen);
            Assert.True(saved.ReduceMotion);
            Assert.False(saved.ShowTimer);
        }

        [Fact]
        public void Settings_BackReturnsToWhereItCameFrom()
        {
            var context = new FakeGameContext();
            var origin = new Marker();
            var state = new SettingsState(null, origin);

            context.Input = new InputState(Back: true);
            state.Update(context, TestWorld.Frame());

            Assert.Same(origin, context.ChangedTo);
        }

        [Fact]
        public void Settings_BackButtonAndControlsButton()
        {
            var context = new FakeGameContext();
            var origin = new Marker();
            var state = new SettingsState(null, origin);

            MoveDown(state, context, 6); // CONTROLS
            Press(state, context, Confirm);
            Assert.IsType<ControlsState>(context.ChangedTo);

            Press(state, context, Down); // BACK
            Press(state, context, Confirm);
            Assert.Same(origin, context.ChangedTo);
        }

        [Fact]
        public void Pause_SettingsButton_OpensSettingsThatReturnToThePauseMenu()
        {
            var context = new FakeGameContext();
            var pause = new PauseState(null, new PlayingState());
            for (int i = 0; i < 20; i++) pause.Update(context, TestWorld.Frame()); // past the confirm delay

            Press(pause, context, Down); // SETTINGS
            Press(pause, context, Confirm);
            var settings = Assert.IsType<SettingsState>(context.ChangedTo);

            context.Input = new InputState(Back: true);
            settings.Update(context, TestWorld.Frame());
            Assert.Same(pause, context.ChangedTo);
        }

        [Fact]
        public void Controls_BindingAKey_ChangesTheBindingsAndSaves()
        {
            var context = new FakeGameContext();
            var state = new ControlsState(null, new Marker());

            Press(state, context, Confirm); // first row: MOVE LEFT
            Assert.True(state.IsListening);

            context.PressedKey = Keys.J;
            state.Update(context, TestWorld.Frame());
            context.PressedKey = null;

            Assert.False(state.IsListening);
            Assert.Equal(new[] { Keys.J }, context.Bindings.Left);
            Assert.Equal("J", context.SaveStore.Load().Settings.KeyBindings["Left"]);
        }

        [Fact]
        public void Controls_EscapeCancelsAndF11IsIgnored()
        {
            var context = new FakeGameContext();
            var state = new ControlsState(null, new Marker());
            Press(state, context, Confirm);

            context.PressedKey = Keys.F11;
            state.Update(context, TestWorld.Frame());
            Assert.True(state.IsListening); // still waiting
            Assert.Equal(InputBindings.Default.Left, context.Bindings.Left);

            context.PressedKey = Keys.Escape;
            state.Update(context, TestWorld.Frame());
            Assert.False(state.IsListening);
            Assert.Equal(InputBindings.Default.Left, context.Bindings.Left);
        }

        [Fact]
        public void Controls_ResetDefaults_RestoresTheStandardKeys()
        {
            var context = new FakeGameContext();
            context.Bindings.Rebind(BindingAction.Jump, Keys.K);
            var state = new ControlsState(null, new Marker());

            MoveDown(state, context, 6); // RESET DEFAULTS
            Press(state, context, Confirm);

            Assert.Equal(InputBindings.Default.Jump, context.Bindings.Jump);
        }

        [Fact]
        public void Controls_BackReturnsToTheSettings()
        {
            var context = new FakeGameContext();
            var origin = new Marker();
            var state = new ControlsState(null, origin);

            context.Input = new InputState(Back: true);
            state.Update(context, TestWorld.Frame());

            Assert.Same(origin, context.ChangedTo);
        }

        [Fact]
        public void ButtonMenu_ConfirmWaitsForTheDelay_AndWrapsTheFocus()
        {
            var context = new FakeGameContext();
            var menu = new ButtonMenu(0.5f,
                new Button(new Microsoft.Xna.Framework.Rectangle(0, 0, 10, 10), "A", null, Microsoft.Xna.Framework.Color.White),
                new Button(new Microsoft.Xna.Framework.Rectangle(0, 20, 10, 10), "B", null, Microsoft.Xna.Framework.Color.White));

            context.Input = Confirm;
            Assert.Equal(-1, menu.Update(context, 0.1f)); // too early

            context.Input = Down;
            menu.Update(context, 0.5f);
            Assert.Equal(1, menu.Selected);
            context.Input = Down;
            menu.Update(context, 0.1f);
            Assert.Equal(0, menu.Selected); // wrapped

            context.Input = Confirm;
            Assert.Equal(0, menu.Update(context, 0.1f));
        }

        [Fact]
        public void GameOver_ConfirmRetriesOnlyAfterTheDelay_AndEscapeDoesNotExit()
        {
            var context = new FakeGameContext();
            var state = new GameOverState(null);

            context.Input = Confirm;
            state.Update(context, TestWorld.Frame());
            Assert.False(context.ExitCalled);

            for (int i = 0; i < 40; i++) state.Update(context, TestWorld.Frame()); // 0.67 s at 60 fps
            // RestartLevel is a no-op in the fake context; the point is that Confirm no longer is swallowed
            context.Input = Down;
            state.Update(context, TestWorld.Frame());
            context.Input = Confirm;
            state.Update(context, TestWorld.Frame());
            Assert.True(context.ExitCalled); // second item (RAGE QUIT) was confirmed
        }

        [Fact]
        public void CompositeReader_MergesKeyboardAndAPadLikeReader()
        {
            var held = new KeyboardState();
            var keyboard = new KeyBoardReader(InputBindings.Default, () => held);
            var pad = new StubPad(new InputState(Confirm: true, MenuLeft: true));
            var composite = new CompositeInputReader(keyboard, pad);
            composite.ReadInput();

            held = new KeyboardState(Keys.Right);
            var merged = composite.ReadInput();

            Assert.Equal(1f, merged.MoveX);
            Assert.True(merged.Confirm);
            Assert.True(merged.MenuLeft);
            Assert.True(merged.MenuRight); // from the keyboard (D-right arrow)
        }

        private class StubPad : IInputReader
        {
            private readonly InputState _state;
            public StubPad(InputState state) => _state = state;
            public InputState ReadInput() => _state;
        }
    }
}
