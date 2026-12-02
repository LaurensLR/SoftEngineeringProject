using CherryCollector.States.GameStates;
using Microsoft.Xna.Framework;
using System;

namespace CherryCollector.Systems.Capture
{
    /// <summary>
    ///   CaptureScripts CLASS - THE AVAILABLE DEMOS
    ///   PURPOSE:
    ///   Creates a CaptureScript by name. "tour" visits every screen of the game:
    ///   menu, level 1 (intro + run), pause, level 2, level 3, game over and win.
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY METHOD] Create(name) hides how a script is built.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [O] Adding a demo means adding one case and one method.
    ///   [S] Only knows WHAT to show; CaptureDirector knows HOW to run and save it.
    ///   The scripts switch states directly through Game1; the states themselves
    ///   know nothing about capture mode.
    /// </summary>
    public static class CaptureScripts
    {
        public static CaptureScript Create(string name)
        {
            return name switch
            {
                "tour" => Tour(),
                _ => throw new ArgumentException($"Unknown capture script '{name}'. Available: tour"),
            };
        }

        private static CaptureScript Tour()
        {
            var script = new CaptureScript("tour") { EndFrame = 330 };

            // Hero runs right all the time and jumps in bursts (jump held = higher jump)
            script.Input
                .At(16, 1)
                .At(30, 1, true).At(64, 1)
                .At(95, 1, true).At(125, 1)
                .At(160, 1, true).At(190, 1)
                .At(230, 1, true).At(260, 1);

            return script
                .Shot(3, "menu")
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
                .Do(232, JumpIntoWideLevel)
                .Shot(300, "level3_scrolled")
                .Do(310, game => game.ChangeState(new GameOverState(game.Font)))
                .Shot(314, "gameover")
                .Do(320, game => game.ChangeState(new WinState(game.Font)))
                .Shot(324, "win");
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

        // Level 3 is 90 columns wide. The scripted hero cannot walk across it in time, so it is
        // placed halfway; the camera then scrolls (smoothly) from the start of the level to it.
        private static void JumpIntoWideLevel(Game1 game)
        {
            game.Hero.Respawn(new Vector2(900, 380));
        }
    }
}
