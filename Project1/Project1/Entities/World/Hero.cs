using CherryCollector.Core;
using CherryCollector.Entities.Base;
using CherryCollector.Levels;
using CherryCollector.States.HeroStates;
using CherryCollector.Systems;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CherryCollector.Graphics;
using System;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///         Hero CLASS - PLAYER CHARACTER       
    ///   PURPOSE:   
    ///   The main player-controlled character. Handles input, movement, collisions, 
    ///   animations, damage, and death. The Hero is the central entity of gameplay.
    ///   COMBAT RULES:
    ///     • Landing on an enemy from above (falling, feet at its top) stomps it:
    ///       the enemy dies, the hero bounces and loses no life
    ///     • Any other enemy or spike contact costs a life, starts a 1 s hurt
    ///       cooldown and knocks the hero away from the hazard's center
    ///     • Two kinds of respawn: Reset() starts a new game (lives back to
    ///       GameSettings.MaxLives), Respawn() moves to a level's spawn point and
    ///       keeps the lives (next level)
    ///     • Landing on two overlapping enemies in the same frame stomps both
    ///       and never hurts the hero
    ///     • Falling out of the level costs a life; with lives left the hero is put back at
    ///       LevelManager.RespawnPoint (the last checkpoint, else the level start), with
    ///       the hurt cooldown running. Without lives left it dies (game over)
    ///     • A spring pad (CollisionType.Spring) launches the hero when it is not rising
    ///     • TryGainLife() adds one life up to GameSettings.MaxLives (extra-life heart)
    ///     • A platform that moves (ICarrier) under the hero's feet carries the hero
    ///       (PhysicsManager.Carry, so a wall stops the hero and the platform slides away); a
    ///       crumbling block (IStandable) is told that the hero stands on it
    ///   COMPONENT DEPENDENCIES:    
    ///     • PhysicsManager: Handles gravity, velocity, collision resolution (private;
    ///       states use ApplyPhysics()/StopJump())
    ///     • AnimationManager: Manages sprite animations (idle, walk, hurt, death)  
    ///     • IInputReader: Abstracts player input (keyboard, gamepad, etc.); read once per
    ///       Update into an InputState that NormalState and PhysicsManager use
    ///     • IEventBus: Hero publishes EnemyStomped, HeroHurt, HeroDied, HeroJumped, HeroLanded,
    ///       SpringBounced, HeroRespawned
    ///     • SquashStretch: Draw scale at jump and landing (the hitbox never changes)
    ///     • CollisionManager: Detects collisions with world objects
    ///     • LevelManager: Provides access to current level objects (private)
    ///     • GameSettings: Provides MaxLives (normal or hardcore)  
    ///   DESIGN PATTERNS APPLIED:     
    ///   [STATE PATTERN]  
    ///   Hero uses IHeroState to change behavior at runtime: 
    ///     • NormalState: Full player control, physics active  
    ///     • DeadState: No input, death animation plays    
    ///   SetState() transitions between states, Enter() initializes new state.      
    ///   [OBSERVER PATTERN]  
    /// Hero publishes events that other objects subscribe to:     
    ///  • LivesChanged: UIManager subscribes to update HUD display     
    ///     • Died: raised when the lives reach 0
    ///     • The same facts also go to the IEventBus (EnemyStomped, HeroHurt, HeroDied,
    ///       HeroJumped, HeroLanded), so sound, particles and stats can listen without
    ///       Hero knowing them
    ///   [STRATEGY PATTERN]    
    ///   IInputReader allows swapping input methods without changing Hero code.     
    ///   In the game it is a PolledInput around keyboard + gamepad; capture mode uses a script.
    ///   [DELEGATION PATTERN] 
    ///   Hero delegates responsibilities to specialized managers: 
    ///     • Physics → PhysicsManager     
    ///   • Animation → AnimationManager      
    ///     • Input → IInputReader  
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Single Responsibility Principle (SRP):    
    ///       Hero coordinates its subsystems but doesn't implement physics or       
    ///       animation logic itself. Each responsibility is delegated.  
    ///   [O] Open/Closed Principle (OCP):  
    ///       New states (PowerUpState, InvincibleState) can be added without
    ///       modifying Hero - just create new IHeroState implementations.      
    ///   [D] Dependency Inversion Principle (DIP):    
    ///       Hero depends on abstractions (IInputReader, IHeroState), not concrete  
    ///       implementations. This enables testing and flexibility.   
    ///   [I] Interface Segregation Principle (ISP): 
    ///       Hero implements IGameObject and IMovable - exactly what's needed.      
    ///       IMovable adds movement properties (Position, Speed, Width, Height).   
    /// </summary>
    public class Hero : IGameObject, IMovable
    {
        private const int FixedWidth = 26;
        private const int FixedHeight = 28;

        public Vector2 Position { get; private set; }
        public Vector2 Speed { get; private set; }
        private readonly IInputReader _inputReader;

        /// <summary>The input of the current frame, read once at the start of Update (movement for NormalState and animation).</summary>
        public InputState Input { get; private set; }

        // IMovable lets PhysicsManager write the position; nobody else can through Hero's public API
        Vector2 IMovable.Position
        {
            get => Position;
            set => Position = value;
        }
        public int Width => FixedWidth;
        public int Height => FixedHeight;
        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Width, Height);
        public CollisionType CollisionType => CollisionType.Hero;

        // DESIGN PATTERN - Observer Pattern: Events that other classes (Observers) can subscribe to
        public event EventHandler<int> LivesChanged;
        public event EventHandler Died;

        public AnimationManager AnimationManager { get; private set; }


        // SOLID - Dependency Inversion: We depend on the managers, not the implementation details.
        private readonly PhysicsManager _physicsManager;
        private readonly LevelManager _levelManager;
        private readonly CollisionManager _collisionManager;
        private readonly GameSettings _settings;
        private readonly IEventBus _events;
        private readonly SquashStretch _squash = new SquashStretch();

        /// <summary>Current velocity (read-only view of the physics state).</summary>
        public Vector2 Velocity => _physicsManager.Velocity;

        private IHeroState _currentState;
        private int _lives;

        // Encapsulated property that notifies observers via the Observer Pattern
        public int Lives
        {
            get => _lives;
            private set
            {
                _lives = value;
                // Notify Observers that something changed
                LivesChanged?.Invoke(this, _lives);

                if (_lives <= 0)
                {
                    Died?.Invoke(this, EventArgs.Empty);
                    _events.Publish(new HeroDied());
                }
            }
        }
        private float _hurtTimer;
        private float _previousBottom;
        private ICarrier _carrier; // the moving platform the hero stood on at the end of the last frame
        private bool _wasFalling; // falling when this frame's collisions started (see IsStomping)
        private const float StompTolerance = 6f;
        private const float HurtCooldown = 1.0f;
        private const int FallOutDepth = 1520; // below the level's bottom; y 2000 for a one-screen (480 px) level


        public Hero(Texture2D walk, Texture2D idle, Texture2D hurt, Texture2D death, IInputReader input, LevelManager levelManager, CollisionManager collisionManager, PhysicsManager physicsManager, GameSettings settings, IEventBus events)
        {
            _inputReader = input;
            _events = events;
            _levelManager = levelManager;
            _collisionManager = collisionManager;
            _physicsManager = physicsManager;
            _settings = settings;

            AnimationManager = new AnimationManager(
                new IdleAnimation(idle),
                new WalkAnimation(walk),
                new HurtAnimation(hurt),
                new DeathAnimation(death));

            Speed = new Vector2(150f, 0);

            // Set initial state
            SetState(new NormalState());
        }


        public void SetState(IHeroState newState)
        {
            _currentState = newState;
            _currentState.Enter(this);
        }

        /// <summary>Runs gravity, jumping and collision resolution (called by NormalState).</summary>
        public void ApplyPhysics(GameTime gameTime)
        {
            _physicsManager.WorldWidth = _levelManager.LevelWidth; // the hero may walk to the level's edge, not the screen's
            _physicsManager.Update(this, Input, _levelManager.CurrentLevelObjects, gameTime);

            if (_physicsManager.JumpedThisUpdate)
            {
                _squash.Jump();
                _events.Publish(new HeroJumped(Feet));
            }
            if (_physicsManager.LandedThisUpdate)
            {
                _squash.Land();
                _events.Publish(new HeroLanded(Feet));
            }
        }

        /// <summary>Bottom center of the hero: where dust and landing effects belong.</summary>
        private Vector2 Feet => new Vector2(Position.X + Width / 2f, Position.Y + Height);

        /// <summary>Cuts a rising jump short (called by DeadState).</summary>
        public void StopJump()
        {
            _physicsManager.CancelJump();
        }

        /// <summary>Takes away the hero's walking speed (called by DeadState).</summary>
        public void StopMoving()
        {
            Speed = Vector2.Zero;
        }

        public void Update(GameTime gameTime)
        {
            Input = _inputReader.ReadInput(); // once per frame: the pressed fields are edges
            _levelManager.HeroCenter = Bounds.Center.ToVector2(); // frogs and turrets look at it
            // The platform moved before us this frame; walls still stop the hero
            if (_carrier != null) _physicsManager.Carry(this, _carrier.Delta.ToVector2(), _levelManager.CurrentLevelObjects);
            _squash.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            _previousBottom = Position.Y + Height;
            _currentState.Update(this, gameTime);

            // Decided once per frame: the first stomp bounces the hero upwards, and a second
            // enemy hit in the same frame must still count as a stomp.
            _wasFalling = _physicsManager.Velocity.Y > 0;

            _collisionManager.CheckCollisions(this, _levelManager.CurrentLevelObjects);
            FeelTheGround();

            if (_hurtTimer > 0)
                _hurtTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Falling out of the world costs a life (on the last life: game over, see FallOutOfLevel).
            // Measured from the level's bottom, so a level of any height works.
            if (Position.Y > _levelManager.LevelHeight + FallOutDepth && !(_currentState is DeadState))
            {
                FallOutOfLevel();
            }
        }

        // With lives left the fall costs one and the hero starts again at the last checkpoint
        private void FallOutOfLevel()
        {
            if (Lives <= 1)
            {
                Lives = 0;
                SetState(new DeadState());
                return;
            }

            Lives--;
            Respawn(_levelManager.RespawnPoint);
            _hurtTimer = HurtCooldown; // a moment of safety, shown by the blinking
            _events.Publish(new HeroRespawned(Position)); // first: the camera jumps, then the hit shakes it
            _events.Publish(new HeroHurt(Lives, Bounds.Center.ToVector2()));
        }

        // Tells the objects under the feet that the hero stands on them (see IStandable, ICarrier)
        private void FeelTheGround()
        {
            _carrier = null;
            if (!_physicsManager.IsGrounded) return;

            // A strip just below the feet: the body stands flush, so Bounds alone would only touch the top edge
            var feet = new Rectangle(Bounds.X, (int)Math.Round(Position.Y + Height), Width, 2);
            foreach (var obj in _levelManager.CurrentLevelObjects)
            {
                if (!feet.Intersects(obj.Bounds)) continue;

                if (obj is IStandable standable) standable.OnStoodOn();
                if (_carrier == null && obj is ICarrier carrier) _carrier = carrier;
            }
        }

        /// <summary>Adds one life when below the maximum. False (nothing changes) when the hero has full lives.</summary>
        public bool TryGainLife()
        {
            if (_currentState is DeadState || Lives >= _settings.MaxLives) return false;

            Lives++;
            return true;
        }

        public void OnCollision(IGameObject other)
        {
            if (_currentState is DeadState) return;

            if (other is Enemy enemy)
            {
                if (enemy.IsDead) return;

                if (IsStomping(enemy))
                {
                    enemy.Kill();
                    _events.Publish(new EnemyStomped(enemy.Position));
                    _physicsManager.ApplyStompBounce();
                    return;
                }
            }

            if (other.CollisionType == CollisionType.Spring && _physicsManager.Velocity.Y >= 0)
            {
                _physicsManager.ApplySpringBounce();
                _events.Publish(new SpringBounced(Feet));
                return;
            }

            if (_hurtTimer > 0) return;

            if (other.CollisionType == CollisionType.Spike || other.CollisionType == CollisionType.Enemy)
            {
                TakeDamage(other);
            }

        }


        /// <summary>New game: moves to the spawn point and refills the lives from GameSettings.</summary>
        public void Reset(Vector2 spawnPosition)
        {
            Respawn(spawnPosition);
            Lives = _settings.MaxLives;
        }

        /// <summary>
        /// Moves to the spawn point (e.g. a new level) and keeps the current lives.
        /// Also clears the hurt cooldown, knockback, velocity and animation.
        /// </summary>
        public void Respawn(Vector2 spawnPosition)
        {
            Position = spawnPosition;
            _levelManager.HeroCenter = Bounds.Center.ToVector2();
            _carrier = null;
            _hurtTimer = 0;
            Speed = new Vector2(150f, 0);

            // Clean reset of physics
            _physicsManager.Reset();
            AnimationManager.Reset();
            _squash.Reset();

            SetState(new NormalState());
        }

        private void TakeDamage(IGameObject spike)
        {
            Lives--;
            _hurtTimer = HurtCooldown;
            _events.Publish(new HeroHurt(Lives, Bounds.Center.ToVector2()));

            if (Lives <= 0) SetState(new DeadState());
            else
            {
                AnimationManager.PlayHurt();
                Bounce(spike);
            }
        }

        // Hero is falling and was at/above the enemy's top last frame (within a few px)
        private bool IsStomping(Enemy enemy)
        {
            return _wasFalling && _previousBottom <= enemy.Bounds.Top + StompTolerance;
        }

        private void Bounce(IGameObject hazard)
        {
            // Delegate bounce physics to the manager
            _physicsManager.ApplyBounce();

            // Push away from the hazard's center; the manager applies it through collision resolution
            float heroCenter = Bounds.Center.X;
            float hazardCenter = hazard.Bounds.Center.X;
            _physicsManager.ApplyKnockback(heroCenter >= hazardCenter ? 1 : -1);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (_hurtTimer > 0 && (int)(_hurtTimer * 20) % 2 == 0) return;
            var anim = AnimationManager.CurrentAnimation;
            if (anim?.CurrentFrame == null) return;

            var effect = AnimationManager.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            // Squash and stretch scale around the bottom center, so the feet stay on the ground
            var source = anim.CurrentFrame.SourceRectangle;
            var origin = new Vector2(source.Width / 2f, source.Height);
            spriteBatch.Draw(anim.Texture, Position + origin, source, Color.White, 0f, origin, _squash.Scale, effect, 0f);
        }
    }
}
