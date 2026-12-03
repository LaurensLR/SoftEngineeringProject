using CherryCollector.Core;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.UI
{
    /// <summary>
    ///   ButtonMenu CLASS - A COLUMN OF BUTTONS FOR MOUSE, KEYBOARD AND PAD
    ///   PURPOSE:
    ///   Makes a list of Buttons usable with every device (backlog M5). MenuUp/MenuDown of the
    ///   frame's InputState move the focus (MenuNavigator, wraps around), moving the mouse onto a
    ///   button moves it too (not a mouse that already rests there when the menu appears), and Confirm (Enter, Space, pad A) or a mouse click activates the
    ///   focused button. The focused button is drawn with a yellow frame (Button.Focused).
    ///   Update returns the index of the activated button, so the state decides what it does.
    ///   CONFIRM DELAY:
    ///   Confirm is ignored for the first seconds after the menu appears. Space and A are also
    ///   the jump keys, so a player who is still mashing jump when the game over screen comes
    ///   up would otherwise retry at once. The mouse is not delayed.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Selection and activation only; what a button does is the state's business.
    ///   [D] Reads the device-free InputState, never a keyboard or pad.
    /// </summary>
    public sealed class ButtonMenu
    {
        private readonly Button[] _buttons;
        private readonly MenuNavigator _navigator;
        private float _confirmDelay;
        private int _lastHovered = -1;
        private bool _mouseSeen; // false until the first Update

        /// <param name="confirmDelaySeconds">Seconds after creation during which Confirm is ignored.</param>
        /// <param name="buttons">The buttons from top to bottom, at least one.</param>
        public ButtonMenu(float confirmDelaySeconds, params Button[] buttons)
        {
            _buttons = buttons;
            _navigator = new MenuNavigator(buttons.Length);
            _confirmDelay = confirmDelaySeconds;
            UpdateFocus();
        }

        /// <summary>
        /// For buttons side by side (the win screen): left and right move the focus like up and
        /// down. Off by default, because the settings screen uses left and right to change a value.
        /// </summary>
        public bool LeftRightMovesFocus { get; init; }

        /// <summary>Index of the focused button.</summary>
        public int Selected => _navigator.Selected;

        /// <summary>Moves the focus, checks the mouse and Confirm. Returns the index of the activated button, or -1.</summary>
        public int Update(IGameContext context, float deltaSeconds)
        {
            var input = context.Input;
            if (_confirmDelay > 0f) _confirmDelay -= deltaSeconds;

            _navigator.Update(LeftRightMovesFocus
                ? input with { MenuUp = input.MenuUp || input.MenuLeft, MenuDown = input.MenuDown || input.MenuRight }
                : input);

            int activated = -1;
            int hovered = -1;
            for (int i = 0; i < _buttons.Length; i++)
            {
                bool clicked = _buttons[i].IsClicked(context.ScaleMatrix, context.Events); // also refreshes the hover state
                if (_buttons[i].IsHovered) hovered = i;
                if (clicked && activated < 0) activated = i;
            }

            // The mouse moves the focus only when it moves onto another button, so the keys keep working.
            // A mouse that rests on a button when the menu first updates does not count: a keyboard
            // player whose cursor happens to be over QUIT must not have the focus jump there.
            if (_mouseSeen && hovered >= 0 && hovered != _lastHovered) _navigator.Select(hovered);
            _lastHovered = hovered;
            _mouseSeen = true;

            if (activated < 0 && input.Confirm && _confirmDelay <= 0f)
            {
                activated = _navigator.Selected;
                context.Events.Publish(new ButtonClicked(_buttons[activated].Text));
            }

            UpdateFocus();
            return activated;
        }

        /// <summary>Draws every button; the focused one is highlighted.</summary>
        public void Draw(SpriteBatch spriteBatch)
        {
            foreach (var button in _buttons) button.Draw(spriteBatch);
        }

        /// <summary>Moves the focus to a button.</summary>
        public void Select(int index)
        {
            _navigator.Select(index);
            UpdateFocus();
        }

        private void UpdateFocus()
        {
            for (int i = 0; i < _buttons.Length; i++) _buttons[i].Focused = i == _navigator.Selected;
        }
    }
}
