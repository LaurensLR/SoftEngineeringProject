using Microsoft.Xna.Framework;

namespace CherryCollector.Systems
{
    /// <summary>
    ///   ScreenScale CLASS - RESOLUTION INDEPENDENCE
    ///   PURPOSE:
    ///   Builds the matrix that fits the virtual screen (800x480) into a window or
    ///   monitor of any size, keeping the aspect ratio and centering the view
    ///   (letterboxing). Game1 rebuilds it whenever the back buffer size changes
    ///   (start-up and the windowed/fullscreen toggle).
    /// </summary>
    public static class ScreenScale
    {
        public static Matrix CreateMatrix(int viewportWidth, int viewportHeight, int virtualWidth, int virtualHeight)
        {
            float scaleX = (float)viewportWidth / virtualWidth;
            float scaleY = (float)viewportHeight / virtualHeight;
            float finalScale = MathHelper.Min(scaleX, scaleY);

            float posX = (viewportWidth - virtualWidth * finalScale) / 2;
            float posY = (viewportHeight - virtualHeight * finalScale) / 2;

            return Matrix.CreateScale(finalScale, finalScale, 1f) *
                   Matrix.CreateTranslation(posX, posY, 0f);
        }
    }
}
