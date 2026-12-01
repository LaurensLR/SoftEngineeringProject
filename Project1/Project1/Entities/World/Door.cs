using CherryCollector.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///          Door CLASS - LEVEL EXIT  
    ///   PURPOSE:       
    ///   Represents the exit door that completes a level when the Hero enters it    
    ///   after collecting all cherries. Acts as both a visual landmark and goal.   
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY PATTERN - Product] 
    ///   Door is created by LevelObjectFactory, keeping Level class clean.    
    ///   [STATELESS CHECK]
    ///   Door has no per-frame flag. LevelManager asks Overlaps(heroBounds) when it
    ///   needs to know, so the answer never depends on the order objects update in.
    ///   Any number of doors can exist in a level.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Single Responsibility Principle (SRP):  
    ///       Door ONLY answers whether the Hero is inside and renders itself.         
    ///       Level completion logic is in LevelManager, not Door.  
    ///   [O] Open/Closed Principle (OCP):    
    ///     Door behavior can be extended (locked doors, keys) by adding new   
    ///   door types without modifying existing Door class.   
    /// </summary>
    public class Door : IGameObject
    {
        private readonly Texture2D _texture;
        public Vector2 Position { get; private set; }


        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, 32, 48);
        public CollisionType CollisionType => CollisionType.Door;

        public Door(Texture2D texture, Vector2 position)
        {
            _texture = texture;

            Position = new Vector2(position.X, position.Y - 24);
        }

        /// <summary>True when the given hero rectangle overlaps the door.</summary>
        public bool Overlaps(Rectangle heroBounds)
        {
            return Bounds.Intersects(heroBounds);
        }

        public void Update(GameTime gameTime)
        {
        }

        public void Draw(SpriteBatch spriteBatch)
        {

            spriteBatch.Draw(_texture, Bounds, Color.White);
        }

        public void OnCollision(IGameObject other)
        {
        }
    }
}