using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Systems
{
    /// <summary>
    ///        UIManager CLASS - HEADS-UP DISPLAY SYSTEM
    ///   PURPOSE:
    ///   Manages the in-game user interface (HUD) that displays during gameplay:
    ///   lives, "LEVEL n/total", "CHERRIES x/y", a centered level intro banner and
    ///   temporary notification messages.
    ///   DESIGN PATTERNS APPLIED:
    ///   [OBSERVER PATTERN]
    ///   UIManager subscribes to Hero's LivesChanged event
    ///   Benefits:
    ///     - Hero doesn't know UIManager exists (loose coupling)
    ///     - UI updates automatically when lives change
    ///     - Multiple observers could subscribe (sound manager, achievements)
    ///   [FACADE USAGE]
    ///   Level info is read through LevelManager's query methods, never from
    ///   level objects directly.
    ///   [MEDIATOR PATTERN (partial)]
    ///   DisplayMessage() / ShowLevelIntro() allow game logic to show text without
    ///   knowing HOW it is displayed. The UI handles presentation details.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Single Responsibility Principle (SRP):
    ///       UIManager ONLY handles HUD rendering and message display.
    ///       It doesn't:
    ///         - Calculate lives (Hero does that)
    ///         - Count cherries (LevelManager does that)
    ///         - Decide when to show messages (states decide)
    ///         - Handle menu buttons (Button class does that)
    ///   [O] Open/Closed Principle (OCP):
    ///       New HUD elements (score, timer, minimap) can be added without
    ///       modifying existing code.
    ///   [D] Dependency Inversion Principle (DIP):
    ///       UIManager receives Hero and LevelManager via constructor injection.
    ///       It depends on Hero's event and LevelManager's queries, not their internals.
    /// </summary>
    public class UIManager
    {
        private const float LevelIntroDuration = 1.5f;

        private readonly SpriteFont _font;
        private readonly LevelManager _levelManager;
        private int _heroLives;

        // Message system fields
        private string _activeMessage = "";
        private float _messageTimer = 0f;

        // Level intro banner fields
        private string _bannerText = "";
        private float _bannerTimer = 0f;

        public UIManager(SpriteFont font, Hero hero, LevelManager levelManager)
        {
            _font = font;
            _levelManager = levelManager;
            _heroLives = hero.Lives;

            // Subscribe to the Hero's event (Observer Pattern)
            hero.LivesChanged += OnLivesChanged;
        }

        public void DisplayMessage(string message, float duration)
        {
            _activeMessage = message;
            _messageTimer = duration;
        }

        /// <summary>
        /// Shows "LEVEL n" centered for a short time. Call after a level (re)starts.
        /// </summary>
        public void ShowLevelIntro()
        {
            _bannerText = $"LEVEL {_levelManager.CurrentLevelNumber}";
            _bannerTimer = LevelIntroDuration;
            _messageTimer = 0f; // drop stale messages from the previous level
        }

        public void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_messageTimer > 0) _messageTimer -= dt;
            if (_bannerTimer > 0) _bannerTimer -= dt;
        }

        private void OnLivesChanged(object sender, int newLives)
        {
            _heroLives = newLives;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            // HUD row: lives (left), level (center), cherries (right)
            spriteBatch.DrawString(_font, $"LIVES: {_heroLives}", new Vector2(20, 20), Color.White);

            string level = $"LEVEL {_levelManager.CurrentLevelNumber}/{_levelManager.LevelCount}";
            spriteBatch.DrawString(_font, level, new Vector2(400 - _font.MeasureString(level).X / 2, 20), Color.White);

            string cherries = $"CHERRIES {_levelManager.CherriesCollected}/{_levelManager.CherriesTotal}";
            spriteBatch.DrawString(_font, cherries, new Vector2(780 - _font.MeasureString(cherries).X, 20), Color.White);

            // Level intro banner (centered, with a dark strip behind for readability)
            if (_bannerTimer > 0)
            {
                Vector2 size = _font.MeasureString(_bannerText) * 2f;
                Vector2 pos = new Vector2(400 - size.X / 2, 240 - size.Y / 2);
                PixelTexture.Fill(spriteBatch, new Rectangle(0, (int)pos.Y - 10, 800, (int)size.Y + 20), new Color(0, 0, 0, 140));
                spriteBatch.DrawString(_font, _bannerText, pos, Color.Yellow, 0f, Vector2.Zero, 2f, SpriteEffects.None, 0f);
            }

            // Draw active notification message if timer is running
            if (_messageTimer > 0)
            {
                // Positioned in the middle-bottom area of the 800x480 screen
                Vector2 textSize = _font.MeasureString(_activeMessage);
                Vector2 position = new Vector2(400 - textSize.X / 2, 400);
                spriteBatch.DrawString(_font, _activeMessage, position, Color.Yellow);
            }
        }
    }
}
