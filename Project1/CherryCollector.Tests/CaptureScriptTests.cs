using CherryCollector.Systems.Capture;

namespace CherryCollector.Tests
{
    /// <summary>The script registry and the capture command line.</summary>
    public class CaptureScriptTests
    {
        [Fact]
        public void Names_ListsTourFirst_ThenOneScriptPerLevel_ThenTheFeatureScripts()
        {
            var names = CaptureScripts.Names(3);

            Assert.Equal(new[] { "tour", "level1", "level2", "level3", "stomp", "pause", "menus" }, names);
        }

        [Fact]
        public void Names_FollowTheLevelCount()
        {
            Assert.Equal(8, CaptureScripts.Names(8).Count(n => n.StartsWith("level")));
        }

        [Fact]
        public void CountLevels_MatchesTheLevelFilesNextToTheTests()
        {
            Assert.True(CaptureScripts.CountLevels() >= 8);
        }

        [Fact]
        public void Create_BuildsEveryListedScript_WithShotsInsideItsLength()
        {
            foreach (string name in CaptureScripts.Names(8))
            {
                var script = CaptureScripts.Create(name, 8);

                Assert.Equal(name, script.Name);
                Assert.NotEmpty(script.Shots);
                Assert.All(script.Shots, shot => Assert.InRange(shot.Frame, 0, script.EndFrame));
            }
        }

        [Fact]
        public void Create_Tour_StillHasTheNineteenPictures()
        {
            Assert.Equal(19, CaptureScripts.Create("tour", 8).Shots.Count);
        }

        [Fact]
        public void Create_UnknownName_ListsTheAvailableOnes()
        {
            var error = Assert.Throws<ArgumentException>(() => CaptureScripts.Create("nope", 2));

            Assert.Contains("nope", error.Message);
            Assert.Contains("level2", error.Message);
        }

        [Fact]
        public void Create_LevelBeyondTheCount_IsUnknown()
        {
            Assert.Throws<ArgumentException>(() => CaptureScripts.Create("level3", 2));
        }

        [Fact]
        public void TryParse_WithoutCaptureOrList_ReturnsNull()
        {
            Assert.Null(CaptureOptions.TryParse(Array.Empty<string>()));
            Assert.Null(CaptureOptions.TryParse(new[] { "--script", "stomp" }));
        }

        [Fact]
        public void TryParse_CaptureOnly_UsesTheTour()
        {
            var options = CaptureOptions.TryParse(new[] { "--capture", "out" });

            Assert.Equal("out", options.OutputDirectory);
            Assert.Equal("tour", options.ScriptName);
            Assert.False(options.ListScripts);
        }

        [Fact]
        public void TryParse_ScriptName_IsKept()
        {
            var options = CaptureOptions.TryParse(new[] { "--capture", "out", "--script", "level4" });

            Assert.Equal("level4", options.ScriptName);
            Assert.False(options.ListScripts);
        }

        [Fact]
        public void TryParse_CaptureWithoutAFolder_UsesTheDefault_AndKeepsTheScript()
        {
            var alone = CaptureOptions.TryParse(new[] { "--capture" });
            var withScript = CaptureOptions.TryParse(new[] { "--capture", "--script", "stomp" });

            Assert.Equal("captures", alone.OutputDirectory);
            Assert.Equal("captures", withScript.OutputDirectory);
            Assert.Equal("stomp", withScript.ScriptName);
        }

        [Theory]
        [InlineData("--script", "list")]
        [InlineData("--script")]
        [InlineData("--list-scripts")]
        public void TryParse_ListRequest_NeedsNoOutputDirectory(params string[] args)
        {
            var options = CaptureOptions.TryParse(args);

            Assert.NotNull(options);
            Assert.True(options.ListScripts);
        }

        [Fact]
        public void TryParse_ListRequestAfterCapture_StillLists()
        {
            var options = CaptureOptions.TryParse(new[] { "--capture", "out", "--script", "list" });

            Assert.True(options.ListScripts);
        }
    }
}
