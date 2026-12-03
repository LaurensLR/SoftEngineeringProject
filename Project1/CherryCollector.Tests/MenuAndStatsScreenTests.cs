using CherryCollector.States.GameStates;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Input;
using CherryCollector.UI;

namespace CherryCollector.Tests
{
    public class MenuNavigatorTests
    {
        private static readonly InputState Up = new InputState(MenuUp: true);
        private static readonly InputState Down = new InputState(MenuDown: true);

        [Fact]
        public void Update_MovesAndWrapsAround()
        {
            var nav = new MenuNavigator(3);

            nav.Update(Down);
            Assert.Equal(1, nav.Selected);
            nav.Update(Down);
            nav.Update(Down);
            Assert.Equal(0, nav.Selected); // wrapped at the bottom
            nav.Update(Up);
            Assert.Equal(2, nav.Selected); // wrapped at the top
        }

        [Fact]
        public void Update_SkipsItemsThatAreNotEnabled()
        {
            var nav = new MenuNavigator(4, i => i != 1 && i != 2);

            nav.Update(Down);
            Assert.Equal(3, nav.Selected);
            nav.Update(Up);
            Assert.Equal(0, nav.Selected);
        }

        [Fact]
        public void Update_WithNothingElseEnabled_StaysPut()
        {
            var nav = new MenuNavigator(3, i => i == 0);

            nav.Update(Down);

            Assert.Equal(0, nav.Selected);
        }

        [Fact]
        public void Select_IgnoresDisabledAndOutOfRangeItems()
        {
            var nav = new MenuNavigator(3, i => i != 1);

            nav.Select(1);
            Assert.Equal(0, nav.Selected);
            nav.Select(9);
            Assert.Equal(0, nav.Selected);
            nav.Select(2);
            Assert.Equal(2, nav.Selected);
        }
    }

    public class TimeFormatTests
    {
        [Theory]
        [InlineData(0f, "0:00.0")]
        [InlineData(5.99f, "0:05.9")] // cut off, not rounded
        [InlineData(75.34f, "1:15.3")]
        [InlineData(600f, "10:00.0")]
        [InlineData(-2f, "0:00.0")]
        public void Format_GivesMinutesSecondsAndATenth(float seconds, string expected)
        {
            Assert.Equal(expected, TimeFormat.Format(seconds));
        }

        [Fact]
        public void FormatOrNone_ShowsADashWithoutATime()
        {
            Assert.Equal("--", TimeFormat.FormatOrNone(null));
            Assert.Equal("0:12.0", TimeFormat.FormatOrNone(12f));
        }
    }

    public class WinSummaryTests
    {
        [Fact]
        public void Build_GivesOneRowPerLevelPlusATotal_WithNewBestTags()
        {
            var context = new FakeGameContext();
            context.Progress.Data.BestTimes[1] = 100f; // level 1 will be beaten, level 2 not
            context.Progress.Data.BestTimes[2] = 1f;

            context.Events.Publish(new GameStarted());
            context.Events.Publish(new LevelStarted(1, 1));
            context.Stats.Tick(10f);
            context.Events.Publish(new CherryCollected(default));
            context.Events.Publish(new GoldenCherryCollected(default));
            context.Events.Publish(new HeroDied());
            context.Events.Publish(new LevelCompleted(1));
            context.Events.Publish(new LevelStarted(2));
            context.Stats.Tick(5f);
            context.Events.Publish(new LevelCompleted(2));

            var rows = WinSummary.Build(context.Stats, context.Progress);

            Assert.Equal(3, rows.Count);
            Assert.Equal(new WinRow("LEVEL 1", "0:10.0", "1", "1", "1/1", true), rows[0]);
            Assert.Equal(new WinRow("LEVEL 2", "0:05.0", "0", "0", "-", false), rows[1]);
            Assert.Equal(new WinRow("TOTAL", "0:15.0", "1", "1", "1/1", false), rows[2]);
        }
    }

    public class LevelSelectStateTests
    {
        private static LevelSelectState State() => new LevelSelectState(null, 3);

        [Fact]
        public void Confirm_StartsTheSelectedLevel()
        {
            var context = new FakeGameContext();
            context.Events.Publish(new LevelCompleted(1)); // level 2 unlocked
            var state = State();

            context.Input = new InputState(MenuDown: true);
            state.Update(context, TestWorld.Frame());
            context.Input = new InputState(Confirm: true);
            state.Update(context, TestWorld.Frame());

            Assert.Equal(2, context.StartedAtLevel);
        }

        [Fact]
        public void Down_SkipsLockedLevels_AndConfirmOnBackLeavesTheScreen()
        {
            var context = new FakeGameContext(); // only level 1 unlocked
            var state = State();

            context.Input = new InputState(MenuDown: true);
            state.Update(context, TestWorld.Frame()); // 1 -> BACK, levels 2 and 3 are locked
            context.Input = new InputState(Confirm: true);
            state.Update(context, TestWorld.Frame());

            Assert.Equal(0, context.StartedAtLevel);
            Assert.IsType<StartState>(context.ChangedTo);
        }

        [Fact]
        public void Back_ReturnsToTheStartMenu()
        {
            var context = new FakeGameContext();
            context.Input = new InputState(Back: true);

            State().Update(context, TestWorld.Frame());

            Assert.IsType<StartState>(context.ChangedTo);
        }
    }

    public class StartAtLevelTests
    {
        [Fact]
        public void StartAtLevel_LoadsThatLevel_AndClampsTheNumber()
        {
            var level = TestWorld.CreateLevelManager();

            level.StartAtLevel(2);
            Assert.Equal(2, level.CurrentLevelNumber);

            level.StartAtLevel(99);
            Assert.Equal(level.LevelCount, level.CurrentLevelNumber);

            level.StartAtLevel(0);
            Assert.Equal(1, level.CurrentLevelNumber);
        }
    }
}
