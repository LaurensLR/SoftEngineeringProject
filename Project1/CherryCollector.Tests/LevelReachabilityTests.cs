using CherryCollector.Levels;

namespace CherryCollector.Tests
{
    public class LevelReachabilityTests
    {
        /// <summary>One test case per levelN.txt, so a new level file is checked with no code change.</summary>
        public static IEnumerable<object[]> RealLevels() =>
            Enumerable.Range(1, new FileLevelRepository().GetLevels().Count).Select(n => new object[] { n });

        [Theory]
        [MemberData(nameof(RealLevels))]
        public void RealLevel_EveryCherryAndTheDoor_CanBeReachedFromTheSpawn(int levelNumber)
        {
            var map = new FileLevelRepository().GetLevels()[levelNumber - 1];

            var report = LevelReachability.Analyze(map);

            Assert.True(report.CanBeFinished, $"level{levelNumber}.txt: {report}");
        }

        [Fact]
        public void Checker_AcceptsAPlatformFourTilesUp()
        {
            var report = LevelReachability.Analyze(new[]
            {
                "..........",
                "..........",
                "....C.....",
                "....###...",
                "..........",
                ".......D..",
                "P.........",
                "##########",
            });

            Assert.True(report.CanBeFinished, report.ToString());
        }

        [Fact]
        public void Checker_RejectsAPlatformFiveTilesUp()
        {
            var report = LevelReachability.Analyze(new[]
            {
                "..........",
                "....C.....",
                "....###...",
                "..........",
                "..........",
                ".......D..",
                "P.........",
                "##########",
            });

            Assert.False(report.CanBeFinished);
            Assert.Single(report.UnreachableCherries);
            Assert.True(report.DoorReachable);
        }

        [Fact]
        public void Checker_RejectsACherryBehindSpikes()
        {
            var report = LevelReachability.Analyze(new[]
            {
                "...^......",
                "...^......",
                "...^......",
                "...^...D..",
                "P..^.....C",
                "##########",
            });

            Assert.False(report.DoorReachable);
            Assert.Single(report.UnreachableCherries);
        }

        [Fact]
        public void Checker_RejectsACherryInAPitWithoutAWayOut()
        {
            var report = LevelReachability.Analyze(new[]
            {
                "................",
                "................",
                "................",
                "...........D....",
                "P...............",
                "#####...########",
                "....#...#.......",
                "....#...#.......",
                "....#...#.......",
                "....#.C.#.......",
                "....#####.......",
            });

            Assert.True(report.DoorReachable);
            Assert.Empty(report.UnreachableCherries);
            Assert.Single(report.DeadEndCherries);
        }
    }
}
