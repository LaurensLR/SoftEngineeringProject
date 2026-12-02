using CherryCollector.Core;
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
    ///     PlayingState → [Level complete]  → Stay (next level) OR WinState
    ///     PlayingState → [Esc / P]         → PauseState (resumes this same instance)
    ///   DESIGN PATTERNS APPLIED:      
    ///   [STATE PATTERN - Concrete State]        
    ///   This state encapsulates ALL gameplay logic. Game1 doesn't know about
    ///   collision checking, level progression, or death handling - PlayingState   
    ///   handles it all.       
    ///   [OBSERVER PATTERN]
    ///   Publishes LevelCompleted on the event bus; it never calls sound or stats itself.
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

        /// <summary>
        /// Main gameplay update loop. Coordinates all game systems.
        /// </summary>
        public void Update(IGameContext context, GameTime gameTime)
        {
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
            context.Camera.Follow(context.Hero.Bounds.Center.ToVector2(), (float)gameTime.ElapsedGameTime.TotalSeconds);
            context.Stats.Tick((float)gameTime.ElapsedGameTime.TotalSeconds);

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
                    // Progress to next level
                    context.Levels.NextLevel();
                    context.Hero.Respawn(context.Levels.SpawnPoint); // keeps lives; clears hurt cooldown, knockback and animation
                    context.FocusCameraOnHero();                        // new level size, camera starts on the hero
                    context.UI.ShowLevelIntro();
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
            spriteBatch.End();

            spriteBatch.Begin(transformMatrix: context.ViewTransform);
            context.UI.Draw(spriteBatch);      // Lives counter, messages
        }
    }
}
