using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class EventTests
    {
        private readonly GameEvents _events = new GameEvents();

        [Fact]
        public void Publish_ReachesEverySubscriberOfThatType()
        {
            var first = new List<ButtonClicked>();
            var second = new List<ButtonClicked>();
            var other = new List<GameStarted>();
            _events.Subscribe<ButtonClicked>(first.Add);
            _events.Subscribe<ButtonClicked>(second.Add);
            _events.Subscribe<GameStarted>(other.Add);

            _events.Publish(new ButtonClicked("START"));

            Assert.Equal("START", Assert.Single(first).Text);
            Assert.Single(second);
            Assert.Empty(other);
        }

        [Fact]
        public void Publish_WithoutSubscribers_DoesNothing()
        {
            _events.Publish(new HeroDied());
        }

        [Fact]
        public void Unsubscribe_StopsDelivery()
        {
            int count = 0;
            Action<HeroDied> handler = _ => count++;
            _events.Subscribe(handler);
            _events.Publish(new HeroDied());

            _events.Unsubscribe(handler);
            _events.Publish(new HeroDied());

            Assert.Equal(1, count);
        }

        [Fact]
        public void HandlerMayUnsubscribeWhilePublishing()
        {
            int count = 0;
            Action<HeroDied> handler = null;
            handler = _ => { count++; _events.Unsubscribe(handler); };
            _events.Subscribe(handler);

            _events.Publish(new HeroDied());
            _events.Publish(new HeroDied());

            Assert.Equal(1, count);
        }

        [Fact]
        public void StompingAnEnemy_PublishesEnemyStomped()
        {
            var level = TestWorld.EmptyLevel();
            var snail = new Snail(null, new Vector2(100, 184), level);
            level.CurrentLevelObjects.Add(snail);
            level.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 800));
            var stomps = new List<EnemyStomped>();
            _events.Subscribe<EnemyStomped>(stomps.Add);
            var hero = TestWorld.CreateHero(new FakeInput(), level, new Vector2(98, 100), events: _events);

            for (int i = 0; i < 120 && !snail.IsDead; i++) hero.Update(TestWorld.Frame());

            Assert.True(snail.IsDead);
            Assert.Single(stomps);
        }

        [Fact]
        public void TouchingASpike_PublishesHeroHurt()
        {
            var level = TestWorld.EmptyLevel(new Spike(null, new Vector2(100, 190)));
            level.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 800));
            var hurts = new List<HeroHurt>();
            _events.Subscribe<HeroHurt>(hurts.Add);
            var hero = TestWorld.CreateHero(new FakeInput(), level, new Vector2(100, TestWorld.StandingY), events: _events);

            for (int i = 0; i < 10 && hurts.Count == 0; i++) hero.Update(TestWorld.Frame());

            Assert.Equal(2, Assert.Single(hurts).LivesLeft);
        }

        [Fact]
        public void Jumping_PublishesHeroJumped_AndLandingPublishesHeroLanded()
        {
            var level = TestWorld.EmptyLevel();
            level.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 800));
            var input = new FakeInput();
            int jumps = 0, landings = 0;
            _events.Subscribe<HeroJumped>(_ => jumps++);
            _events.Subscribe<HeroLanded>(_ => landings++);
            var hero = TestWorld.CreateHero(input, level, new Vector2(100, TestWorld.StandingY), events: _events);
            for (int i = 0; i < 20; i++) hero.Update(TestWorld.Frame());
            int landingsBefore = landings;

            input.Set(0, true);
            hero.Update(TestWorld.Frame());
            input.Set(0, false);
            for (int i = 0; i < 90; i++) hero.Update(TestWorld.Frame());

            Assert.Equal(1, jumps);
            Assert.Equal(landingsBefore + 1, landings);
        }

        [Fact]
        public void CollectingACherry_PublishesCherryCollected_OnlyOnce()
        {
            var collected = new List<CherryCollected>();
            _events.Subscribe<CherryCollected>(collected.Add);
            var cherry = new Cherry(null, new Vector2(40, 60), _events);

            cherry.OnCollision(new StubHero());
            cherry.OnCollision(new StubHero());

            Assert.Equal(new Vector2(40, 60), Assert.Single(collected).Position);
        }

        [Fact]
        public void FactoryCherries_PublishOnTheBusOfTheFactory()
        {
            var factory = DefaultObjects.CreateFactory(new LevelTextures(null, null, null, null, null, null), _events);
            int count = 0;
            _events.Subscribe<CherryCollected>(_ => count++);

            factory.CreateObject('C', Vector2.Zero, null).OnCollision(new StubHero());

            Assert.Equal(1, count);
        }

        [Fact]
        public void TakingTheLastCherry_PublishesDoorOpened_Once()
        {
            var level = new LevelManager(DefaultObjects.CreateFactory(new LevelTextures(null, null, null, null, null, null), _events),
                TestLevels.Repository(), _events);
            var opened = new List<DoorOpened>();
            _events.Subscribe<DoorOpened>(opened.Add);
            var cherries = level.CurrentLevelObjects.OfType<Cherry>().ToList();

            foreach (var cherry in cherries.Take(cherries.Count - 1)) cherry.OnCollision(new StubHero());
            level.Update(TestWorld.Frame());
            Assert.Empty(opened);

            cherries.Last().OnCollision(new StubHero());
            level.Update(TestWorld.Frame());
            level.Update(TestWorld.Frame());

            Assert.Equal(1, Assert.Single(opened).LevelNumber);
        }

        [Fact]
        public void LoadingALevel_PublishesLevelStarted()
        {
            var level = new LevelManager(TestWorld.Factory(), TestLevels.Repository(), _events);
            var started = new List<LevelStarted>();
            _events.Subscribe<LevelStarted>(started.Add);

            level.NextLevel();

            Assert.Equal(2, Assert.Single(started).LevelNumber);
        }

        [Fact]
        public void GameStats_CountsPerLevel_AndClearsOnNewGame()
        {
            var stats = new GameStats(_events);
            _events.Publish(new GameStarted());
            _events.Publish(new LevelStarted(1));
            _events.Publish(new CherryCollected(Vector2.Zero));
            _events.Publish(new CherryCollected(Vector2.Zero));
            _events.Publish(new HeroHurt(2));
            stats.Tick(1.5f);
            _events.Publish(new LevelStarted(2));
            _events.Publish(new CherryCollected(Vector2.Zero));
            _events.Publish(new HeroHurt(1));
            _events.Publish(new HeroDied());
            stats.Tick(0.5f);

            Assert.Equal(2, stats.Levels[1].Cherries);
            Assert.Equal(1.5f, stats.Levels[1].Seconds);
            Assert.Equal(1, stats.Levels[2].Cherries);
            Assert.Equal(1, stats.Levels[2].Deaths);
            Assert.Equal(2, stats.TotalHits);
            Assert.Equal(3, stats.TotalCherries);
            Assert.Equal(1, stats.TotalDeaths);
            Assert.Equal(2f, stats.TotalSeconds);

            _events.Publish(new GameStarted());

            Assert.Empty(stats.Levels);
            Assert.Equal(0, stats.TotalCherries);
        }

        [Fact]
        public void GameStats_RetryKeepsDeathsAndTime_ButClearsCherries()
        {
            var stats = new GameStats(_events);
            _events.Publish(new LevelStarted(1));
            _events.Publish(new CherryCollected(Vector2.Zero));
            _events.Publish(new HeroDied());
            stats.Tick(2f);

            _events.Publish(new LevelStarted(1)); // retry

            Assert.Equal(0, stats.Levels[1].Cherries);
            Assert.Equal(1, stats.Levels[1].Deaths);
            Assert.Equal(2f, stats.Levels[1].Seconds);
        }
    }
}
