using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.UI
{
    /// <summary>
    ///          Button CLASS - INTERACTIVE UI ELEMENT
    ///   PURPOSE:
    ///   A reusable UI button that handles mouse hover/click detection and drawing.
    ///   Used in all menu screens (Start, Pause, GameOver, Win, Settings, Controls).
    ///   CLICK SEMANTICS (release based):
    ///      1. Mouse position is transformed to design space (800x480) with the
    ///         inverse of the scale matrix.
    ///      2. A press only "arms" the button if it STARTS over this button.
    ///      3. The click fires on the frame the left button is RELEASED over the
    ///         button while armed.
    ///      4. The first call after creation never arms: a button that appears
    ///         under an already-held mouse (new screen, same position) cannot be
    ///         clicked through. The mouse must be released and pressed again.
    ///   IsClicked must be called once per frame (the states do this in Update);
    ///   that call also refreshes the hover state used by Draw.
    ///   DESIGN PATTERNS APPLIED:
    ///   [LAZY INITIALIZATION / FLYWEIGHT] The 1x1 pixel texture is shared via PixelTexture.
    ///   [S] Single Responsibility: click detection and rendering only; what happens
    ///       on click is the caller's job.
    ///   [O] Open/Closed: hover feedback was added without changing the public API.
    /// </summary>
    public class Button
    {
        private readonly Rectangle _bounds;
        private readonly SpriteFont _font;
        private readonly Color _color;

        // Per-button mouse tracking (previous frame) for edge detection
        private bool _initialized;
        private bool _wasDown;
        private bool _pressStartedInside;
        private bool _hovered;
        private bool _focused;
        private bool _focusDriven;

        public string Text { get; set; }

        /// <summary>Where the button is, in virtual 800x480 pixels.</summary>
        public Rectangle Bounds => _bounds;

        /// <summary>
        /// Keyboard or pad focus (set by ButtonMenu). The first time it is set the button stops
        /// lighting up on hover and lights up on focus instead (with a yellow frame), so a menu
        /// never shows two highlighted buttons. A button that never gets a focus keeps the hover look.
        /// </summary>
        public bool Focused
        {
            get => _focused;
            set
            {
                _focused = value;
                _focusDriven = true;
            }
        }

        /// <summary>True when the mouse was over the button at the last IsClicked call.</summary>
        public bool IsHovered => _hovered;

        public Button(Rectangle bounds, string text, SpriteFont font, Color color)
        {
            _bounds = bounds;
            Text = text;
            _font = font;
            _color = color;
        }

        /// <summary>
        /// Same as IsClicked(Matrix), and publishes ButtonClicked on the event bus when it fires.
        /// </summary>
        public bool IsClicked(Matrix scaleMatrix, IEventBus events)
        {
            bool clicked = IsClicked(scaleMatrix);
            if (clicked) events.Publish(new ButtonClicked(Text));
            return clicked;
        }

        /// <summary>
        /// True on the frame the mouse is released over this button after a press that began on it.
        /// </summary>
        public bool IsClicked(Matrix scaleMatrix)
        {
            var mouse = Mouse.GetState();
            Vector2 mousePos = Vector2.Transform(new Vector2(mouse.X, mouse.Y), Matrix.Invert(scaleMatrix));

            bool inside = _bounds.Contains(mousePos);
            bool down = mouse.LeftButton == ButtonState.Pressed;
            _hovered = inside;

            // First sighting: ignore a press that was already in progress
            if (!_initialized)
            {
                _initialized = true;
                _wasDown = down;
                _pressStartedInside = false;
                return false;
            }

            bool clicked = false;
            if (down && !_wasDown)
            {
                _pressStartedInside = inside; // press edge
            }
            else if (!down && _wasDown)
            {
                clicked = _pressStartedInside && inside; // release edge
                _pressStartedInside = false;
            }

            _wasDown = down;
            return clicked;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            // Highlight (hover, or focus when a menu drives it): translucent fill + yellow text
            bool lit = _focusDriven ? _focused : _hovered;
            if (lit)
            {
                PixelTexture.Fill(spriteBatch, _bounds, new Color(80, 70, 0, 80)); // dark yellow, so the yellow text stays readable
            }

            // Draw Border (top, bottom, left, right); a focused button gets a thicker yellow one
            bool framed = _focusDriven && _focused;
            int borderSize = framed ? 4 : 2;
            Color borderColor = framed ? Color.Yellow : Color.White;
            PixelTexture.Fill(spriteBatch, new Rectangle(_bounds.Left, _bounds.Top, _bounds.Width, borderSize), borderColor);
            PixelTexture.Fill(spriteBatch, new Rectangle(_bounds.Left, _bounds.Bottom - borderSize, _bounds.Width, borderSize), borderColor);
            PixelTexture.Fill(spriteBatch, new Rectangle(_bounds.Left, _bounds.Top, borderSize, _bounds.Height), borderColor);
            PixelTexture.Fill(spriteBatch, new Rectangle(_bounds.Right - borderSize, _bounds.Top, borderSize, _bounds.Height), borderColor);

            // Center text inside the border
            Vector2 textSize = _font.MeasureString(Text);
            Vector2 textPos = new Vector2(
                _bounds.Center.X - textSize.X / 2,
                _bounds.Center.Y - textSize.Y / 2
            );

            spriteBatch.DrawString(_font, Text, textPos, lit ? Color.Yellow : _color);
        }
    }
}
