using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using Microsoft.Xna.Framework;

namespace CherryCollector.Levels
{
    /// <summary>
    ///   DefaultObjects CLASS - THE MAP CHARACTERS OF THE GAME
    ///   PURPOSE:
    ///   The one place where map characters are linked to game objects:
    ///   # tile, ^ spike, C cherry, D door, S snail, B bat.
    ///   P (hero spawn) creates no object and is handled by Level.
    ///   Adding an object type means adding one Register line here (plus its texture);
    ///   LevelObjectFactory itself does not change.
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY PATTERN] Fills the registry of LevelObjectFactory.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only knows which character makes which object.
    /// </summary>
    public static class DefaultObjects
    {
        public static LevelObjectFactory CreateFactory(LevelTextures textures)
        {
            var factory = new LevelObjectFactory();
            Register(factory, textures);
            return factory;
        }

        public static void Register(LevelObjectFactory factory, LevelTextures textures)
        {
            factory.Register('#', (position, world) => new Tile(textures.Tile,
                new Rectangle((int)position.X, (int)position.Y, Level.TileSize, Level.TileSize)));
            factory.Register('^', (position, world) => new Spike(textures.Spike, new Vector2(position.X, position.Y + 3)));
            factory.Register('C', (position, world) => new Cherry(textures.Cherry, position));
            factory.Register('D', (position, world) => new Door(textures.Door, position));
            factory.Register('S', (position, world) => new Snail(textures.Snail, position, world));
            factory.Register('B', (position, world) => new Bat(textures.Bat, position));
        }
    }
}
