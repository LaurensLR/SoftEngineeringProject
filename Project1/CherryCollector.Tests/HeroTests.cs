using CherryCollector.Core;
using CherryCollector.Entities.Base;
using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class HeroTests
    {
        private readonly FakeInput _input = new FakeInput();

        private Hero Create(Vector2 heroPos, params IGameObject[] objects)
        {
            var level = TestWorld.EmptyLevel(objects);
            level.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 800));
            return TestWorld.CreateHero(_input, level, heroPos);
        }

        private static void Step(Hero hero, int frames = 1)
        {
            for (int i = 0; i < frames; i++) hero.Update(TestWorld.Frame());
        }

        [Fact]
        public void Reset_GivesFullLives()
        {
            var hero = Create(new Vector2(0, TestWorld.StandingY));

            Assert.Equal(3, hero.Lives);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void StompingEnemyFromAbove_KillsItWithoutLosingLife_AndBounces(bool snail)
        {
            Enemy enemy = snail
                ? new Snail(null, new Vector2(100, 184))
                : new Bat(null, new Vector2(100, 150));
            var hero = Create(new Vector2(98, 100), enemy);

            for (int i = 0; i < 120 && !enemy.IsDead; i++) Step(hero);

            Assert.True(enemy.IsDead);
            Assert.Equal(3, hero.Lives);
            Assert.True(hero.PhysicsManager.Velocity.Y < 0, "hero should bounce up after a stomp");
        }

        [Fact]
        public void TouchingSnailFromTheSide_CostsOneLife_AndKnocksHeroBack()
        {
            var snail = new Snail(null, new Vector2(100, 184));
            var hero = Create(new Vector2(60, TestWorld.StandingY), snail);
            Step(hero, 20); // settle on the floor
            _input.Set(1, false);

            for (int i = 0; i < 60 && hero.Lives == 3; i++) Step(hero);
            float xAtHit = hero.Position.X;
            Step(hero, 5); // input still pushes right, knockback must win

            Assert.Equal(2, hero.Lives);
            Assert.False(snail.IsDead);
            Assert.True(hero.Position.X < xAtHit, "hero should be pushed away (left) from the snail");
        }

        [Fact]
        public void TouchingSnailFromTheRightSide_KnocksHeroToTheRight()
        {
            var snail = new Snail(null, new Vector2(100, 184));
            var hero = Create(new Vector2(140, TestWorld.StandingY), snail);
            Step(hero, 20);
            _input.Set(-1, false);

            for (int i = 0; i < 60 && hero.Lives == 3; i++) Step(hero);
            float xAtHit = hero.Position.X;
            Step(hero, 5);

            Assert.Equal(2, hero.Lives);
            Assert.True(hero.Position.X > xAtHit, "hero should be pushed away (right) from the snail");
        }

        [Fact]
        public void Spike_HurtsHero()
        {
            var spike = new Spike(null, new Vector2(100, 187));
            var hero = Create(new Vector2(98, TestWorld.StandingY), spike);

            Step(hero);

            Assert.Equal(2, hero.Lives);
        }

        [Fact]
        public void HurtCooldown_PreventsDoubleDamage_ThenWearsOff()
        {
            // A long spike row: after the bounce the hero lands on spikes again within the cooldown
            var spikes = new List<IGameObject>();
            for (int x = 0; x < 400; x += 16) spikes.Add(new Spike(null, new Vector2(x, 187)));
            var hero = Create(new Vector2(200, TestWorld.StandingY), spikes.ToArray());

            Step(hero, 50); // 0.83 s: hurt at frame 1, landed on spikes again, still cooling down
            int livesDuringCooldown = hero.Lives;
            Step(hero, 15); // cooldown (1 s) is over, hero is still on spikes
            int livesAfterCooldown = hero.Lives;

            Assert.Equal(2, livesDuringCooldown);
            Assert.Equal(1, livesAfterCooldown);
        }

        [Fact]
        public void Reset_ForNextLevel_ClearsHurtCooldown()
        {
            var spike = new Spike(null, new Vector2(100, 187));
            var hero = Create(new Vector2(98, TestWorld.StandingY), spike);
            Step(hero); // hurt: 2 lives, cooldown running

            hero.Reset(new Vector2(98, TestWorld.StandingY)); // what PlayingState does on a new level
            Step(hero);

            Assert.Equal(2, hero.Lives); // full lives again, and the spike hurts right away
        }

        [Fact]
        public void LosingLastLife_RaisesDiedEvent()
        {
            var spike = new Spike(null, new Vector2(100, 187));
            var hero = Create(new Vector2(98, TestWorld.StandingY), spike);
            hero.MaxLives = 1;
            hero.Reset(new Vector2(98, TestWorld.StandingY));
            bool died = false;
            hero.Died += (_, _) => died = true;

            Step(hero);

            Assert.True(died);
            Assert.Equal(0, hero.Lives);
        }
    }
}
