using CherryCollector;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CherryCollector.States.GameStates;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///   PlayingState CLASS - ACTIVE GAMEPLAY SCREEN     
    /// PURPOSE:      
    ///   The main gameplay state where the player controls the Hero, collects 
    ///   cherries, avoids hazards, and tries to reach the door to complete levels.  
    ///   STATE TRANSITIONS:
    ///     PlayingState → [Hero dies]     → GameOverState    
    ///     PlayingState → [Level complete]  → Stay (next level) OR WinState
    ///     PlayingState → [Esc / P]         → PauseState (resumes this same instance)
    ///   DESIGN PATTERNS APPLIED:      
    ///   [STATE PATTERN - Concrete State]        
    ///   This state encapsulates ALL gameplay logic. Game1 doesn't know about
    ///   collision checking, level progression, or death handling - PlayingState   
    ///   handles it all.       
    ///   [MEDIATOR PATTERN]   
    ///   PlayingState acts as a mediator between systems:     
    ///     - Doesn't inspect the doors directly      
    ///     - Asks LevelManager.CheckLevelCompletion(game.Hero.Bounds) instead    
    ///   This decouples PlayingState from internal level implementation.    
    ///   SOLID PRINCIPLES APPLIED:      
    ///   [S] Single Responsibility Principle (SRP):
    ///       PlayingState coordinates gameplay but DELEGATES actual work:   
    ///       - Hero handles its own physics and animation    
    ///       - LevelManager handles level completion logic       
    ///       - UIManager handles HUD rendering      
    ///   [O] Open/Closed Principle (OCP):       
    ///       New gameplay features can be added via the managers without    
    ///  changing PlayingState's structure.     
    /// </summary>
    public class PlayingState : IGameState
    {
        /// <summary>
        /// Default constructor - no special initialization needed.
        /// </summary>
        public PlayingState() { }

        // EDGE DETECTION - pause toggles on key press, not while held
        private bool _pauseWasDown = PauseState.IsPauseKeyDown();

        /// <summary>
        /// Called by PauseState when returning here, so a still-held Esc/P
        /// does not immediately re-open the pause menu.
        /// </summary>
        public void SyncInput()
        {
            _pauseWasDown = PauseState.IsPauseKeyDown();
        }

        /// <summary>
        /// Main gameplay update loop. Coordinates all game systems.
        /// </summary>
        public void Update(Game1 game, GameTime gameTime)
        {
            // PAUSE: open on key press edge; the same instance is resumed later
            bool pauseDown = PauseState.IsPauseKeyDown();
            bool pausePressed = pauseDown && !_pauseWasDown;
            _pauseWasDown = pauseDown;
            if (pausePressed)
            {
                game.SetGameState(new PauseState(game.Font, this));
                return;
            }

            // Update all game systems
            game.LevelManager.Update(gameTime);  // Enemies, collectibles
            game.Hero.Update(gameTime);          // Player physics, state
            game.UiManager.Update(gameTime);       // HUD messages
            game.Camera.Follow(game.Hero.Bounds.Center.ToVector2(), (float)gameTime.ElapsedGameTime.TotalSeconds);

            // DEATH CHECK: Wait for death animation to finish before transitioning
            if (game.Hero.Lives <= 0)
            {
                if (game.Hero.AnimationManager.CurrentAnimation.IsFinished)
                {
                    game.SetGameState(new GameOverState(game.Font));
                }
                return; // Don't check win conditions if dead
            }

            // WIN CHECK: SRP/MEDIATOR - Ask LevelManager, don't inspect door directly
            if (game.LevelManager.CheckLevelCompletion(game.Hero.Bounds))
            {
                if (game.LevelManager.HasMoreLevels())
                {
                    // Progress to next level
                    game.LevelManager.NextLevel();
                    game.Hero.Respawn(game.LevelManager.SpawnPoint); // keeps lives; clears hurt cooldown, knockback and animation
                    game.FocusCameraOnHero();                        // new level size, camera starts on the hero
                    game.UiManager.ShowLevelIntro();
                }
                else
                {
                    // All levels complete - victory!
                    game.SetGameState(new WinState(game.Font));
                }
            }
            // LOCKED DOOR: Player at door but hasn't collected all cherries
            else if (game.LevelManager.IsPlayerAtLockedDoor(game.Hero.Bounds))
            {
                game.UiManager.DisplayMessage("COLLECT ALL CHERRIES TO EXIT!", 1.5f);
            }
        }

        /// <summary>
        /// Renders all gameplay elements: level and hero scrolled by the camera, then the fixed HUD.
        /// </summary>
        public void Draw(Game1 game, SpriteBatch spriteBatch)
        {
            // Game1 has already begun the batch with ViewTransform. Restart it with the
            // camera for the world, then back to ViewTransform so the HUD does not scroll.
            spriteBatch.End();
            spriteBatch.Begin(transformMatrix: game.Camera.GetMatrix() * game.ViewTransform);
            game.LevelManager.Draw(spriteBatch);  // Tiles, enemies, items
            game.Hero.Draw(spriteBatch);        // Player character
            spriteBatch.End();

            spriteBatch.Begin(transformMatrix: game.ViewTransform);
            game.UiManager.Draw(spriteBatch);      // Lives counter, messages
        }
    }
}
