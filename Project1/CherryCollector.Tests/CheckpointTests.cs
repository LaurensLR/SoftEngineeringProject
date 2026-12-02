using CherryCollector.Core;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.Systems;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>Checkpoint flags (C3) and the respawn after falling out of the level.</summary>
    public class CheckpointTests
    {
        // Two flags on the floor row; the hero starts at the left
        private static readonly string[] Map =
        {
            "P..F.....F...D",
            "##############",
        };

        private readonly GameEvents _events = new GameEvents();
        private readonly FakeInput _input = new FakeInput();

        private LevelManager CreateLevel(params string[][] maps) =>
            TestWorld.CreateLevelManager(_events, maps.Length == 0 ? new[] { Map } : maps);

        private static Checkpoint[] Flags(LevelManager level) => level.CurrentLevelObjects.OfType<Checkpoint>().ToArray();

        [Fact]
        public void RespawnPoint_WithoutAFlag_IsTheSpawnPoint()
        {
            var level = CreateLevel();

            Assert.Equal(level.SpawnPoint, level.RespawnPoint);
        }

        [Fact]
        public void Flag_StartsLowered_AndSitsOnItsTileWithTheHeroFeetOnTheTileBottom()
        {
            var flag = Flags(CreateLevel())[0];

            Assert.False(flag.IsRaised);
            Assert.Equal(new Vector2(48, 0 + 16 - 28), flag.RespawnPoint);
            Assert.Equal(CollisionType.Item, flag.CollisionType);
        }

        [Fact]
        public void TouchingAFlag_RaisesIt_AndPublishesTheRespawnPoint_OnlyOnce()
        {
            var level = CreateLevel();
            var flag = Flags(level)[0];
            var reached = new List<CheckpointReached>();
            _events.Subscribe<CheckpointReached>(reached.Add);

            flag.OnCollision(new StubHero());
            flag.OnCollision(new StubHero()); // still standing on it

            Assert.True(flag.IsRaised);
            Assert.Single(reached);
            Assert.Equal(flag.RespawnPoint, reached[0].Position);
        }

        [Fact]
        public void AnythingButTheHero_DoesNotRaiseTheFlag()
        {
            var flag = Flags(CreateLevel())[0];

            flag.OnCollision(new Cherry(null, Vector2.Zero));

            Assert.False(flag.IsRaised);
        }

        [Fact]
        public void LevelManager_RemembersTheFlag_AndLowersTheOtherOne()
        {
            var level = CreateLevel();
            var flags = Flags(level);

            flags[0].OnCollision(new StubHero());
            Assert.Equal(flags[0].RespawnPoint, level.RespawnPoint);
            Assert.True(flags[0].IsRaised);

            flags[1].OnCollision(new StubHero());
            Assert.Equal(flags[1].RespawnPoint, level.RespawnPoint);
            Assert.True(flags[1].IsRaised);
            Assert.False(flags[0].IsRaised, "only the last flag stays up");
        }

        [Fact]
        public void GoingBackToAnEarlierFlag_MakesItTheRespawnPointAgain()
        {
            var level = CreateLevel();
            var flags = Flags(level);
            flags[0].OnCollision(new StubHero());
            flags[1].OnCollision(new StubHero());

            flags[0].OnCollision(new StubHero());

            Assert.Equal(flags[0].RespawnPoint, level.RespawnPoint);
            Assert.True(flags[0].IsRaised);
            Assert.False(flags[1].IsRaised);
        }

        [Fact]
        public void LoadingALevel_ForgetsTheCheckpoint()
        {
            var level = CreateLevel(Map, Map);
            Flags(level)[1].OnCollision(new StubHero());

            level.ResetLevel(); // restart: the flags are new and lowered

            Assert.Equal(level.SpawnPoint, level.RespawnPoint);
            Assert.All(Flags(level), f => Assert.False(f.IsRaised));

            Flags(level)[0].OnCollision(new StubHero());
            level.NextLevel();

            Assert.Equal(level.SpawnPoint, level.RespawnPoint);
        }

        // ===== The hero falls out of the level =====

        private Hero FallingHero(LevelManager level, GameSettings settings = null)
        {
            level.CurrentLevelObjects.Clear(); // no floor: the hero falls
            return TestWorld.CreateHero(_input, level, new Vector2(20, 0), settings, _events);
        }

        private static void FallUntil(Hero hero, Func<bool> done)
        {
            for (int i = 0; i < 600 && !done(); i++) hero.Update(TestWorld.Frame());
            Assert.True(done(), "the hero should have fallen out of the level");
        }

        [Fact]
        public void FallingOut_WithLivesLeft_CostsALife_AndRespawnsAtTheLastCheckpoint()
        {
            var level = CreateLevel();
            var checkpoint = new Vector2(48, -12);
            _events.Publish(new CheckpointReached(checkpoint));
            var hero = FallingHero(level);
            var respawned = new List<HeroRespawned>();
            _events.Subscribe<HeroRespawned>(respawned.Add);

            FallUntil(hero, () => respawned.Count > 0);

            Assert.Equal(2, hero.Lives);
            Assert.Equal(checkpoint, hero.Position);
            Assert.Equal(checkpoint, respawned[0].Position);
            Assert.False(hero.Velocity.Y > 0, "the fall speed is gone");
        }

        [Fact]
        public void FallingOut_WithoutACheckpoint_RespawnsAtTheLevelStart()
        {
            var level = CreateLevel();
            var hero = FallingHero(level);
            int respawns = 0;
            _events.Subscribe<HeroRespawned>(_ => respawns++);

            FallUntil(hero, () => respawns > 0);

            Assert.Equal(level.SpawnPoint, hero.Position);
            Assert.Equal(2, hero.Lives);
        }

        [Fact]
        public void FallingOut_PublishesHeroHurt_SoShakeSoundAndStatsSeeIt()
        {
            var level = CreateLevel();
            var hero = FallingHero(level);
            var hurt = new List<HeroHurt>();
            _events.Subscribe<HeroHurt>(hurt.Add);

            FallUntil(hero, () => hurt.Count > 0);

            Assert.Equal(2, hurt[0].LivesLeft);
        }

        [Fact]
        public void FallingOut_OnTheLastLife_IsDeath_NotARespawn()
        {
            var level = CreateLevel();
            var hero = FallingHero(level, new GameSettings { Hardcore = true });
            bool died = false;
            hero.Died += (_, _) => died = true;
            int respawns = 0;
            _events.Subscribe<HeroRespawned>(_ => respawns++);

            FallUntil(hero, () => died);

            Assert.Equal(0, hero.Lives);
            Assert.Equal(0, respawns);
        }

        [Fact]
        public void FallingOut_GivesAMomentOfSafety_ThenFallsAgainIfNothingCatchesTheHero()
        {
            var level = CreateLevel();
            var hero = FallingHero(level);
            int respawns = 0;
            _events.Subscribe<HeroRespawned>(_ => respawns++);

            FallUntil(hero, () => respawns == 2); // the empty level lets the hero fall twice

            Assert.Equal(1, hero.Lives);
        }
    }
}
