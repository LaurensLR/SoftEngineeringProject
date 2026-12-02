using CherryCollector.Core;
using CherryCollector.Entities.Base;
using CherryCollector.Entities.World;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using System.Linq;

namespace CherryCollector.Levels
{
    /// <summary>
    /// LevelManager CLASS - LEVEL LIFECYCLE COORDINATOR   
    ///   PURPOSE:   
    ///   High-level coordinator for level operations. Provides a clean API for     
    ///   the game to interact with levels without knowing internal details.  
    ///   ENCAPSULATION:    
    ///   PlayingState asks high-level questions:     
    ///    • "Is the level complete?" (not "Does the hero overlap this door?")    
    ///     • "Are all cherries collected?" (not manual LINQ queries)  
    ///   This hides implementation details from game state code.   
    ///   DESIGN PATTERNS APPLIED:    
    ///   [OBSERVER PATTERN]
    ///   Publishes LevelStarted and DoorOpened (last cherry taken) on the event bus.
    ///   It also tells the doors whether they are open, so they can draw locked or open.
    ///   It listens to CheckpointReached: the last flag touched is the RespawnPoint and the other
    ///   flags are lowered. Loading a level clears the checkpoint.
    ///   Collected items (ICollectable: cherries, golden cherries, hearts) and dead enemies are
    ///   removed after each update.
    ///   [FACADE PATTERN]   
    ///   LevelManager provides a simplified interface to the level subsystem
    ///   [MEDIATOR PATTERN]   
    ///   LevelManager mediates between:
    ///  • Game states (PlayingState) and level data
    ///     • Level objects and the game loop (Update/Draw)    
    ///   Objects don't communicate directly with game states.  
    ///   SOLID PRINCIPLES APPLIED:   
    ///   [S] Single Responsibility Principle (SRP):   
    ///       LevelManager coordinates level lifecycle only.    
    ///       It doesn't:     
    ///     • Parse level maps (Level does that)   
    ///    • Create objects (Factory does that)   
    ///    • Handle hero physics (PhysicsManager does that)
    ///   [O] Open/Closed Principle (OCP):    
    ///       New level features (checkpoints, secrets) can be added by:  
    ///       • Adding new query methods (HasCheckpoint(), GetSecretCount())   
    ///    • Existing code doesn't need modification      
    ///   [L] Liskov Substitution Principle (LSP):   
    ///       LevelManager doesn't prevent extending/overriding behavior.   
    ///       (e.g., CustomLevelManager can override NextLevel() logic)   
    ///   [I] Interface Segregation Principle (ISP):  
    ///       LevelManager uses narrow interfaces (e.g., IGameObject).   
    ///       Clients are not forced to depend on unneeded methods.   
    ///   [D] Dependency Inversion Principle (DIP):  
    ///       LevelManager works with IGameObject interface.    
    ///     Uses LINQ OfType<T> for type-specific queries (Cherry, Door).   
    ///       It also implements IWorldQuery, so objects such as the Snail read the
    ///       world through that small interface. Update() calls every object the
    ///       same way and never checks types.
    /// </summary>
    public class LevelManager : IWorldQuery
    {
        private readonly LevelObjectFactory _factory;
        private readonly Level _levelData;
        private int _currentLevelIndex = 0;
        private int _cherriesTotal; // cherries are removed once collected, so remember the starting count
        private readonly IEventBus _events;
        private bool _doorOpenedPublished;
        private int _goldenCherriesTotal;
        private Vector2? _checkpoint; // where the hero respawns after a fall; null = the level's spawn point

        // The list of all active objects in the current level
        public List<IGameObject> CurrentLevelObjects => _levelData.LevelObjects;

        /// <param name="events">Where LevelStarted and DoorOpened are published; null = nobody listens.</param>
        public LevelManager(LevelObjectFactory factory, ILevelRepository repository, IEventBus events = null)
        {
            _factory = factory;
            _events = events;
            _events?.Subscribe<CheckpointReached>(OnCheckpointReached);
            _levelData = new Level(_factory, this, repository);
            CountCherries();
            RefreshDoors();
        }

        public bool AllCherriesCollected()
        {
            return !CurrentLevelObjects.OfType<Cherry>().Any(c => !c.IsCollected);
        }

        // HUD queries (read-only facade over level state)
        public int CurrentLevelNumber => _currentLevelIndex + 1;
        public int LevelCount => _levelData.LevelCount;
        public int CherriesTotal => _cherriesTotal;

        /// <summary>Golden cherries the level held when it loaded (optional, not needed for the door).</summary>
        public int GoldenCherriesTotal => _goldenCherriesTotal;

        /// <summary>Size of the current level in pixels, taken from its map (camera and physics bounds).</summary>
        public int LevelWidth => _levelData.Width;
        public int LevelHeight => _levelData.Height;
        public int CherriesCollected => _cherriesTotal - CurrentLevelObjects.OfType<Cherry>().Count(c => !c.IsCollected);

        private void CountCherries()
        {
            _cherriesTotal = CurrentLevelObjects.OfType<Cherry>().Count();
            _goldenCherriesTotal = CurrentLevelObjects.OfType<GoldenCherry>().Count();
        }

        // Doors are open when no cherry is left (also true for a level without cherries)
        private void RefreshDoors()
        {
            bool open = AllCherriesCollected();
            foreach (var door in CurrentLevelObjects.OfType<Door>())
            {
                door.IsOpen = open;
            }
        }


        /// <summary>Where the hero starts this level (the `P` tile in the map).</summary>
        public Vector2 SpawnPoint => _levelData.SpawnPoint;

        /// <summary>Where the hero starts again after a fall: the last checkpoint, else the spawn point.</summary>
        public Vector2 RespawnPoint => _checkpoint ?? SpawnPoint;

        private void OnCheckpointReached(CheckpointReached reached)
        {
            _checkpoint = reached.Position;
            foreach (var flag in CurrentLevelObjects.OfType<Checkpoint>())
            {
                flag.IsRaised = flag.RespawnPoint == reached.Position; // only the last flag stays up
            }
        }

        /// <summary>True when the hero stands in any door and every cherry is collected.</summary>
        public bool CheckLevelCompletion(Rectangle heroBounds)
        {
            return IsInAnyDoor(heroBounds) && AllCherriesCollected();
        }

        /// <summary>True when the hero stands in a door but cherries are still missing.</summary>
        public bool IsPlayerAtLockedDoor(Rectangle heroBounds)
        {
            return IsInAnyDoor(heroBounds) && !AllCherriesCollected();
        }

        private bool IsInAnyDoor(Rectangle heroBounds)
        {
            return CurrentLevelObjects.OfType<Door>().Any(d => d.Overlaps(heroBounds));
        }

        /// <summary>The center of the hero (IWorldQuery). Hero sets it every frame; far away until the hero has moved in.</summary>
        public Vector2 HeroCenter { get; set; } = new Vector2(-10000, -10000);

        /// <summary>Adds an object to the current level (IWorldQuery), e.g. the shots of a turret.</summary>
        public void Spawn(IGameObject obj)
        {
            CurrentLevelObjects.Add(obj);
        }

        // IWorldQuery: solid blocks around an object (used by the Snail and the Frog)
        public bool IsSolidAt(Rectangle area)
        {
            return SolidBlocksIn(area).Any();
        }

        public IEnumerable<Rectangle> SolidBlocksIn(Rectangle area)
        {
            return CurrentLevelObjects
                .Where(o => o.CollisionType == CollisionType.Block && o.Bounds.Intersects(area))
                .Select(o => o.Bounds);
        }


        public void ResetLevel(bool backToStart = false)
        {
            if (backToStart)
            {
                _currentLevelIndex = 0;
            }

            LoadCurrentLevel();
        }


        /// <summary>Loads the given level (1 = first), e.g. from the level select screen. Out of range numbers are clamped.</summary>
        public void StartAtLevel(int levelNumber)
        {
            _currentLevelIndex = System.Math.Clamp(levelNumber - 1, 0, _levelData.LevelCount - 1);
            LoadCurrentLevel();
        }

        public bool HasMoreLevels()
        {
            return _currentLevelIndex + 1 < _levelData.LevelCount;
        }

        public void NextLevel()
        {
            _currentLevelIndex++;
            LoadCurrentLevel();
        }

        private void LoadCurrentLevel()
        {
            _levelData.LoadLevel(_currentLevelIndex);
            CountCherries();
            RefreshDoors();
            _doorOpenedPublished = false;
            _checkpoint = null;
            _events?.Publish(new LevelStarted(CurrentLevelNumber, _goldenCherriesTotal));
        }

        public void Update(GameTime gameTime)
        {
            // Create a copy list to iterate safely
            var objectsToUpdate = new List<IGameObject>(CurrentLevelObjects);

            foreach (var obj in objectsToUpdate)
            {
                obj.Update(gameTime);
            }

            _levelData.LevelObjects.RemoveAll(o => (o is ICollectable c && c.IsCollected) || (o is Enemy e && e.IsDead));

            // The door opens when the last cherry is gone (announced once per level)
            if (!_doorOpenedPublished && _cherriesTotal > 0 && AllCherriesCollected())
            {
                _doorOpenedPublished = true;
                RefreshDoors();
                _events?.Publish(new DoorOpened(CurrentLevelNumber));
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            foreach (var obj in CurrentLevelObjects)
            {
                obj.Draw(spriteBatch);
            }
        }
    }
}