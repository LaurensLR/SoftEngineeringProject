using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///   InputBindings CLASS - WHICH KEYS TRIGGER WHICH ACTION
    ///   PURPOSE:
    ///   The key list per action, read by KeyBoardReader. Keeping it apart from the reader
    ///   means key rebinding (backlog M4) only has to change this object, and because the reader
    ///   holds a reference, a rebind works at once.
    ///   Each action can have several keys (arrows and WASD at the same time).
    ///   REBINDING RULES:
    ///     • Rebindable actions are the ones in <see cref="BindingAction"/>; the menu keys
    ///       (MenuUp/Down/Left/Right, Confirm, Back) are fixed so the menus always work
    ///     • Rebind(action, key) replaces all keys of that action with the one key
    ///     • A key belongs to one rebindable action only. When the key was used by another action,
    ///       that action loses it (SWAP: when that leaves it without a key, it gets the keys the
    ///       rebound action had before)
    ///     • Escape (cancels the CONTROLS screen) and F11 (fullscreen) cannot be bound
    ///     • ToSaved/ApplySaved turn the bindings into the "action name to key names" map of the save file
    /// </summary>
    public class InputBindings
    {
        public Keys[] Left { get; set; } = { Keys.Left, Keys.A };
        public Keys[] Right { get; set; } = { Keys.Right, Keys.D };
        public Keys[] Jump { get; set; } = { Keys.Up, Keys.W, Keys.Space };
        public Keys[] Pause { get; set; } = { Keys.P, Keys.Escape }; // Esc always pauses, see Set
        public Keys[] Mute { get; set; } = { Keys.M };
        public Keys[] Down { get; set; } = { Keys.Down, Keys.S };

        // Fixed menu keys (not rebindable)
        public Keys[] MenuUp { get; } = { Keys.Up, Keys.W };
        public Keys[] MenuDown { get; } = { Keys.Down, Keys.S };
        public Keys[] MenuLeft { get; } = { Keys.Left, Keys.A };
        public Keys[] MenuRight { get; } = { Keys.Right, Keys.D };
        public Keys[] Confirm { get; } = { Keys.Enter, Keys.Space };
        public Keys[] Back { get; } = { Keys.Escape };

        /// <summary>The standard controls from the README.</summary>
        public static InputBindings Default => new InputBindings();

        /// <summary>Every rebindable action, in the order of the CONTROLS screen.</summary>
        public static IReadOnlyList<BindingAction> Actions { get; } = (BindingAction[])Enum.GetValues(typeof(BindingAction));

        /// <summary>The keys of an action.</summary>
        public Keys[] Get(BindingAction action) => action switch
        {
            BindingAction.Left => Left,
            BindingAction.Right => Right,
            BindingAction.Jump => Jump,
            BindingAction.Down => Down,
            BindingAction.Pause => Pause,
            BindingAction.Mute => Mute,
            _ => throw new ArgumentOutOfRangeException(nameof(action)),
        };

        /// <summary>Replaces the keys of an action (an empty list is ignored: an action keeps at least one key).</summary>
        public void Set(BindingAction action, Keys[] keys)
        {
            if (keys == null || keys.Length == 0) return;

            // Esc belongs to Pause: no other action can get it and Pause never loses it
            keys = keys.Where(k => k != Keys.Escape).ToArray();
            if (action == BindingAction.Pause) keys = keys.Append(Keys.Escape).ToArray();
            if (keys.Length == 0) return;

            switch (action)
            {
                case BindingAction.Left: Left = keys; break;
                case BindingAction.Right: Right = keys; break;
                case BindingAction.Jump: Jump = keys; break;
                case BindingAction.Down: Down = keys; break;
                case BindingAction.Pause: Pause = keys; break;
                case BindingAction.Mute: Mute = keys; break;
                default: throw new ArgumentOutOfRangeException(nameof(action));
            }
        }

        /// <summary>False for keys that cannot be bound (Escape, F11, and "no key").</summary>
        public static bool CanBind(Keys key) => key != Keys.None && key != Keys.Escape && key != Keys.F11;

        /// <summary>
        /// Gives an action one key, and takes that key from every other action (see the class rules).
        /// Does nothing for a key that <see cref="CanBind"/> refuses.
        /// </summary>
        public void Rebind(BindingAction action, Keys key)
        {
            if (!CanBind(key)) return;

            var old = Get(action).Where(k => k != key && k != Keys.Escape).ToArray();
            if (old.Length == 0 && Get(action).Contains(key)) return;

            foreach (var other in Actions)
            {
                if (other == action) continue;
                var keys = Get(other);
                if (!keys.Contains(key)) continue;

                var rest = keys.Where(k => k != key).ToArray();
                if (rest.Length == 0) rest = old.Length > 0 ? old : new[] { FirstFreeLetter() };
                Set(other, rest);
            }

            Set(action, new[] { key });
        }

        // For an action that lost its only key to a Pause that had nothing but Esc to give back
        private Keys FirstFreeLetter()
        {
            var used = Actions.SelectMany(Get).ToHashSet();
            var letter = Keys.A;
            while (used.Contains(letter)) letter++;
            return letter;
        }

        /// <summary>Puts every rebindable action back on its standard keys.</summary>
        public void ResetToDefaults()
        {
            var defaults = Default;
            foreach (var action in Actions) Set(action, defaults.Get(action));
        }

        /// <summary>The bindings as the save file keeps them: action name to comma separated key names.</summary>
        public Dictionary<string, string> ToSaved() =>
            Actions.ToDictionary(action => action.ToString(), action => string.Join(",", Get(action)));

        /// <summary>
        /// Loads bindings from the save file. Unknown actions and unknown key names are skipped; an
        /// action without a valid key keeps its current keys. (Escape is accepted here, because the
        /// standard pause keys are Esc and P; only a rebind refuses it.)
        /// </summary>
        public void ApplySaved(IReadOnlyDictionary<string, string> saved)
        {
            if (saved == null) return;

            foreach (var action in Actions)
            {
                if (!saved.TryGetValue(action.ToString(), out string text) || string.IsNullOrEmpty(text)) continue;

                var keys = new List<Keys>();
                foreach (string name in text.Split(','))
                {
                    if (Enum.TryParse(name.Trim(), out Keys key) && Enum.IsDefined(typeof(Keys), key) && key != Keys.None)
                        keys.Add(key);
                }
                Set(action, keys.Distinct().ToArray());
            }
        }

        /// <summary>A short name for the CONTROLS screen: upper case, digits without the D, a few readable names.</summary>
        public static string KeyName(Keys key)
        {
            if (key >= Keys.D0 && key <= Keys.D9) return ((int)key - (int)Keys.D0).ToString();
            return key switch
            {
                Keys.Escape => "ESC",
                Keys.LeftShift => "L SHIFT",
                Keys.RightShift => "R SHIFT",
                Keys.LeftControl => "L CTRL",
                Keys.RightControl => "R CTRL",
                Keys.LeftAlt => "L ALT",
                Keys.RightAlt => "R ALT",
                Keys.OemComma => ",",
                Keys.OemPeriod => ".",
                _ => key.ToString().ToUpperInvariant(),
            };
        }

        /// <summary>All keys of an action as one text, e.g. "LEFT / A".</summary>
        public string KeyNames(BindingAction action) => string.Join(" / ", Get(action).Select(KeyName));
    }
}
