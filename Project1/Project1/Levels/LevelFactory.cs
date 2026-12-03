using CherryCollector.Core;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace CherryCollector.Levels
{
    /// <summary>
    ///   LevelObjectFactory CLASS - GAME OBJECT CREATION
    ///   PURPOSE:
    ///   Centralizes the creation of all game objects from level data.
    ///   Translates character codes into fully configured game entities.
    ///      CREATION PROCESS:
    ///      1. Level calls CreateObject(char, position, world)
    ///      2. Factory looks the character up in its registry
    ///      3. The registered creator builds the object (texture, position, world)
    ///      4. Returns IGameObject (or null for empty space and unknown characters)
    ///   REGISTRY:
    ///   The factory knows no object types itself. Creators are added with Register(),
    ///   in one place (DefaultObjects, called from Game1). That is also where the textures
    ///   are injected, so texture loading stays in Game1 and creation logic stays here.
    ///   DESIGN PATTERNS APPLIED:
    ///   Objects that read the level (Snail) get the IWorldQuery passed in here.
    ///   The spawn tile `P` is handled by Level and creates no object (null).
    ///   [FACTORY PATTERN]
    ///   Benefits:
    ///     • Level doesn't need to know how to construct each object type
    ///     • Object creation logic is centralized in one place
    ///     • Easy to add new object types (register a creator, no class edit)
    ///     • Consistent object configuration (textures, positions)
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Single Responsibility Principle (SRP):
    ///       Factory ONLY creates game objects from characters.
    ///       It doesn't load textures, parse levels, or update objects.
    ///   [O] Open/Closed Principle (OCP):
    ///    OPEN: New object types are added by calling Register(char, creator).
    ///       CLOSED: This class and the Level parsing code don't change.
    ///   [D] Dependency Inversion Principle (DIP):
    ///       Factory returns IGameObject interface, not concrete types.
    ///    Level doesn't know if it got a Tile or Spike - just IGameObject.
    /// </summary>
    public class LevelObjectFactory
    {
        private readonly Dictionary<char, Func<Vector2, IWorldQuery, IGameObject>> _creators = new();

        /// <summary>Links a map character to the code that creates its object (replaces an earlier one).</summary>
        /// <param name="creator">Gets the tile position and the world, which only objects that read the level (the Snail) use.</param>
        public void Register(char type, Func<Vector2, IWorldQuery, IGameObject> creator)
        {
            _creators[type] = creator;
        }

        /// <param name="world">Handed to objects that read the level (the Snail), so they never see LevelManager.</param>
        /// <returns>The new object, or null when the character is not registered (it is ignored).</returns>
        public IGameObject CreateObject(char type, Vector2 position, IWorldQuery world)
        {
            return _creators.TryGetValue(type, out var creator) ? creator(position, world) : null;
        }
    }
}
