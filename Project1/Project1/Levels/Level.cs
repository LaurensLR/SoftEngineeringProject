using CherryCollector.Core;
using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;

namespace CherryCollector.Levels
{
    /// <summary>
    ///         Level CLASS - LEVEL DATA AND PARSING     
    ///   PURPOSE:
    ///   Manages level data storage and parsing of string-based level maps into     
    ///   actual game objects. Acts as the bridge between raw data and game world.   
    ///   COORDINATE SYSTEM:
    ///     • X position = column index × tileSize (16 pixels)     
    ///     • Y position = row index × tileSize (16 pixels)   
    ///     • Top-left is (0, 0)     
    ///   LEVEL SIZE:
    ///     • Width = longest row × tileSize, Height = number of rows × tileSize
    ///     • Rows may have different lengths; a short row is empty on its right side
    ///     • Camera and physics read the size from here, not from screen constants
    ///   DESIGN PATTERNS APPLIED:     
    ///   [FACTORY PATTERN - Client]       
    ///   Level is a CLIENT of LevelObjectFactory. It:     
    ///     • Doesn't know HOW to create Tiles, Spikes, Cherries  
    ///     • Delegates object creation to the factory   
    ///     • Only knows WHAT characters mean (# = block, ^ = spike, P = hero spawn)    
    ///   [REPOSITORY PATTERN - Consumer]       
    ///   Level consumes data from an ILevelRepository (files in the game, memory in tests):  
    ///     • Doesn't store raw level strings itself    
    ///  • Fetches level data from the repository on initialization    
    ///     • Separation of data storage from data usage
    ///   SOLID PRINCIPLES APPLIED:        
    ///   [S] Single Responsibility Principle (SRP):    
    ///       Level ONLY parses maps and stores level objects.
    ///       It doesn't:       
    ///      • Create game objects (Factory's job)  
    ///         • Store raw level data (Repository's job)   
    ///         • Update or draw objects (LevelManager's job)     
    ///   [D] Dependency Inversion Principle (DIP):  
    ///     Level depends on LevelObjectFactory abstraction.     
    ///       Factory is injected via constructor (Dependency Injection).  
    ///   [O] Open/Closed Principle (OCP):     
    ///       New object types can be added by:   
    ///    1. Registering a new character in the Factory (see DefaultObjects)
    ///         2. Using new character in level strings   
    ///       Level class doesn't need modification.   
    /// </summary>
    public class Level
    {
        // Use IGameObject to support both physics and drawing
        public List<IGameObject> LevelObjects { get; private set; } = new();
        public int LevelCount => _levels.Count; // Expose the count

        /// <summary>Where the hero starts: the `P` tile of the current map (0,0 if the map has none).</summary>
        public Vector2 SpawnPoint { get; private set; }

        /// <summary>Width of the current map in pixels (its longest row).</summary>
        public int Width { get; private set; }

        /// <summary>Height of the current map in pixels (its number of rows).</summary>
        public int Height { get; private set; }

        public const char SpawnChar = 'P';
        public const int TileSize = 16;
        private readonly List<string[]> _levels = new();
        private readonly LevelObjectFactory _factory;
        private readonly IWorldQuery _world;

        public Level(LevelObjectFactory factory, IWorldQuery world, ILevelRepository repository)
        {
            _factory = factory;
            _world = world;
            InitializeLevels(repository);
            LoadLevel(0);
        }

        private void InitializeLevels(ILevelRepository repository)
        {
            // DESIGN PATTERN - Repository usage
            _levels.AddRange(repository.GetLevels());
        }

        public void LoadLevel(int index)
        {
            if (index < 0 || index >= _levels.Count) return;

            LevelObjects.Clear();
            SpawnPoint = Vector2.Zero;
            string[] map = _levels[index];
            Width = (map.Length == 0 ? 0 : map.Max(row => row.Length)) * TileSize;
            Height = map.Length * TileSize;

            for (int y = 0; y < map.Length; y++)
            {
                for (int x = 0; x < map[y].Length; x++)
                {
                    var position = new Vector2(x * TileSize, y * TileSize);

                    // The spawn tile is not an object, it only marks where the hero starts
                    if (map[y][x] == SpawnChar)
                    {
                        SpawnPoint = position;
                        continue;
                    }

                    // The factory now returns an object that implements IGameObject
                    var obj = _factory.CreateObject(map[y][x], position, _world);
                    if (obj != null) LevelObjects.Add(obj);
                }
            }
        }
    }
}