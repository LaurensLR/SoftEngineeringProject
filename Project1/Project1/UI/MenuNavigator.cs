using System;
using CherryCollector.Systems.Input;

namespace CherryCollector.UI
{
    /// <summary>
    ///   MenuNavigator CLASS - KEYBOARD AND PAD SELECTION IN A MENU
    ///   PURPOSE:
    ///   Keeps which item of a vertical menu is selected. Update reads MenuUp and MenuDown of the
    ///   frame's InputState (keyboard arrows, W/S and the pad give the same flags), wraps around at
    ///   both ends and skips items that are not enabled (like locked levels). Any menu can reuse it:
    ///   the state draws the selection and acts on InputState.Confirm for <see cref="Selected"/>.
    ///   Select lets the mouse move the selection (hovering an item).
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only the selected index; no drawing, no input device, no game logic.
    /// </summary>
    public sealed class MenuNavigator
    {
        private readonly int _itemCount;
        private readonly Func<int, bool> _isEnabled;

        /// <param name="itemCount">Number of items, at least 1.</param>
        /// <param name="isEnabled">Tells whether an item can be selected; null = all can. Item 0 should be enabled.</param>
        public MenuNavigator(int itemCount, Func<int, bool> isEnabled = null)
        {
            if (itemCount < 1) throw new ArgumentOutOfRangeException(nameof(itemCount));
            _itemCount = itemCount;
            _isEnabled = isEnabled ?? (_ => true);
        }

        /// <summary>Index of the selected item.</summary>
        public int Selected { get; private set; }

        /// <summary>Moves the selection up or down for this frame's input.</summary>
        public void Update(InputState input)
        {
            if (input.MenuUp) Move(-1);
            if (input.MenuDown) Move(1);
        }

        /// <summary>Selects an item directly (mouse hover). Ignored when it is out of range or not enabled.</summary>
        public void Select(int index)
        {
            if (index >= 0 && index < _itemCount && _isEnabled(index)) Selected = index;
        }

        // Next enabled item in the direction, wrapping; stays put when nothing else is enabled
        private void Move(int step)
        {
            for (int i = 1; i <= _itemCount; i++)
            {
                int candidate = ((Selected + step * i) % _itemCount + _itemCount) % _itemCount;
                if (_isEnabled(candidate))
                {
                    Selected = candidate;
                    return;
                }
            }
        }
    }
}
