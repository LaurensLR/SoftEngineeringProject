using CherryCollector.Core;
using CherryCollector.Systems.Input;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace CherryCollector.Systems
{
    /// <summary>
    ///      PhysicsManager CLASS - PHYSICS SIMULATION SYSTEM 
    ///   PURPOSE:    
    ///   Centralized physics system that handles gravity, velocity, jumping, and    
    ///   collision resolution for movable entities (Hero). 
    ///   JUMP FEEL:
    ///     • A jump needs a fresh press (InputState.JumpPressed; holding the key never bunny-hops)
    ///     • Coyote time: a jump still works shortly after leaving a ledge
    ///     • Jump buffer: a press shortly before landing jumps on landing
    ///     • Variable height: releasing the key early cuts the rise
    ///     • Knockback: a short horizontal push that ignores input (walls still stop it)
    ///     • Bodies land flush on the tile top, so IsGrounded stays true while standing
    ///   ONE-WAY PLATFORMS (CollisionType.OneWay):
    ///     • Only solid for a body that is falling or standing with its feet at or above the top
    ///     • A body rising (jumping up through it) or beside it is not stopped
    ///     • A fresh Down press (InputState.DropPressed) while standing switches the one-way
    ///       platform under the feet off for DropTime seconds, so the body falls through it
    ///       (a platform below it still catches the body)
    ///   SPRING: ApplySpringBounce() launches higher than a jump (Hero calls it when it touches a pad)
    ///   DESIGN PATTERNS APPLIED:    
    ///   [COMPONENT PATTERN / MANAGER PATTERN]       
    ///   PhysicsManager encapsulates all physics logic in one place.     
    ///   Hero doesn't calculate physics - it delegates to this manager.   
    ///   This makes physics:  
    ///     • Reusable (other entities could use it)    
    ///     • Testable (can unit test physics in isolation)  
    ///    • Maintainable (physics changes don't touch Hero code)   
    ///   [SEPARATION OF CONCERNS]    
    ///   Physics (movement, gravity, collision) is separated from:   
    ///    • Input (handled by IInputReader)
    ///     • Animation (handled by AnimationManager) 
    ///     • Game logic (handled by Hero states)
    ///   SOLID PRINCIPLES APPLIED:     
    ///   [S] Single Responsibility Principle (SRP):  
    ///       PhysicsManager ONLY handles physics calculations.    
    ///       It doesn't read input, play animations, or track lives.    
    ///   [O] Open/Closed Principle (OCP):
    ///       New physics features (double jump, wall slide) can be added without    
    ///       modifying existing Hero or NormalState code.
    ///   [D] Dependency Inversion Principle (DIP):   
    ///       PhysicsManager works with IMovable interface.
    ///       It doesn't depend on Hero specifically - could work with any movable.  
    ///   PHYSICS CONSTANTS:       
    ///     • Gravity: 1500 pixels/sec² (downward acceleration)   
    ///     • JumpStrength: -450 pixels/sec (initial upward velocity)    
    ///     • BounceStrength: -350 pixels/sec (damage bounce)     
    ///     • StompBounceStrength: -300 pixels/sec (bounce after stomping an enemy)
    ///     • SpringStrength: -650 pixels/sec (spring pad); DropTime 0.2 s (one-way platforms off after Down)
    ///     • MaxFallSpeed: 600 pixels/sec (prevents tunnelling through tiles)
    ///     • JumpCutFactor 0.45, CoyoteTime 0.1 s, JumpBufferTime 0.12 s
    ///     • Knockback: 200 pixels/sec for 0.15 s
    ///     • WorldWidth: level width in pixels, set by the caller (prevents leaving the level)
    ///     • MaxPenetrationMap: 24 pixels (max overlap correction)  
    /// </summary>
    public class PhysicsManager
    {
        private const float SkinWidth = 0.01f;
        private const float RectTruncationSlop = 1f; // The (int) cast on the hero's rect can hide up to 1 px of overlap on the right side
        private const float MaxPenetrationMap = 24f; // Allow fixing overlap up to 24 pixels (player height is 28)

        // Physics constants
        private float _gravity = 1500f;
        private float _jumpStrength = -450f;
        private float _bounceStrength = -350f;
        private float _stompBounceStrength = -300f;
        private float _springStrength = -650f;   // about 140 px high: more than 2x a normal jump (67 px)

        // Jump feel constants
        private const float MaxFallSpeed = 600f;     // Cap to avoid tunnelling through blocks
        private const float JumpCutFactor = 0.45f;   // Upward speed kept when jump is released early
        private const float CoyoteTime = 0.1f;       // Grace period to jump after leaving a ledge
        private const float JumpBufferTime = 0.12f;  // Grace period for a jump pressed before landing
        private const float KnockbackTime = 0.15f;   // Input is ignored while knocked back
        private const float KnockbackSpeed = 200f;
        private const float DropTime = 0.2f;         // The platform dropped from is ignored this long
        private const float DropReach = 12f;         // It may sink this far meanwhile (a lift going down); less than a tile

        // Jump feel state
        private bool _jumpRising;   // True only for a real jump, so bounces are never cut short
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _knockbackTimer;
        private float _knockbackVx;
        private float _dropTimer;
        private float _dropFromY;   // Where the feet were when the drop started

        /// <summary>Right edge of the level in pixels; the left edge is x = 0. Defaults to one 800 px screen.</summary>
        public int WorldWidth { get; set; } = 800;

        public Vector2 Velocity { get; set; }
        public bool IsGrounded { get; private set; }

        /// <summary>True when the last Update started a jump (Hero publishes HeroJumped from it).</summary>
        public bool JumpedThisUpdate { get; private set; }

        /// <summary>True when the last Update ended on the ground after the update before it did not (Hero publishes HeroLanded).</summary>
        public bool LandedThisUpdate { get; private set; }

        public void CancelJump()
        {
            if (Velocity.Y < 0)
                Velocity = new Vector2(Velocity.X, 0);
        }

        public void ApplyBounce()
        {
            Velocity = new Vector2(Velocity.X, _bounceStrength);
            IsGrounded = false;
            _jumpRising = false;
            _coyoteTimer = 0; // a bounce can't be turned into a full jump
        }

        /// <summary>Smaller upward bounce used after stomping an enemy. Never weakens a spring launch of the same frame.</summary>
        public void ApplyStompBounce()
        {
            Velocity = new Vector2(Velocity.X, Math.Min(Velocity.Y, _stompBounceStrength));
            IsGrounded = false;
            _jumpRising = false;
            _coyoteTimer = 0;
        }

        /// <summary>A spring pad launches the body upwards, higher than a jump. It cannot be cut short.</summary>
        public void ApplySpringBounce()
        {
            Velocity = new Vector2(Velocity.X, _springStrength);
            IsGrounded = false;
            _jumpRising = false;
            _coyoteTimer = 0;
            _jumpBufferTimer = 0;
        }

        /// <summary>
        /// Moves the body with the platform it stands on (ICarrier.Delta), before its own Update.
        /// Sideways a wall or the level edge stops the body like a walk does (the platform slides on
        /// without it). Up or down the body only moves when that does not put it inside a block.
        /// </summary>
        public void Carry(IMovable entity, Vector2 delta, List<IGameObject> worldObjects)
        {
            float moveX = CalculateHorizontalAllowance(entity, delta.X, worldObjects);
            entity.Position = new Vector2(entity.Position.X + moveX, entity.Position.Y);

            if (delta.Y == 0) return;
            var moved = new Rectangle((int)entity.Position.X, (int)(entity.Position.Y + delta.Y), entity.Width, entity.Height);
            foreach (var obj in worldObjects)
            {
                if (obj.CollisionType == CollisionType.Block && obj.Bounds.Intersects(moved)) return;
            }
            entity.Position = new Vector2(entity.Position.X, entity.Position.Y + delta.Y);
        }

        /// <summary>
        /// Pushes the entity horizontally for a short time, ignoring input.
        /// The push still goes through collision resolution, so walls stop it.
        /// </summary>
        /// <param name="direction">-1 = left, 1 = right</param>
        public void ApplyKnockback(float direction)
        {
            _knockbackVx = Math.Sign(direction) * KnockbackSpeed;
            _knockbackTimer = KnockbackTime;
        }

        public void Reset()
        {
            Velocity = Vector2.Zero;
            IsGrounded = false;
            _jumpRising = false;
            _coyoteTimer = 0;
            _jumpBufferTimer = 0;
            _knockbackTimer = 0;
            _dropTimer = 0;
        }


        public void Update(IMovable entity, InputState input, List<IGameObject> worldObjects, GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            bool wasGrounded = IsGrounded;
            JumpedThisUpdate = false;

            // 1. Jump handling: a jump needs a fresh press (no auto bunny-hop)
            bool jumpHeld = input.JumpHeld;
            bool jumpPressed = input.JumpPressed;

            _coyoteTimer = IsGrounded ? CoyoteTime : Math.Max(0, _coyoteTimer - dt);
            _jumpBufferTimer = jumpPressed ? JumpBufferTime : Math.Max(0, _jumpBufferTimer - dt);
            _knockbackTimer = Math.Max(0, _knockbackTimer - dt);
            _dropTimer = Math.Max(0, _dropTimer - dt);
            if (input.DropPressed && IsGrounded)
            {
                _dropTimer = DropTime;
                _dropFromY = entity.Position.Y + entity.Height;
            }

            float newVy = Velocity.Y;

            if (_jumpBufferTimer > 0 && _coyoteTimer > 0)
            {
                newVy = _jumpStrength;
                _jumpBufferTimer = 0;
                _coyoteTimer = 0;
                _jumpRising = true;
                IsGrounded = false;
                JumpedThisUpdate = true;
            }
            else if (_jumpRising && !jumpHeld && newVy < 0)
            {
                // Variable jump height: released early, cut the rise
                newVy *= JumpCutFactor;
                _jumpRising = false;
            }

            if (newVy >= 0) _jumpRising = false;

            // 2. Gravity with fall speed cap
            newVy = Math.Min(newVy + _gravity * dt, MaxFallSpeed);

            // 3. Horizontal movement (knockback overrides input)
            float newVx = _knockbackTimer > 0 ? _knockbackVx : input.MoveX * entity.Speed.X;

            Velocity = new Vector2(newVx, newVy);

            // 4. Apply Movement with Collision Resolution
            Move(entity, Velocity * dt, worldObjects);

            LandedThisUpdate = !wasGrounded && IsGrounded;
        }

        private void Move(IMovable entity, Vector2 amount, List<IGameObject> worldObjects)
        {
            // Horizontal
            float moveX = CalculateHorizontalAllowance(entity, amount.X, worldObjects);
            entity.Position = new Vector2(entity.Position.X + moveX, entity.Position.Y);

            // Vertical
            float moveY = ResolveVerticalCollision(entity, amount.Y, worldObjects);
            entity.Position = new Vector2(entity.Position.X, entity.Position.Y + moveY);
        }

        private float CalculateHorizontalAllowance(IMovable movable, float desiredMoveX, List<IGameObject> worldObjects)
        {
            if (Math.Abs(desiredMoveX) < SkinWidth) return 0;

            float moveX = desiredMoveX;
            Rectangle futureRect = new Rectangle(
                (int)(movable.Position.X + desiredMoveX),
                (int)movable.Position.Y,
                movable.Width,
                movable.Height
            );

            // Boundary Check
            if (futureRect.Left < 0) moveX = Math.Max(moveX, -movable.Position.X);
            else if (futureRect.Right > WorldWidth) moveX = Math.Min(moveX, WorldWidth - movable.Position.X - movable.Width);

            foreach (var obj in worldObjects)
            {
                if (obj.CollisionType != CollisionType.Block) continue;
                if (Vector2.Distance(movable.Position, new Vector2(obj.Bounds.X, obj.Bounds.Y)) > 100) continue;
                if (!futureRect.Intersects(obj.Bounds)) continue;

                if (desiredMoveX > 0) // Right
                {
                    float distance = obj.Bounds.Left - (movable.Position.X + movable.Width);
                    if (distance >= -RectTruncationSlop) moveX = Math.Min(moveX, distance);
                }
                else // Left
                {
                    float distance = obj.Bounds.Right - movable.Position.X;
                    if (distance <= SkinWidth) moveX = Math.Max(moveX, distance);
                }
            }
            return moveX;
        }

        private bool CanLandOn(IMovable movable, Rectangle top, float desiredMoveY)
        {
            if (desiredMoveY <= 0) return false;
            if (_dropTimer > 0 && top.Top < _dropFromY + DropReach) return false;
            return movable.Position.Y + movable.Height <= top.Top + SkinWidth;
        }

        private float ResolveVerticalCollision(IMovable movable, float desiredMoveY, List<IGameObject> worldObjects)
        {
            float moveY = desiredMoveY;
            IsGrounded = false; // Assume air until proven grounded

            // Tile edges are whole pixels: rounding toward the move direction detects contact
            // exactly, so a falling body lands flush on the tile top (no 0.4 px float jitter
            // that made IsGrounded flip every other frame while standing still).
            float futureY = movable.Position.Y + desiredMoveY;
            Rectangle futureRect = new Rectangle(
                (int)movable.Position.X,
                desiredMoveY > 0 ? (int)Math.Ceiling(futureY) : (int)Math.Floor(futureY),
                movable.Width,
                movable.Height
            );

            foreach (var obj in worldObjects)
            {
                bool oneWay = obj.CollisionType == CollisionType.OneWay;
                if (obj.CollisionType != CollisionType.Block && !oneWay) continue;
                if (Vector2.Distance(movable.Position, new Vector2(obj.Bounds.X, obj.Bounds.Y)) > 100) continue;
                if (!futureRect.Intersects(obj.Bounds)) continue;

                // A one-way platform only catches a body coming down from above (feet at or above its top)
                if (oneWay && !CanLandOn(movable, obj.Bounds, desiredMoveY)) continue;

                if (desiredMoveY > 0) // Falling
                {
                    float distance = obj.Bounds.Top - (movable.Position.Y + movable.Height);


                    // This catches the case where gravity pulled us 5-10 pixels deep in one frame.
                    if (distance >= -MaxPenetrationMap)
                    {
                        moveY = Math.Min(moveY, distance);
                        IsGrounded = true;
                        Velocity = new Vector2(Velocity.X, 0); // Stop falling
                    }
                }
                else if (desiredMoveY < 0) // Jumping
                {
                    float distance = obj.Bounds.Bottom - movable.Position.Y;
                    if (distance <= MaxPenetrationMap) // Allow snap down if we hit head deep
                    {
                        moveY = Math.Max(moveY, distance);
                        Velocity = new Vector2(Velocity.X, 0); // Bonk head
                    }
                }
            }
            return moveY;
        }
    }
}