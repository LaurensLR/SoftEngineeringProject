using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Levels
{
    /// <summary>The textures of the objects a level map can contain (loaded once in Game1).</summary>
    public record LevelTextures(
        Texture2D Tile, Texture2D Spike, Texture2D Cherry, Texture2D Door, Texture2D Snail, Texture2D Bat);
}
