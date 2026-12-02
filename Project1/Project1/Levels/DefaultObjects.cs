using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework;

namespace CherryCollector.Levels
{
    /// <summary>
    ///   DefaultObjects CLASS - THE MAP CHARACTERS OF THE GAME
    ///   PURPOSE:
    ///   The one place where map characters are linked to game objects:
    ///   # tile, ^ spike, C cherry, D door, S snail, B bat, - one-way platform,
    ///   = and | moving platforms (horizontal, vertical), F checkpoint flag, H extra life,
    ///   % crumbling block, J spring pad, * golden cherry, G frog, T turret.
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
        /// <param name="events">Given to the objects that publish events (cherries, golden cherries, flags, hearts, crumbling blocks, frogs, turrets); null = nobody listens.</param>
        public static LevelObjectFactory CreateFactory(LevelTextures textures, IEventBus events = null)
        {
            var factory = new LevelObjectFactory();
            Register(factory, textures, events);
            return factory;
        }

        public static void Register(LevelObjectFactory factory, LevelTextures textures, IEventBus events = null)
        {
            factory.Register('#', (position, world) => new Tile(textures.Tile,
                new Rectangle((int)position.X, (int)position.Y, Level.TileSize, Level.TileSize)));
            factory.Register('^', (position, world) => new Spike(textures.Spike, new Vector2(position.X, position.Y + 3)));
            factory.Register('C', (position, world) => new Cherry(textures.Cherry, position, events));
            factory.Register('D', (position, world) => new Door(textures.Door, position));
            factory.Register('S', (position, world) => new Snail(textures.Snail, position, world));
            factory.Register('B', (position, world) => new Bat(textures.Bat, position));

            // Sprint 4: new mechanics, drawn with PixelTexture, so they need no texture
            factory.Register('-', (position, world) => new OneWayPlatform(position));
            factory.Register('=', (position, world) => new MovingPlatform(position, vertical: false));
            factory.Register('|', (position, world) => new MovingPlatform(position, vertical: true));
            factory.Register('F', (position, world) => new Checkpoint(position, events));
            factory.Register('H', (position, world) => new ExtraLife(position, events));
            factory.Register('%', (position, world) => new CrumblingBlock(position, events));
            factory.Register('J', (position, world) => new Spring(position));
            factory.Register('*', (position, world) => new GoldenCherry(position, events));
            factory.Register('G', (position, world) => new Frog(position, world, events));
            factory.Register('T', (position, world) => new Turret(position, world, events));
        }
    }
}
