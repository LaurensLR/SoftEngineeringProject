using CherryCollector.Systems;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class ParticleSystemTests
    {
        private readonly GameEvents _events = new GameEvents();

        [Fact]
        public void Spawn_PastThePoolSize_DropsTheParticleInsteadOfGrowing()
        {
            var particles = new ParticleSystem(_events, capacity: 4);

            for (int i = 0; i < 4; i++)
                Assert.True(particles.Spawn(Vector2.Zero, Vector2.Zero, 1f, 2, Color.White));

            Assert.False(particles.Spawn(Vector2.Zero, Vector2.Zero, 1f, 2, Color.White));
            Assert.Equal(4, particles.ActiveCount);
            Assert.Equal(4, particles.Capacity);
        }

        [Fact]
        public void ManyEvents_NeverGoPastTheCapacity()
        {
            var particles = new ParticleSystem(_events, capacity: 20);

            for (int i = 0; i < 50; i++)
            {
                _events.Publish(new CherryCollected(new Vector2(10, 10)));
                _events.Publish(new HeroHurt(2, new Vector2(10, 10)));
            }

            Assert.Equal(20, particles.ActiveCount);
            Assert.Equal(20, particles.Capacity);
        }

        [Fact]
        public void Particles_Expire_AndTheirSlotsAreReused()
        {
            var particles = new ParticleSystem(_events, capacity: 3);
            for (int i = 0; i < 3; i++) particles.Spawn(Vector2.Zero, Vector2.Zero, 0.5f, 2, Color.White);

            particles.Update(0.3f);
            Assert.Equal(3, particles.ActiveCount);

            particles.Update(0.3f);
            Assert.Equal(0, particles.ActiveCount);
            Assert.True(particles.Spawn(Vector2.Zero, Vector2.Zero, 0.5f, 2, Color.White), "a freed slot can be used again");
        }

        [Theory]
        [InlineData("cherry")]
        [InlineData("stomp")]
        [InlineData("land")]
        [InlineData("hurt")]
        public void EachEvent_SpawnsParticles(string which)
        {
            var particles = new ParticleSystem(_events);

            switch (which)
            {
                case "cherry": _events.Publish(new CherryCollected(new Vector2(50, 50))); break;
                case "stomp": _events.Publish(new EnemyStomped(new Vector2(50, 50))); break;
                case "land": _events.Publish(new HeroLanded(new Vector2(50, 50))); break;
                default: _events.Publish(new HeroHurt(1, new Vector2(50, 50))); break;
            }

            Assert.True(particles.ActiveCount > 0);
        }

        [Fact]
        public void Particles_AreAllGone_AfterTheirLifetime()
        {
            var particles = new ParticleSystem(_events);
            _events.Publish(new CherryCollected(new Vector2(50, 50)));
            _events.Publish(new EnemyStomped(new Vector2(50, 50)));
            _events.Publish(new HeroLanded(new Vector2(50, 50)));
            _events.Publish(new HeroHurt(1, new Vector2(50, 50)));

            for (int i = 0; i < 120; i++) particles.Update(1f / 60f); // two seconds

            Assert.Equal(0, particles.ActiveCount);
        }

        [Fact]
        public void NewLevel_ClearsTheParticles()
        {
            var particles = new ParticleSystem(_events);
            _events.Publish(new CherryCollected(new Vector2(50, 50)));

            _events.Publish(new LevelStarted(2));

            Assert.Equal(0, particles.ActiveCount);
        }
    }
}
