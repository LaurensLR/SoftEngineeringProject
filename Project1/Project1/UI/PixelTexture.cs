using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.UI
{
    /// <summary>
    ///   PixelTexture CLASS - SHARED 1x1 WHITE TEXTURE
    ///   PURPOSE:
    ///   Lets any UI code draw filled rectangles and borders without content assets.
    ///   DESIGN PATTERNS / SOLID:
    ///   [LAZY INITIALIZATION + FLYWEIGHT] One texture, created on first use, shared
    ///   by Button, UIManager and the pause overlay.
    ///   [S] Only creates and hands out the pixel texture.
    /// </summary>
    public static class PixelTexture
    {
        private static Texture2D _pixel;

        public static Texture2D Get(GraphicsDevice device)
        {
            if (_pixel == null)
            {
                _pixel = new Texture2D(device, 1, 1);
                _pixel.SetData(new[] { Color.White });
            }
            return _pixel;
        }

        /// <summary>Draws a filled rectangle in the given colour.</summary>
        public static void Fill(SpriteBatch spriteBatch, Rectangle area, Color color)
        {
            spriteBatch.Draw(Get(spriteBatch.GraphicsDevice), area, color);
        }
    }
}
