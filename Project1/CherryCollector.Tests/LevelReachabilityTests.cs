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
            Assert.True(report.GoldenCherriesCollectable, $"level{levelNumber}.txt, golden cherries: {report}");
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

        // ===== Sprint 4 mechanics =====

        // A pocket closed by walls on both sides. The only way in is up through the plank from
        // below, and the only way out is dropping through it again.
        private static string[] PocketWith(string plank) => new[]
        {
            "..#...#...",
            "..#...#...",
            "..#...#...",
            "..#.C.#...",
            "..#" + plank + "#...",
            "..........",
            "P.......D.",
            "##########",
        };

        [Fact]
        public void Checker_OneWayPlatform_CanBeJumpedUpThroughAndDroppedDownThrough()
        {
            var report = LevelReachability.Analyze(PocketWith("---"));

            Assert.True(report.CanBeFinished, report.ToString());
        }

        [Fact]
        public void Checker_TheSamePocketWithASolidFloor_CannotBeEntered()
        {
            var report = LevelReachability.Analyze(PocketWith("###"));

            Assert.Single(report.UnreachableCherries);
        }

        [Fact]
        public void Checker_ASpringReachesAPlatformTooHighForAJump()
        {
            string[] Map(char pad) => new[]
            {
                "..........",
                "..........",
                "....C.....",
                "....###...",
                "..........",
                "..........",
                "..........",
                "..........",
                "..........",
                "..........",
                "P.@.....D.".Replace('@', pad),
                "##########",
            };

            Assert.True(LevelReachability.Analyze(Map('J')).CanBeFinished);
            Assert.Single(LevelReachability.Analyze(Map('.')).UnreachableCherries);
        }

        [Fact]
        public void Checker_CrumblingBlocksCountAsSolid()
        {
            var report = LevelReachability.Analyze(new[]
            {
                "..........",
                "..........",
                "....C.....",
                "....%%%...",
                "..........",
                ".......D..",
                "P.........",
                "##########",
            });

            Assert.True(report.CanBeFinished, report.ToString());
        }

        [Fact]
        public void Checker_AVerticalMovingPlatform_IsALiftToALedgeTooHighToJumpTo()
        {
            string[] Map(char lift) => new[]
            {
                "............",
                "............",
                ".......C..D.",
                ".....#######",
                "............",
                "............",
                "............",
                "............",
                "P...........",
                "####@#######".Replace('@', lift),
            };

            Assert.True(LevelReachability.Analyze(Map('|')).CanBeFinished);
            Assert.Single(LevelReachability.Analyze(Map('#')).UnreachableCherries);
        }

        [Fact]
        public void Checker_GoldenCherry_IsCheckedButTheDoorDoesNotNeedIt()
        {
            // Four tiles up: reachable
            var reachable = LevelReachability.Analyze(new[]
            {
                "..........",
                "..........",
                "....*.....",
                "....###...",
                "..........",
                ".......D..",
                "P.........",
                "##########",
            });
            Assert.True(reachable.CanBeFinished);
            Assert.True(reachable.GoldenCherriesCollectable, reachable.ToString());

            // Five tiles up: out of reach, but the door never needed it
            var tooHigh = LevelReachability.Analyze(new[]
            {
                "..........",
                "....*.....",
                "....###...",
                "..........",
                "..........",
                ".......D..",
                "P.........",
                "##########",
            });
            Assert.True(tooHigh.CanBeFinished, "the door does not need the golden cherry");
            Assert.False(tooHigh.GoldenCherriesCollectable);
            Assert.Single(tooHigh.UnreachableGoldenCherries);
        }

        [Fact]
        public void Checker_FlagsAndHearts_AreNotObstacles()
        {
            var report = LevelReachability.Analyze(new[]
            {
                "..........",
                "..C.......",
                "P.F.H...D.",
                "##########",
            });

            Assert.True(report.CanBeFinished, report.ToString());
        }
    }
}
