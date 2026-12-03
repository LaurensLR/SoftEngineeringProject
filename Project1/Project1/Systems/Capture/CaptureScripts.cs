using CherryCollector.Entities.Base;
using CherryCollector.Levels;
using CherryCollector.States.GameStates;
using CherryCollector.Systems.Save;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CherryCollector.Systems.Capture
{
    /// <summary>
    ///   CaptureScripts CLASS - THE AVAILABLE DEMOS
    ///   PURPOSE:
    ///   Creates a CaptureScript by name (<c>--script &lt;name&gt;</c>). The names are "tour" (the
    ///   default), "level1" to "levelN" (one per level, N from the level count), "stomp", "pause"
    ///   and "menus". "tour" visits every screen of the game:
    ///   menu, level select (with fake saved best times), level 1 (intro + run), pause, levels 2 and 3, one picture of each new
    ///   level 4 to 8 (the hero is placed at a spot that shows its mechanic), game over and the
    ///   win screen with its table (the script completes every level, so the fake bests give NEW BEST tags),
    ///   and the settings and controls screens.
    ///   The tour runs on an in-memory save, never the real save file.
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY METHOD] Create(name) hides how a script is built.
    ///   [REGISTRY] Names and builders sit in one table, so the list of names can never differ
    ///   from what Create accepts.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [O] Adding a demo means adding one table entry and one method.
    ///   [S] Only knows WHAT to show; CaptureDirector knows HOW to run and save it.
    ///   The scripts switch states directly through Game1; the states themselves
    ///   know nothing about capture mode.
    /// </summary>
    public static class CaptureScripts
    {
        /// <summary>How many levels the game has (counted from the level files), for the per-level scripts.</summary>
        public static int CountLevels() => new FileLevelRepository().GetLevels().Count;

        /// <summary>The script names in listing order: tour, level1..levelN, stomp, pause, menus.</summary>
        public static IReadOnlyList<string> Names(int levelCount) => Registry(levelCount).Select(entry => entry.Name).ToList();

        /// <exception cref="ArgumentException">The name is not in <see cref="Names"/>.</exception>
        public static CaptureScript Create(string name, int levelCount)
        {
            foreach (var (scriptName, build) in Registry(levelCount))
                if (scriptName == name) return build();

            throw new ArgumentException(
                $"Unknown capture script '{name}'. Available: {string.Join(", ", Names(levelCount))}");
        }

        private static IEnumerable<(string Name, Func<CaptureScript> Build)> Registry(int levelCount)
        {
            yield return ("tour", Tour);
            for (int level = 1; level <= levelCount; level++)
            {
                int number = level; // own copy for the closure
                yield return ($"level{number}", () => LevelRun(number));
            }
            yield return ("stomp", Stomp);
            yield return ("pause", PauseResume);
            yield return ("menus", Menus);
        }

        // Start one level and run right with jumps for a few seconds (the hero may well die in a hard level;
        // the pictures then show where the straight run ends)
        private static CaptureScript LevelRun(int level)
        {
            var script = new CaptureScript($"level{level}") { EndFrame = 282 };
            script.Input
                .At(10, 1)
                .At(30, 1, true).At(64, 1)
                .At(95, 1, true).At(125, 1)
                .At(160, 1, true).At(190, 1)
                .At(230, 1, true).At(260, 1);

            return script
                .Do(2, game => game.StartGameAt(level))
                .Shot(6, "start")
                .Shot(100, "run_1s")
                .Shot(190, "run_3s")
                .Shot(280, "run_5s");
        }

        // Level 2 has snails: the hero is dropped on the first enemy and bounces off it
        private static CaptureScript Stomp()
        {
            var script = new CaptureScript("stomp") { EndFrame = 70 };
            return script
                .Do(2, game => game.StartGameAt(2))
                .Do(10, PlaceHeroAboveFirstEnemy)
                .Shot(12, "above_enemy")
                .Shot(26, "stomp")
                .Shot(34, "bounce")
                .Shot(68, "after");
        }

        // Pause freezes the running game and resume goes back to the same PlayingState
        private static CaptureScript PauseResume()
        {
            PlayingState playing = null;
            var script = new CaptureScript("pause") { EndFrame = 130 };
            script.Input.At(10, 1).At(40, 1, true).At(70, 1);

            return script
                .Do(2, game =>
                {
                    game.ResetGame();
                    playing = new PlayingState();
                    game.ChangeState(playing);
                })
                .Shot(30, "before_pause")
                .Do(50, game => game.ChangeState(new PauseState(game.Font, playing)))
                .Shot(56, "paused")
                .Shot(80, "still_paused")
                .Do(84, game => game.ChangeState(playing))
                .Shot(90, "resumed")
                .Shot(128, "running_again");
        }

        // The screens before a game: start menu, level select, settings and the key bindings
        private static CaptureScript Menus()
        {
            return new CaptureScript("menus") { EndFrame = 34, SaveStore = new InMemorySaveStore(FakeProgress()) }
                .Shot(3, "start")
                .Do(6, game => game.ChangeState(new LevelSelectState(game.Font, game.Levels.LevelCount)))
                .Shot(10, "level_select")
                .Do(13, game => game.ChangeState(new SettingsState(game.Font, new StartState(game.Font))))
                .Shot(18, "settings")
                .Do(21, game => game.ChangeState(new ControlsState(game.Font, new StartState(game.Font))))
                .Shot(26, "controls");
        }

        private static CaptureScript Tour()
        {
            var script = new CaptureScript("tour") { EndFrame = 778, SaveStore = new InMemorySaveStore(FakeProgress()) };

            // Hero runs right all the time and jumps in bursts (jump held = higher jump)
            script.Input
                .At(16, 1)
                .At(30, 1, true).At(64, 1)
                .At(95, 1, true).At(125, 1)
                .At(160, 1, true).At(190, 1)
                .At(230, 1, true).At(240, 0); // then it stands still; the later pictures place it by hand

            return script
                .Shot(3, "menu")
                .Do(5, game => game.ChangeState(new LevelSelectState(game.Font, game.Levels.LevelCount)))
                .Shot(8, "level_select")
                .Do(10, game => game.ResetGame())
                .Shot(16, "level1_start")
                .Shot(68, "level1_landing")
                .Shot(135, "level1_run")
                .Do(140, game => game.ChangeState(new PauseState(game.Font, new PlayingState())))
                .Shot(146, "pause")
                .Do(150, AdvanceLevel)
                .Shot(215, "level2")
                .Do(220, AdvanceLevel)
                .Shot(228, "level3_start")
                .Do(232, game => Teleport(game, 56, 24))
                .Shot(254, "level3_scrolled")
                // Sprint 4 levels: start the level, then place the hero where its mechanic is
                .Do(256, AdvanceLevel)
                .Shot(278, "level4_start")
                .Do(280, game => Teleport(game, 66, 22))
                .Shot(352, "level4_planks_and_flag") // the level banner is gone after 1.5 s
                .Do(354, AdvanceLevel)
                .Do(358, game => Teleport(game, 59, 19))
                .Shot(450, "level5_moving_platform")
                .Do(452, AdvanceLevel)
                .Do(456, game => Teleport(game, 40, 21))
                .Shot(548, "level6_crumbling_and_frog")
                .Do(550, AdvanceLevel)
                .Do(554, game => Teleport(game, 80, 20))
                .Shot(646, "level7_turret_shot")
                .Do(648, game => game.Events.Publish(new GoldenCherryCollected(Vector2.Zero)))
                .Do(650, AdvanceLevel)
                .Do(654, game => Teleport(game, 100, 26))
                .Shot(746, "level8_mixed")
                .Do(750, game => game.ChangeState(new GameOverState(game.Font)))
                .Shot(754, "gameover")
                .Do(757, CompleteAllLevels)
                .Do(758, game => game.ChangeState(new WinState(game.Font)))
                .Shot(762, "win")
                // Sprint 5 screens: settings and the key bindings (opened from the start menu, which they return to)
                .Do(764, game => game.ChangeState(new SettingsState(game.Font, new StartState(game.Font))))
                .Shot(768, "settings")
                .Do(770, game => game.ChangeState(new ControlsState(game.Font, new StartState(game.Font))))
                .Shot(774, "controls");
        }

        // A save with five levels unlocked and some bests: level 1 and 4 will be beaten by the tour, level 2 not
        private static SaveData FakeProgress()
        {
            var save = new SaveData { UnlockedLevels = 5 };
            save.BestTimes[1] = 60f;
            save.BestTimes[2] = 0.4f;
            save.BestTimes[4] = 9.5f;
            save.HardcoreBestTimes[1] = 83.4f;
            save.HardcoreBestTimes[2] = 45.2f;
            save.GoldenCherries[4] = 1;
            return save;
        }

        // What PlayingState publishes at every door, so the progress tracker records the tour's times
        private static void CompleteAllLevels(Game1 game)
        {
            for (int level = 1; level <= game.Levels.LevelCount; level++)
                game.Events.Publish(new LevelCompleted(level));
        }

        // Puts the hero 40 px above the first enemy of the level; it falls onto it and stomps it
        private static void PlaceHeroAboveFirstEnemy(Game1 game)
        {
            var enemy = game.Levels.CurrentLevelObjects.OfType<Enemy>().FirstOrDefault();
            if (enemy == null) return;
            Rectangle bounds = enemy.Bounds;
            game.Hero.Respawn(new Vector2(bounds.Center.X - 8, bounds.Top - 70));
            game.FocusCameraOnHero();
        }

        // Same steps PlayingState takes when a door is entered
        private static void AdvanceLevel(Game1 game)
        {
            game.Levels.NextLevel();
            game.Hero.Respawn(game.Levels.SpawnPoint);
            game.FocusCameraOnHero();
            game.UI.ShowLevelIntro();
            game.ChangeState(new PlayingState());
        }

        // The scripted hero cannot walk across a wide level in time, so it is placed at a tile
        // (column, row) and the camera jumps to it. It falls onto whatever is below.
        private static void Teleport(Game1 game, int column, int row)
        {
            game.Hero.Respawn(new Vector2(column * 16, row * 16));
            game.FocusCameraOnHero();
        }
    }
}
