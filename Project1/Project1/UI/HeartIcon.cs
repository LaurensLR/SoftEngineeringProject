using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.UI
{
    /// <summary>
    ///   HeartIcon CLASS - A PIXEL-ART HEART FOR THE HUD
    ///   PURPOSE:
    ///   Draws one heart from a small bitmap pattern, one filled rectangle per pixel (via
    ///   PixelTexture), so no sprite file is needed. A full heart is red, an empty heart is a
    ///   dark outline-less shadow of it.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only knows the heart shape and its colours; how many hearts to show is UIManager's job.
    /// </summary>
    public static class HeartIcon
    {
        /// <summary>The heart bitmap, '#' is a pixel.</summary>
        public static readonly string[] Pattern =
        {
            ".##.##.",
            "#######",
            "#######",
            ".#####.",
            "..###..",
            "...#...",
        };

        public const int PixelSize = 3;
        public static int Width => Pattern[0].Length * PixelSize;
        public static int Height => Pattern.Length * PixelSize;

        private static readonly Color FullColor = new Color(225, 45, 70);
        private static readonly Color HighlightColor = new Color(255, 150, 160);
        private static readonly Color EmptyColor = new Color(70, 45, 60);

        /// <summary>Draws the heart with its top-left corner at <paramref name="topLeft"/>.</summary>
        public static void Draw(SpriteBatch spriteBatch, Point topLeft, bool full, int pixelSize = PixelSize)
        {
            for (int row = 0; row < Pattern.Length; row++)
            {
                for (int col = 0; col < Pattern[row].Length; col++)
                {
                    if (Pattern[row][col] != '#') continue;

                    var area = new Rectangle(topLeft.X + col * pixelSize, topLeft.Y + row * pixelSize, pixelSize, pixelSize);
                    bool highlight = full && row == 1 && col == 1; // a shiny pixel on the left lobe
                    PixelTexture.Fill(spriteBatch, area, !full ? EmptyColor : highlight ? HighlightColor : FullColor);
                }
            }
        }
    }
}
