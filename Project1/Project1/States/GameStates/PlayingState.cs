using CherryCollector.Core;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CherryCollector.Systems.Events;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///   PlayingState CLASS - ACTIVE GAMEPLAY SCREEN     
    /// PURPOSE:      
    ///   The main gameplay state where the player controls the Hero, collects 
    ///   cherries, avoids hazards, and tries to reach the door to complete levels.  
    ///   STATE TRANSITIONS:
    ///     PlayingState → [Hero dies]     → GameOverState    
    ///     PlayingState → [Level complete]  → Stay (next level, with a fade) OR WinState
    ///     PlayingState → [Esc / P]         → PauseState (resumes this same instance)
    ///   DESIGN PATTERNS APPLIED:      
    ///   [STATE PATTERN - Concrete State]        
    ///   This state encapsulates ALL gameplay logic. Game1 doesn't know about
    ///   collision checking, level progression, or death handling - PlayingState   
    ///   handles it all.       
    ///   [OBSERVER PATTERN]
    ///   Publishes LevelCompleted on the event bus; it never calls sound or stats itself.
    ///   It also updates and draws the particles and fades the camera shake each frame.
    ///   LEVEL TO LEVEL FADE:
    ///   Going to the next level is not a state change, so it gets its own ScreenFade of
    ///   context.FadeSeconds: the finished level is frozen while it goes dark, the next level
    ///   is loaded at black and plays while the black fades away. With FadeSeconds 0
    ///   (capture mode, most tests) the next level starts in the same frame.
    ///   [MEDIATOR PATTERN]   
    ///   PlayingState acts as a mediator between systems:     
    ///     - Doesn't inspect the doors directly      
    ///     - Asks LevelManager.CheckLevelCompletion(context.Hero.Bounds) instead    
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

        // The fade to the next level; null when no level change is going on
        private ScreenFade _levelFade;

        /// <summary>
        /// Main gameplay update loop. Coordinates all game systems.
        /// </summary>
        public void Update(IGameContext context, GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // LEVEL TO LEVEL FADE: frozen while it goes dark, next level at black, then play on
            if (_levelFade != null)
            {
                if (_levelFade.Update(dt)) StartNextLevel(context);
                if (_levelFade.IsFadingOut) return;
                if (_levelFade.IsDone) _levelFade = null;
            }

            // PAUSE: open on the key press (an edge in InputState); the same instance is resumed later
            if (context.Input.PausePressed)
            {
                context.ChangeState(new PauseState(context.Font, this));
                return;
            }

            // Update all game systems
            context.Levels.Update(gameTime);  // Enemies, collectibles
            context.Hero.Update(gameTime);          // Player physics, state
            context.UI.Update(gameTime);       // HUD messages
            context.Camera.Follow(context.Hero.Bounds.Center.ToVector2(), dt);
            context.Camera.UpdateShake(dt);
            context.Particles.Update(dt);
            context.Stats.Tick(dt);

            // DEATH CHECK: Wait for death animation to finish before transitioning
            if (context.Hero.Lives <= 0)
            {
                if (context.Hero.AnimationManager.CurrentAnimation.IsFinished)
                {
                    context.ChangeState(new GameOverState(context.Font));
                }
                return; // Don't check win conditions if dead
            }

            // WIN CHECK: SRP/MEDIATOR - Ask LevelManager, don't inspect door directly
            if (context.Levels.CheckLevelCompletion(context.Hero.Bounds))
            {
                context.Events.Publish(new LevelCompleted(context.Levels.CurrentLevelNumber));

                if (context.Levels.HasMoreLevels())
                {
                    // Progress to next level: at once, or at the black middle of a fade
                    if (context.FadeSeconds <= 0f) StartNextLevel(context);
                    else _levelFade = new ScreenFade(context.FadeSeconds);
                }
                else
                {
                    // All levels complete - victory!
                    context.ChangeState(new WinState(context.Font));
                }
            }
            // LOCKED DOOR: Player at door but hasn't collected all cherries
            else if (context.Levels.IsPlayerAtLockedDoor(context.Hero.Bounds))
            {
                context.UI.DisplayMessage("COLLECT ALL CHERRIES TO EXIT!", 1.5f);
            }
        }

        /// <summary>Loads the next level and puts the hero and the camera on its spawn point.</summary>
        private static void StartNextLevel(IGameContext context)
        {
            context.Levels.NextLevel();
            context.Hero.Respawn(context.Levels.SpawnPoint); // keeps lives; clears hurt cooldown, knockback and animation
            context.FocusCameraOnHero();                     // new level size, camera starts on the hero
            context.UI.ShowLevelIntro();
        }

        /// <summary>
        /// Renders all gameplay elements: level and hero scrolled by the camera, then the fixed HUD.
        /// </summary>
        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            // Game1 has already begun the batch with ViewTransform. Restart it with the
            // camera for the world, then back to ViewTransform so the HUD does not scroll.
            spriteBatch.End();
            spriteBatch.Begin(transformMatrix: context.Camera.GetMatrix() * context.ViewTransform);
            context.Levels.Draw(spriteBatch);  // Tiles, enemies, items
            context.Hero.Draw(spriteBatch);        // Player character
            context.Particles.Draw(spriteBatch);   // Sparkles, puffs, dust
            spriteBatch.End();

            spriteBatch.Begin(transformMatrix: context.ViewTransform);
            context.UI.Draw(spriteBatch);      // Lives counter, messages
            _levelFade?.Draw(spriteBatch);     // Black fade between two levels
        }
    }
}
