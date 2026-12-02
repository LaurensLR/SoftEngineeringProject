using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.States.GameStates;
using CherryCollector.Systems;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Input;
using CherryCollector.Systems.Save;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.Core
{
    /// <summary>
    ///   IGameContext INTERFACE - WHAT A GAME STATE MAY USE OF THE GAME
    ///   PURPOSE:
    ///   The narrow view of the game that IGameState implementations receive: the hero, the
    ///   levels, the HUD, the font, screen transform, camera, particles, settings, event bus, stats, saved progress, the
    ///   input of this frame, the key bindings, the key pressed this frame, the length of a fade, and a few actions (change state, restart, exit).
    ///   DESIGN PATTERNS APPLIED:
    ///   [MEDIATOR] States talk to the game through this one interface.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [D] Dependency Inversion Principle (DIP):
    ///       States depend on this abstraction, not on Game1 (which needs a GraphicsDevice).
    ///       Tests drive a state with a fake context.
    ///   [I] Interface Segregation Principle (ISP):
    ///       Only what states need; MonoGame internals (Content, GraphicsDevice) stay in Game1.
    ///   IMPLEMENTED BY: Game1 (and a fake in the tests)
    /// </summary>
    public interface IGameContext
    {
        /// <summary>The player character.</summary>
        Hero Hero { get; }

        /// <summary>The current level: objects, cherries, doors, level switching.</summary>
        LevelManager Levels { get; }

        /// <summary>The HUD: lives, level, cherries, messages and the level banner.</summary>
        UIManager UI { get; }

        /// <summary>The font of all text.</summary>
        SpriteFont Font { get; }

        /// <summary>Screen scale matrix, used to turn mouse positions into virtual coordinates.</summary>
        Matrix ScaleMatrix { get; }

        /// <summary>Transform of the frame being drawn. Fixed UI (HUD, menus) is drawn with it as is.</summary>
        Matrix ViewTransform { get; }

        /// <summary>Scrolls the level to follow the hero.</summary>
        Camera2D Camera { get; }

        /// <summary>Little pixel effects (sparkles, puffs, dust); the playing state updates and draws them.</summary>
        ParticleSystem Particles { get; }

        /// <summary>Options: hardcore, volumes, mute, fullscreen, reduce motion, show timer.</summary>
        GameSettings Settings { get; }

        /// <summary>The event bus: publish what happens, subscribe to react.</summary>
        IEventBus Events { get; }

        /// <summary>Deaths, hits, cherries and time per level of the current game.</summary>
        GameStats Stats { get; }

        /// <summary>The saved progress (unlocked levels, best times, settings) and the new-best tags of this game.</summary>
        ProgressTracker Progress { get; }

        /// <summary>The player input of this frame (one read per frame, shared by everyone).</summary>
        InputState Input { get; }

        /// <summary>The key bindings the keyboard reader uses; the CONTROLS screen changes them.</summary>
        InputBindings Bindings { get; }

        /// <summary>The key that went down this frame (any key, for the CONTROLS screen), or null.</summary>
        Keys? PressedKey { get; }

        /// <summary>Seconds of a fade (between states and between levels); 0 = switch at once (capture mode).</summary>
        float FadeSeconds { get; }

        /// <summary>STATE PATTERN: makes <paramref name="newState"/> the current state.</summary>
        void ChangeState(IGameState newState);

        /// <summary>Starts a new game: level 1, lives refilled, then PlayingState.</summary>
        void ResetGame();

        /// <summary>Starts a new game at the given level (1 = first), lives refilled, then PlayingState (level select).</summary>
        void StartGameAt(int levelNumber);

        /// <summary>Restarts the current level (retry after game over), lives refilled, then PlayingState.</summary>
        void RestartLevel();

        /// <summary>Gives the camera the size of the current level and puts it on the hero without smoothing.</summary>
        void FocusCameraOnHero();

        /// <summary>Closes the game.</summary>
        void Exit();
    }
}
