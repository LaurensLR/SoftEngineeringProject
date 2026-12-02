using CherryCollector.Core;
using CherryCollector.States.GameStates;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Tests
{
    public class TransitionStateTests
    {
        private class CountingState : IGameState
        {
            public int Updates { get; private set; }
            public void Update(IGameContext context, GameTime gameTime) => Updates++;
            public void Draw(IGameContext context, SpriteBatch spriteBatch) { }
        }

        private readonly FakeGameContext _context = new FakeGameContext();
        private readonly CountingState _from = new CountingState();
        private readonly CountingState _to = new CountingState();
        private IGameState _finished;

        private TransitionState Create(float duration = 0.3f) =>
            new TransitionState(_from, _to, duration, state => _finished = state);

        private void Run(TransitionState transition, int frames)
        {
            for (int i = 0; i < frames; i++) transition.Update(_context, TestWorld.Frame());
        }

        [Fact]
        public void Start_ShowsTheOldStateAtFullBrightness()
        {
            var transition = Create();

            Assert.Same(_from, transition.Current);
            Assert.Equal(0f, transition.Alpha);
            Assert.True(transition.IsFadingOut);
        }

        [Fact]
        public void FadeOut_FreezesTheOldState_AndGetsDarker()
        {
            var transition = Create();

            Run(transition, 5);

            Assert.Equal(0, _from.Updates);
            Assert.Equal(0, _to.Updates);
            Assert.True(transition.Alpha > 0.4f);
        }

        [Fact]
        public void Middle_IsBlack_AndSwitchesToTheNewState()
        {
            var transition = Create(0.3f);

            Run(transition, 10); // 0.1667 s, just past the half

            Assert.Same(_to, transition.Current);
            Assert.False(transition.IsFadingOut);
            Assert.True(transition.Alpha > 0.8f);
        }

        [Fact]
        public void FadeIn_UpdatesTheNewState_AndGetsBrighter()
        {
            var transition = Create(0.3f);
            Run(transition, 10);
            float atMiddle = transition.Alpha;

            Run(transition, 5);

            Assert.True(_to.Updates > 0);
            Assert.True(transition.Alpha < atMiddle);
            Assert.Null(_finished);
        }

        [Fact]
        public void WhenDone_HandsTheNewStateOver_OnceAndInAboutThreeTenthsOfASecond()
        {
            var transition = Create(0.3f);

            Run(transition, 17);
            Assert.Null(_finished);

            Run(transition, 3); // 20 frames = 0.333 s
            Assert.Same(_to, _finished);
        }

        [Fact]
        public void AZeroDuration_NeverDividesByZero()
        {
            var transition = Create(0f);

            Assert.Equal(0f, transition.Alpha);
            Run(transition, 1);
            Assert.Same(_to, _finished);
        }
    }
    public class ScreenFadeTests
    {
        [Fact]
        public void Update_ReportsTheBlackMiddleExactlyOnce()
        {
            var fade = new ScreenFade(0.3f);
            int middles = 0;

            for (int i = 0; i < 30; i++)
            {
                if (fade.Update(TestWorld.Dt)) middles++;
            }

            Assert.Equal(1, middles);
            Assert.True(fade.IsDone);
            Assert.Equal(0f, fade.Alpha);
        }

        [Fact]
        public void AZeroDuration_ReachesTheMiddleOnTheFirstUpdate_AndIsDone()
        {
            var fade = new ScreenFade(0f);

            Assert.True(fade.Update(TestWorld.Dt));
            Assert.True(fade.IsDone);
            Assert.Equal(0f, fade.Alpha);
        }
    }
}
