using CherryCollector.Systems.Input;

namespace CherryCollector.Tests
{
    public class InputTests
    {
        private class StubReader : IInputReader
        {
            public InputState Value { get; set; }
            public int Reads { get; private set; }

            public InputState ReadInput()
            {
                Reads++;
                return Value;
            }
        }

        [Fact]
        public void PressDetector_FiresOnlyOnTheFrameTheButtonGoesDown()
        {
            var detector = new PressDetector();

            Assert.False(detector.Update(false));
            Assert.True(detector.Update(true));
            Assert.False(detector.Update(true));
            Assert.False(detector.Update(false));
            Assert.True(detector.Update(true));
        }

        [Fact]
        public void PressDetector_IgnoresAButtonAlreadyHeldAtTheFirstCall()
        {
            var detector = new PressDetector();

            Assert.False(detector.Update(true));
            Assert.False(detector.Update(true));
        }

        [Fact]
        public void CombineWith_AddsMovementAndOrsButtons()
        {
            var keyboard = new InputState(MoveX: 1, JumpHeld: true);
            var pad = new InputState(MoveX: 1, Back: true);

            var merged = keyboard.CombineWith(pad);

            Assert.Equal(1f, merged.MoveX); // clamped
            Assert.True(merged.JumpHeld);
            Assert.True(merged.Back);
            Assert.False(merged.PausePressed);
        }

        [Fact]
        public void CombineWith_OppositeMovementCancelsOut()
        {
            var merged = new InputState(MoveX: -1).CombineWith(new InputState(MoveX: 1));

            Assert.Equal(0f, merged.MoveX);
        }

        [Fact]
        public void CompositeInputReader_MergesKeyboardAndPadAtTheSameTime()
        {
            var keyboard = new StubReader { Value = new InputState(MoveX: -1) };
            var pad = new StubReader { Value = new InputState(JumpHeld: true, JumpPressed: true) };
            var composite = new CompositeInputReader(keyboard, pad);

            var state = composite.ReadInput();

            Assert.Equal(-1f, state.MoveX);
            Assert.True(state.JumpHeld);
            Assert.True(state.JumpPressed);
        }

        [Fact]
        public void PolledInput_ReadsTheSourceOncePerPoll_AndSharesTheResult()
        {
            var source = new StubReader { Value = new InputState(PausePressed: true) };
            var polled = new PolledInput(source);

            Assert.False(polled.Current.PausePressed); // before the first poll
            polled.Poll();
            var a = polled.ReadInput();
            var b = polled.ReadInput();

            Assert.Equal(1, source.Reads);
            Assert.True(a.PausePressed);
            Assert.Equal(a, b);
        }

        [Fact]
        public void ScriptedInputReader_PlaysTheTimeline_WithAJumpEdge()
        {
            var script = new ScriptedInputReader().At(2, 1).At(4, 1, true).At(7, 0);

            var seen = new List<InputState>();
            for (int frame = 0; frame < 9; frame++)
            {
                script.Frame = frame;
                seen.Add(script.ReadInput());
            }

            Assert.Equal(0f, seen[1].MoveX);
            Assert.Equal(1f, seen[2].MoveX);
            Assert.False(seen[3].JumpHeld);
            Assert.True(seen[4].JumpHeld);
            Assert.True(seen[4].JumpPressed);
            Assert.True(seen[5].JumpHeld);
            Assert.False(seen[5].JumpPressed);
            Assert.False(seen[7].JumpHeld);
            Assert.Equal(0f, seen[8].MoveX);
        }
    }
}
