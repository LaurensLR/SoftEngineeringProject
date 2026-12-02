using System;
using CherryCollector.Core;
using CherryCollector.Systems;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///   SettingsState CLASS - THE SETTINGS MENU
    ///   PURPOSE:
    ///   Lets the player change the options of GameSettings: music volume, effects volume, mute,
    ///   fullscreen, reduce motion and the HUD timer, and opens the CONTROLS screen. Every change
    ///   applies at once (the audio, camera, HUD and window read GameSettings) and is saved
    ///   through ProgressTracker.SaveSettings, so it survives a restart.
    ///   CONTROLS:
    ///   Up/down (or W/S, stick, d-pad) moves the focus; left/right change the focused value
    ///   (volumes in steps of 10%, switches flip). Enter, Space, pad A or a mouse click activates
    ///   the row: a switch flips, a volume goes up 10% (and back to 0 after 100%), CONTROLS and
    ///   BACK open their screens. Esc or pad B goes back.
    ///   STATE TRANSITIONS:
    ///     StartState or PauseState → [SETTINGS] → SettingsState → [BACK / Esc] → the state it came from
    ///     SettingsState → [CONTROLS] → ControlsState → [BACK / Esc] → SettingsState
    ///   DESIGN PATTERNS APPLIED:
    ///   [STATE PATTERN - Concrete State]
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only turns input into GameSettings changes and draws the list; storing them is ProgressTracker's job.
    ///   [O] The state it returns to is given, so the same screen works from the start and the pause menu.
    /// </summary>
    public class SettingsState : IGameState
    {
        private enum Item { Music, Sfx, Mute, Fullscreen, ReduceMotion, ShowTimer, Controls, Back }

        /// <summary>One step of a volume: 10%.</summary>
        public const float VolumeStep = 0.1f;

        private const int ButtonX = 210, ButtonWidth = 380, ButtonHeight = 36, FirstY = 62, Step = 42;

        private readonly SpriteFont _font;
        private readonly IGameState _returnTo;
        private readonly Button[] _buttons;
        private readonly ButtonMenu _menu;

        /// <param name="returnTo">The state BACK goes back to (the start menu or the pause menu).</param>
        public SettingsState(SpriteFont font, IGameState returnTo)
        {
            _font = font;
            _returnTo = returnTo;

            _buttons = new Button[Enum.GetValues(typeof(Item)).Length];
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i] = new Button(new Rectangle(ButtonX, FirstY + i * Step, ButtonWidth, ButtonHeight), "", font, Color.White);
            }
            _menu = new ButtonMenu(0f, _buttons);
        }

        public void Update(IGameContext context, GameTime gameTime)
        {
            var input = context.Input;
            if (input.Back)
            {
                context.ChangeState(_returnTo);
                return;
            }

            RefreshTexts(context.Settings);
            int activated = _menu.Update(context, (float)gameTime.ElapsedGameTime.TotalSeconds);

            if (activated >= 0)
            {
                Activate(context, (Item)activated);
            }
            else if (input.MenuLeft != input.MenuRight)
            {
                Adjust(context, (Item)_menu.Selected, input.MenuRight ? 1 : -1);
            }

            RefreshTexts(context.Settings);
        }

        // Enter, A or a click: flip a switch, step a volume up (wrapping to 0), or open a screen
        private void Activate(IGameContext context, Item item)
        {
            switch (item)
            {
                case Item.Controls:
                    context.ChangeState(new ControlsState(_font, this));
                    return;
                case Item.Back:
                    context.ChangeState(_returnTo);
                    return;
                case Item.Music:
                case Item.Sfx:
                    bool atMax = VolumeSteps(Volume(context.Settings, item)) >= 10;
                    Adjust(context, item, atMax ? -10 : 1);
                    return;
                default:
                    Adjust(context, item, 1);
                    return;
            }
        }

        /// <summary>
        /// Changes the focused value: volumes by <paramref name="direction"/> steps of 10% (kept between 0 and 100%),
        /// switches flip whatever the direction. Saves the settings when something changed.
        /// </summary>
        private static void Adjust(IGameContext context, Item item, int direction)
        {
            var settings = context.Settings;
            switch (item)
            {
                case Item.Music:
                    settings.MusicVolume = Math.Clamp(VolumeSteps(settings.MusicVolume) + direction, 0, 10) * VolumeStep;
                    break;
                case Item.Sfx:
                    settings.SfxVolume = Math.Clamp(VolumeSteps(settings.SfxVolume) + direction, 0, 10) * VolumeStep;
                    break;
                case Item.Mute: settings.Muted = !settings.Muted; break;
                case Item.Fullscreen: settings.Fullscreen = !settings.Fullscreen; break;
                case Item.ReduceMotion: settings.ReduceMotion = !settings.ReduceMotion; break;
                case Item.ShowTimer: settings.ShowTimer = !settings.ShowTimer; break;
                default: return; // CONTROLS and BACK have no value
            }

            context.Progress.SaveSettings();
        }

        private static float Volume(GameSettings settings, Item item) => item == Item.Music ? settings.MusicVolume : settings.SfxVolume;

        // Volume as a number of 10% steps (0 to 10)
        private static int VolumeSteps(float volume) => (int)Math.Round(volume / VolumeStep);

        private void RefreshTexts(GameSettings settings)
        {
            _buttons[(int)Item.Music].Text = $"MUSIC VOLUME: {VolumeSteps(settings.MusicVolume) * 10}%";
            _buttons[(int)Item.Sfx].Text = $"EFFECTS VOLUME: {VolumeSteps(settings.SfxVolume) * 10}%";
            _buttons[(int)Item.Mute].Text = $"MUTE: {OnOff(settings.Muted)}";
            _buttons[(int)Item.Fullscreen].Text = $"FULLSCREEN: {OnOff(settings.Fullscreen)}";
            _buttons[(int)Item.ReduceMotion].Text = $"REDUCE MOTION: {OnOff(settings.ReduceMotion)}";
            _buttons[(int)Item.ShowTimer].Text = $"SHOW TIMER: {OnOff(settings.ShowTimer)}";
            _buttons[(int)Item.Controls].Text = "CONTROLS";
            _buttons[(int)Item.Back].Text = "BACK";
        }

        private static string OnOff(bool on) => on ? "ON" : "OFF";

        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            RefreshTexts(context.Settings);
            CenteredText.Draw(spriteBatch, _font, "SETTINGS", 16, Color.Red);
            _menu.Draw(spriteBatch);
            CenteredText.Draw(spriteBatch, _font, "UP/DOWN SELECT - LEFT/RIGHT CHANGE - ENTER OR A CONFIRM", 428, Color.LightGray);
        }
    }
}
