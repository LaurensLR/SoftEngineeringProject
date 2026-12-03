using System;
using CherryCollector.Core;
using CherryCollector.Systems.Input;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///   ControlsState CLASS - REBIND THE KEYS
    ///   PURPOSE:
    ///   Lists every rebindable action (move left, move right, jump, drop down, pause, mute)
    ///   with its keys. Selecting one and confirming makes the screen wait for a key press: the
    ///   key becomes the only key of that action (Esc or pad B cancels). RESET DEFAULTS restores
    ///   the standard keys. Every change is saved through ProgressTracker and works at once,
    ///   because the keyboard reader shares the InputBindings object.
    ///   RULES (see InputBindings):
    ///     • A key that another action already uses is taken from it (swap: if that leaves it
    ///       without a key, it gets the keys the rebound action had)
    ///     • Esc and F11 cannot be bound
    ///     • The menu keys and the gamepad buttons are fixed
    ///   STATE TRANSITIONS:
    ///     SettingsState → [CONTROLS] → ControlsState → [BACK / Esc] → SettingsState
    ///   DESIGN PATTERNS APPLIED:
    ///   [STATE PATTERN - Concrete State]
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Waits for a key and hands it to InputBindings; the rules and the file format live there.
    ///   [I] Implements IKeyListener so Game1 does not mute while a key is being bound.
    /// </summary>
    public class ControlsState : IGameState, IKeyListener
    {
        private static readonly string[] Labels = { "MOVE LEFT", "MOVE RIGHT", "JUMP", "DROP DOWN", "PAUSE", "MUTE" };

        private const int ButtonX = 190, ButtonWidth = 420, ButtonHeight = 34, FirstY = 56, Step = 40;

        private readonly SpriteFont _font;
        private readonly IGameState _returnTo;
        private readonly Button[] _buttons;
        private readonly ButtonMenu _menu;
        private BindingAction? _listening;

        // Rows: one per action, then RESET DEFAULTS and BACK
        private static int ResetRow => InputBindings.Actions.Count;
        private static int BackRow => InputBindings.Actions.Count + 1;

        /// <param name="returnTo">The state BACK goes back to (the settings screen).</param>
        public ControlsState(SpriteFont font, IGameState returnTo)
        {
            _font = font;
            _returnTo = returnTo;

            _buttons = new Button[InputBindings.Actions.Count + 2];
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i] = new Button(new Rectangle(ButtonX, FirstY + i * Step, ButtonWidth, ButtonHeight), "", font, Color.White);
            }
            _menu = new ButtonMenu(0f, _buttons);
        }

        /// <summary>True while the screen waits for the key to bind.</summary>
        public bool IsListening => _listening.HasValue;

        public void Update(IGameContext context, GameTime gameTime)
        {
            if (_listening is { } action)
            {
                Listen(context, action);
                RefreshTexts(context.Bindings);
                return;
            }

            if (context.Input.Back)
            {
                context.ChangeState(_returnTo);
                return;
            }

            int activated = _menu.Update(context, (float)gameTime.ElapsedGameTime.TotalSeconds);
            if (activated == BackRow)
            {
                context.ChangeState(_returnTo);
            }
            else if (activated == ResetRow)
            {
                context.Bindings.ResetToDefaults();
                context.Progress.SaveSettings();
            }
            else if (activated >= 0)
            {
                _listening = InputBindings.Actions[activated]; // the key that got us here is not a new press next frame
            }

            RefreshTexts(context.Bindings);
        }

        // Waiting for a key: Esc (or pad B) cancels, a key that cannot be bound (F11) is ignored
        private void Listen(IGameContext context, BindingAction action)
        {
            if (context.Input.Back || context.PressedKey == Keys.Escape)
            {
                _listening = null;
                return;
            }

            if (context.PressedKey is { } key && InputBindings.CanBind(key))
            {
                context.Bindings.Rebind(action, key);
                context.Progress.SaveSettings();
                _listening = null;
            }
        }

        private void RefreshTexts(InputBindings bindings)
        {
            for (int i = 0; i < InputBindings.Actions.Count; i++)
            {
                var action = InputBindings.Actions[i];
                string keys = _listening == action ? "PRESS A KEY..." : bindings.KeyNames(action);
                _buttons[i].Text = $"{Labels[i]}: {keys}";
            }
            _buttons[ResetRow].Text = "RESET DEFAULTS";
            _buttons[BackRow].Text = "BACK";
        }

        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            RefreshTexts(context.Bindings);
            CenteredText.Draw(spriteBatch, _font, "CONTROLS", 12, Color.Red);
            _menu.Draw(spriteBatch);

            string hint = IsListening ? "PRESS THE NEW KEY - ESC CANCELS" : "ENTER OR CLICK TO CHANGE A KEY";
            CenteredText.Draw(spriteBatch, _font, hint, 414, Color.Yellow);
            CenteredText.Draw(spriteBatch, _font, "MENU KEYS AND PAD BUTTONS CANNOT BE CHANGED", 440, Color.LightGray);
        }
    }
}
