using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.UI
{
    /// <summary>
    /// Draws one line of text centered on the 800 px wide virtual screen. A line that is wider
    /// than <c>maxWidth</c> is scaled down to fit instead of running off the screen.
    /// </summary>
    public static class CenteredText
    {
        public const int ScreenWidth = 800;
        public const int DefaultMaxWidth = 760;

        public static void Draw(SpriteBatch spriteBatch, SpriteFont font, string text, float y, Color color,
            int maxWidth = DefaultMaxWidth)
        {
            Vector2 size = font.MeasureString(text);
            float scale = size.X > maxWidth ? maxWidth / size.X : 1f;
            Vector2 position = new Vector2(ScreenWidth / 2f - size.X * scale / 2f, y);
            spriteBatch.DrawString(font, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }
    }
}
