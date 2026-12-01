using CherryCollector.Core;
using CherryCollector.Entities.Base;
using CherryCollector.Graphics;
using CherryCollector.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.Enemies
{
    /// <summary>
    ///       Snail CLASS - GROUND PATROL ENEMY       
    ///   PURPOSE:  
    ///   A ground-based enemy that patrols horizontally along platforms.  
    ///   Turns around when hitting walls or reaching platform edges.   
    ///   DESIGN PATTERNS APPLIED:       
    ///   [SENSOR PATTERN]  
    ///   Snail uses two invisible "sensor" rectangles to detect its environment:   
    ///     • wallSensor: Detects walls ahead (triggers turn)    
    ///     • edgeSensor: Detects floor ahead (no floor = turn)  
    ///   This is a common AI pattern in platformer games.      
    ///   [TEMPLATE METHOD PATTERN - Override]
    ///   Snail inherits Draw() from Enemy and provides its own Update(GameTime).
    ///   It reads the world through the injected IWorldQuery, so LevelManager
    ///   updates it like any other object (no type checks).
    ///   GRAVITY:
    ///   A snail that is not standing on a block falls until it lands on the nearest
    ///   floor. It only patrols while it stands on the floor.
    ///   SOLID PRINCIPLES APPLIED:  
    ///   [S] Single Responsibility Principle (SRP):      
    ///   Snail ONLY handles snail-specific patrol behavior.  
    ///   Common enemy logic (texture, animation, collision type) is in Enemy base. 
    ///   [O] Open/Closed Principle (OCP):    
    ///       New ground enemies (Spider, Beetle) can extend Enemy without 
    ///       modifying Snail or Enemy classes.   
    ///   [D] Dependency Inversion Principle (DIP): 
    ///       Snail receives an IWorldQuery - it doesn't create or own the world
    ///       data. This allows testing with a fake world.
    /// </summary>
    public class Snail : Enemy
    {
        private const float Gravity = 1500f;
        private const float MaxFallSpeed = 600f;
        private const float FellOutOfWorldY = 2000f; // a snail with no floor below is removed

        private readonly IWorldQuery _world;
        private float _speed = 40f;
        private int _direction = 1; // 1 for right, -1 for left
        private float _fallSpeed;

        // Physics bounds (slightly narrower than visual for a more forgiving hit)
        public override Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, 20, 16);

        public Snail(Texture2D texture, Vector2 position, IWorldQuery world) : base(texture, position)
        {
            _world = world;

            var walkAnim = new Animation(fps: 6, loop: true);
            walkAnim.AddFrame(new AnimationFrame(new Rectangle(10, 81, 25, 16)));
            walkAnim.AddFrame(new AnimationFrame(new Rectangle(58, 81, 25, 16)));
            walkAnim.AddFrame(new AnimationFrame(new Rectangle(106, 81, 25, 16)));

            // Reusing walk animation for all states since this snail is always moving.
            AnimationManager = new AnimationManager(walkAnim, walkAnim, walkAnim, walkAnim);
        }

        public override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            bool onFloor = ApplyGravity(dt);

            if (onFloor)
            {
                CheckPatrol();

                // Basic horizontal patrol movement
                Position = new Vector2(Position.X + _speed * _direction * dt, Position.Y);
            }

            if (Position.Y > FellOutOfWorldY) Kill();

            AnimationManager.Update(new Vector2(_direction, 0), gameTime);
        }

        // Falls and lands flush on the first block below. Returns true while standing on one.
        private bool ApplyGravity(float dt)
        {
            _fallSpeed = System.Math.Min(_fallSpeed + Gravity * dt, MaxFallSpeed);

            float bottom = Position.Y + Bounds.Height;
            float newY = Position.Y + _fallSpeed * dt;

            // Rounding up detects contact exactly (tile edges are whole pixels)
            var future = new Rectangle((int)Position.X, (int)System.Math.Ceiling(newY), Bounds.Width, Bounds.Height);

            float? floorTop = null;
            foreach (var block in _world.SolidBlocksIn(future))
            {
                if (block.Top < bottom - 0.01f) continue; // only blocks below the feet count
                if (floorTop == null || block.Top < floorTop) floorTop = block.Top;
            }

            if (floorTop != null)
            {
                Position = new Vector2(Position.X, floorTop.Value - Bounds.Height);
                _fallSpeed = 0;
                return true;
            }

            Position = new Vector2(Position.X, newY);
            return false;
        }

        private void CheckPatrol()
        {
            int lookAhead = _direction > 0 ? 22 : -5;

            // 1. Wall Sensor: Checking if we hit a solid block
            Rectangle wallSensor = new Rectangle((int)Position.X + lookAhead, (int)Position.Y, 5, 16);

            // 2. Edge Sensor: Checking if there is still floor ahead
            Rectangle edgeSensor = new Rectangle((int)Position.X + lookAhead, (int)Position.Y + 17, 5, 5);

            bool wallHit = _world.IsSolidAt(wallSensor);
            bool floorFound = _world.IsSolidAt(edgeSensor);

            // Flip if we hit a wall OR if we reach the end of the platform
            if (wallHit || !floorFound)
            {
                _direction *= -1;
            }
        }
    }
}