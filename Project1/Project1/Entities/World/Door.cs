using CherryCollector.Core;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///          Door CLASS - LEVEL EXIT  
    ///   PURPOSE:       
    ///   Represents the exit door that completes a level when the Hero enters it    
    ///   after collecting all cherries. Acts as both a visual landmark and goal.   
    ///   LOCKED OR OPEN LOOK:
    ///   A locked door is drawn dark with a padlock on it; an open door is drawn normally.
    ///   LevelManager sets IsOpen when a level loads and the moment the last cherry is
    ///   taken. IsOpen is only the look: whether the hero may leave is still decided by
    ///   LevelManager.CheckLevelCompletion.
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

        /// <summary>True when every cherry is collected: the door is drawn open instead of locked.</summary>
        public bool IsOpen { get; internal set; }

        private static readonly Color LockedTint = new Color(110, 110, 135);
        private static readonly Color PadlockBody = new Color(235, 190, 50);
        private static readonly Color PadlockShackle = new Color(205, 205, 215);
        private static readonly Color PadlockKeyhole = new Color(60, 40, 20);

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

            spriteBatch.Draw(_texture, Bounds, IsOpen ? Color.White : LockedTint);
            if (!IsOpen) DrawPadlock(spriteBatch);
        }

        // A small padlock made of rectangles, centered on the door
        private void DrawPadlock(SpriteBatch spriteBatch)
        {
            int x = Bounds.X + 11;
            int y = Bounds.Y + 15;
            PixelTexture.Fill(spriteBatch, new Rectangle(x + 1, y, 8, 2), PadlockShackle);      // shackle top
            PixelTexture.Fill(spriteBatch, new Rectangle(x + 1, y + 2, 2, 6), PadlockShackle);  // shackle left
            PixelTexture.Fill(spriteBatch, new Rectangle(x + 7, y + 2, 2, 6), PadlockShackle);  // shackle right
            PixelTexture.Fill(spriteBatch, new Rectangle(x, y + 8, 10, 9), PadlockBody);        // body
            PixelTexture.Fill(spriteBatch, new Rectangle(x + 4, y + 11, 2, 4), PadlockKeyhole); // keyhole
        }

        public void OnCollision(IGameObject other)
        {
        }
    }
}