using System;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Systems
{
    /// <summary>
    ///   ParticleSystem CLASS - SMALL PIXEL EFFECTS (SPARKLES, PUFFS, DUST, SPARKS)
    ///   PURPOSE:
    ///   Makes every action readable: a sparkle when a cherry is taken, a puff when an enemy
    ///   is stomped, dust when the hero lands and red sparks when the hero is hurt. It
    ///   subscribes to the event bus, so no game object knows it exists. Particles are small
    ///   squares drawn with PixelTexture, in world coordinates (draw it with the camera
    ///   matrix, after the hero).
    ///   DESIGN PATTERNS APPLIED:
    ///   [OBJECT POOL] All particles live in one array of Capacity structs, created once.
    ///   Spawning takes a free slot and expiring frees it again, so nothing is allocated per
    ///   frame. When every slot is busy a new particle is dropped, never added.
    ///   [OBSERVER] A subscriber of IEventBus.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only moves, ages and draws particles. Which event makes which effect is the
    ///       small set of handlers at the top; randomness comes from a seeded Random so the
    ///       capture tour looks the same every run.
    /// </summary>
    public class ParticleSystem
    {
        /// <summary>One slot of the pool. A struct, so the array holds the data itself.</summary>
        private struct Particle
        {
            public bool Active;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Life;       // seconds left
            public float MaxLife;
            public int Size;         // pixels, a square
            public Color Color;
            public float Gravity;    // pixels/s^2 added to Velocity.Y
        }

        private const int DefaultCapacity = 256;

        private static readonly Color Gold = new Color(255, 220, 80);
        private static readonly Color Red = new Color(230, 50, 70);
        private static readonly Color DustColor = new Color(190, 180, 170);
        private static readonly Color Puff = new Color(235, 235, 235);
        private static readonly Color Green = new Color(110, 230, 120);
        private static readonly Color Sand = new Color(205, 170, 110);

        private readonly Particle[] _pool;
        private readonly Random _random = new Random(11);

        /// <param name="events">Where the effects are triggered from.</param>
        /// <param name="capacity">Size of the pool: the most particles alive at once.</param>
        public ParticleSystem(IEventBus events, int capacity = DefaultCapacity)
        {
            _pool = new Particle[capacity];

            events.Subscribe<CherryCollected>(e => Burst(e.Position + new Vector2(8, 8), 10, Gold, 70f, -40f, 0.5f, 120f));
            events.Subscribe<EnemyStomped>(e => Burst(e.Position + new Vector2(12, 14), 8, Puff, 80f, -20f, 0.4f, 60f));
            events.Subscribe<HeroLanded>(e => LandingDust(e.Position));
            events.Subscribe<HeroHurt>(e => Burst(e.Position, 10, Red, 120f, -60f, 0.45f, 200f));
            events.Subscribe<GoldenCherryCollected>(e => Burst(e.Position + new Vector2(8, 8), 16, Gold, 90f, -50f, 0.7f, 100f));
            events.Subscribe<ExtraLifeCollected>(e => Burst(e.Position + new Vector2(8, 8), 12, Red, 80f, -70f, 0.6f, 60f));
            events.Subscribe<CheckpointReached>(e => Burst(e.Position + new Vector2(13, 6), 10, Green, 70f, -50f, 0.5f, 80f));
            events.Subscribe<SpringBounced>(e => Burst(e.Position, 6, Puff, 60f, 10f, 0.3f, 0f));
            events.Subscribe<BlockCrumbled>(e => Burst(e.Position + new Vector2(8, 8), 8, Sand, 50f, -10f, 0.45f, 200f));
            events.Subscribe<LevelStarted>(_ => Clear()); // a restart must not resume old particles
        }

        /// <summary>Most particles alive at once.</summary>
        public int Capacity => _pool.Length;

        /// <summary>Particles alive now.</summary>
        public int ActiveCount
        {
            get
            {
                int count = 0;
                foreach (var particle in _pool)
                {
                    if (particle.Active) count++;
                }
                return count;
            }
        }

        /// <summary>Starts one particle in a free slot. Returns false (and does nothing) when the pool is full.</summary>
        public bool Spawn(Vector2 position, Vector2 velocity, float life, int size, Color color, float gravity = 0f)
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i].Active) continue;

                _pool[i] = new Particle
                {
                    Active = true,
                    Position = position,
                    Velocity = velocity,
                    Life = life,
                    MaxLife = life,
                    Size = size,
                    Color = color,
                    Gravity = gravity,
                };
                return true;
            }
            return false;
        }

        /// <summary>Removes every particle.</summary>
        public void Clear()
        {
            for (int i = 0; i < _pool.Length; i++) _pool[i].Active = false;
        }

        /// <summary>Moves and ages the particles; the ones whose life ran out free their slot.</summary>
        public void Update(float deltaSeconds)
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active) continue;

                _pool[i].Life -= deltaSeconds;
                if (_pool[i].Life <= 0f)
                {
                    _pool[i].Active = false;
                    continue;
                }

                _pool[i].Velocity.Y += _pool[i].Gravity * deltaSeconds;
                _pool[i].Position += _pool[i].Velocity * deltaSeconds;
            }
        }

        /// <summary>Draws the live particles as squares that fade out over their life.</summary>
        public void Draw(SpriteBatch spriteBatch)
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active) continue;

                float fade = _pool[i].Life / _pool[i].MaxLife;
                var area = new Rectangle((int)_pool[i].Position.X, (int)_pool[i].Position.Y, _pool[i].Size, _pool[i].Size);
                PixelTexture.Fill(spriteBatch, area, _pool[i].Color * fade);
            }
        }

        /// <summary>Particles flying out in all directions; <paramref name="lift"/> is added to the vertical speed (negative = up).</summary>
        private void Burst(Vector2 center, int count, Color color, float speed, float lift, float life, float gravity)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = _random.NextSingle() * MathHelper.TwoPi;
                float pace = speed * (0.4f + 0.6f * _random.NextSingle());
                var velocity = new Vector2((float)Math.Cos(angle) * pace, (float)Math.Sin(angle) * pace + lift);
                Spawn(center, velocity, life * (0.6f + 0.4f * _random.NextSingle()), 2 + _random.Next(2), color, gravity);
            }
        }

        /// <summary>Little clouds sliding left and right along the ground.</summary>
        private void LandingDust(Vector2 feet)
        {
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var velocity = new Vector2(side * (20f + 40f * _random.NextSingle()), -10f - 15f * _random.NextSingle());
                Spawn(feet + new Vector2(side * 4f, -2f), velocity, 0.3f + 0.1f * _random.NextSingle(), 3, DustColor);
            }
        }
    }
}
