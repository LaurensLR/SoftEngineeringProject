using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using System.Linq;
using CherryCollector.Systems.Input;
using CherryCollector.Systems.Save;

namespace CherryCollector.Systems.Capture
{
    /// <summary>
    ///   CaptureDirector CLASS - RUNS A DEMO AND SAVES SCREENSHOTS
    ///   PURPOSE:
    ///   Owns the frame counter and the CaptureScript. Game1 calls it twice per frame:
    ///     BeginFrame: counts the frame, feeds the scripted input and runs the actions of
    ///             this frame (state switches). Update and Draw run in lockstep, so
    ///             catch-up Updates after a slow frame are skipped.
    ///     Draw:   renders the scene into an 800x480 RenderTarget2D (virtual resolution,
    ///             identity matrix), copies it to the back buffer, saves the screenshots
    ///             of this frame as PNG and exits the game after the last frame.
    ///   Because the picture is rendered at virtual resolution, screenshots look the
    ///   same on every monitor.
    ///   DESIGN PATTERNS APPLIED:
    ///   [MEDIATOR / FACADE] Game1 only talks to the director; scripts, input and file
    ///   saving stay behind it. [STRATEGY] The input is a ScriptedInputReader.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Capture logic lives here, not in Game1 or in the game states.
    ///   [D] Game1 passes the scene drawing as a delegate; the director never knows
    ///       which state is active.
    /// </summary>
    public sealed class CaptureDirector
    {
        public const int Width = 800;
        public const int Height = 480;

        private readonly CaptureScript _script;
        private readonly string _outputDirectory;
        private int _frame = -1;
        private int _shotsTaken;
        private bool _frameDrawn = true; // lockstep: one Update per Draw
        private RenderTarget2D _target;
        private SpriteBatch _blitBatch;

        public CaptureDirector(CaptureOptions options)
        {
            _script = CaptureScripts.Create(options.ScriptName, CaptureScripts.CountLevels());
            _outputDirectory = options.OutputDirectory;
            Directory.CreateDirectory(_outputDirectory);
        }

        /// <summary>The save the capture run uses: in memory, with the fake bests of the script (never the real file).</summary>
        public ISaveStore SaveStore => _script.SaveStore;

        /// <summary>The input strategy that replaces the keyboard.</summary>
        public IInputReader Input => _script.Input;

        /// <summary>
        /// Starts the next script frame. Returns false (skip this Update) while the previous
        /// frame has not been drawn yet: after a slow frame (start-up) MonoGame runs extra
        /// Updates to catch up, which would skip screenshots. Lockstep keeps each shot exact.
        /// </summary>
        public bool BeginFrame(Game1 game)
        {
            if (!_frameDrawn) return false;
            _frameDrawn = false;

            _frame++;
            _script.Input.Frame = _frame;

            foreach (var step in _script.Actions.Where(a => a.Frame == _frame))
                step.Action(game);
            return true;
        }

        /// <param name="drawScene">Draws the current game state with the given transform matrix.</param>
        public void Draw(Game1 game, Action<Matrix> drawScene)
        {
            var device = game.GraphicsDevice;
            _target ??= new RenderTarget2D(device, Width, Height, false, SurfaceFormat.Color,
                DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            _blitBatch ??= new SpriteBatch(device);

            device.SetRenderTarget(_target);
            drawScene(Matrix.Identity);
            device.SetRenderTarget(null);

            device.Clear(Color.Black);
            _blitBatch.Begin();
            _blitBatch.Draw(_target, new Rectangle(0, 0, device.Viewport.Width, device.Viewport.Height), Color.White);
            _blitBatch.End();

            SaveDueShots();
            _frameDrawn = true;

            if (_frame >= _script.EndFrame) game.Exit();
        }

        // Saves every screenshot whose frame is reached (also one that was skipped by a double Update)
        private void SaveDueShots()
        {
            var shots = _script.Shots;
            while (_shotsTaken < shots.Count && shots[_shotsTaken].Frame <= _frame)
            {
                string file = Path.Combine(_outputDirectory, $"{_shotsTaken + 1:00}_{shots[_shotsTaken].Name}.png");
                using var stream = File.Create(file);
                _target.SaveAsPng(stream, Width, Height);
                _shotsTaken++;
            }
        }
    }
}
