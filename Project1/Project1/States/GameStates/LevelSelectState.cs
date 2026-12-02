using CherryCollector.Core;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Save;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///   LevelSelectState CLASS - PICK A LEVEL TO PLAY
    ///   PURPOSE:
    ///   Lists every level with its best time, its best hardcore time and the golden cherries
    ///   found. Unlocked levels (finished levels + 1, level 1 always) can be started; locked ones
    ///   are grey and cannot. Starting one begins a new game at that level with full lives.
    ///   The data comes from ProgressTracker (the save file).
    ///   CONTROLS:
    ///   Mouse: click a row (hovering selects it). Keyboard and pad: MenuUp/MenuDown move the
    ///   selection (MenuNavigator, locked levels are skipped), Confirm starts the level (or goes
    ///   back on BACK), Back returns to the start menu.
    ///   STATE TRANSITIONS:
    ///     StartState → [LEVEL SELECT] → LevelSelectState → [row] → PlayingState
    ///                                                   → [BACK / Esc] → StartState
    ///   DESIGN PATTERNS APPLIED:
    ///   [STATE PATTERN - Concrete State]
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only this screen: drawing the list and starting a level; the unlock and best time rules live in SaveData.
    /// </summary>
    public class LevelSelectState : IGameState
    {
        private const int FirstRowY = 72;
        private const int RowHeight = 34;
        private const int RowStep = 37;
        private const int RowX = 100;
        private const int RowWidth = 600;

        // Text columns (virtual pixels)
        private const int LevelX = 120;
        private const int BestX = 270;
        private const int HardcoreX = 420;
        private const int GoldenX = 590;

        private readonly SpriteFont _font;
        private readonly int _levelCount;
        private readonly Button[] _rows;
        private readonly Button _backButton;
        private readonly MenuNavigator _navigator;
        private SaveData _save = new SaveData(); // replaced by the real progress on the first Update
        private int _lastHovered = -1;
        private bool _mouseSeen; // false until the first Update

        public LevelSelectState(SpriteFont font, int levelCount)
        {
            _font = font;
            _levelCount = levelCount;

            _rows = new Button[levelCount];
            for (int i = 0; i < levelCount; i++)
            {
                _rows[i] = new Button(new Rectangle(RowX, FirstRowY + i * RowStep, RowWidth, RowHeight), "", font, Color.White);
            }

            int backY = FirstRowY + levelCount * RowStep + 8;
            _backButton = new Button(new Rectangle(325, backY, 150, 40), "BACK", font, Color.White);

            // Items 0..levelCount-1 are the levels (locked ones are skipped), the last item is BACK
            _navigator = new MenuNavigator(levelCount + 1, index => index >= levelCount || _save.IsUnlocked(index + 1));
        }

        public void Update(IGameContext context, GameTime gameTime)
        {
            _save = context.Progress.Data;
            var input = context.Input;

            if (input.Back)
            {
                GoBack(context);
                return;
            }

            _navigator.Update(input);

            // Mouse: hovering a row selects it (only when the mouse moves onto a new row, so the keys still work)
            int hovered = -1;
            for (int i = 0; i < _levelCount; i++)
            {
                bool clicked = _rows[i].IsClicked(context.ScaleMatrix); // also keeps the hover state fresh
                if (_rows[i].IsHovered) hovered = i;
                if (clicked && _save.IsUnlocked(i + 1)) // a locked row does nothing
                {
                    context.Events.Publish(new ButtonClicked($"LEVEL {i + 1}"));
                    context.StartGameAt(i + 1);
                    return;
                }
            }

            bool backClicked = _backButton.IsClicked(context.ScaleMatrix, context.Events);
            if (_backButton.IsHovered) hovered = _levelCount;
            // A mouse that already rests on a row when the screen appears does not move the selection
            if (_mouseSeen && hovered != _lastHovered && hovered >= 0) _navigator.Select(hovered);
            _lastHovered = hovered;
            _mouseSeen = true;

            if (backClicked)
            {
                GoBack(context);
                return;
            }

            if (input.Confirm)
            {
                bool onBack = _navigator.Selected >= _levelCount;
                context.Events.Publish(new ButtonClicked(onBack ? "BACK" : $"LEVEL {_navigator.Selected + 1}")); // same click sound as the mouse
                if (onBack) GoBack(context);
                else context.StartGameAt(_navigator.Selected + 1);
            }
        }

        private static void GoBack(IGameContext context) => context.ChangeState(new StartState(context.Font));

        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            _save = context.Progress.Data;

            DrawCentered(spriteBatch, "SELECT LEVEL", 12, Color.Red);
            DrawColumnHeaders(spriteBatch);

            for (int i = 0; i < _levelCount; i++)
            {
                DrawRow(spriteBatch, i);
            }

            _backButton.Draw(spriteBatch);
            DrawSelection(spriteBatch);
        }

        private void DrawColumnHeaders(SpriteBatch spriteBatch)
        {
            const int y = 46;
            spriteBatch.DrawString(_font, "LEVEL", new Vector2(LevelX, y), Color.Gray);
            spriteBatch.DrawString(_font, "BEST", new Vector2(BestX, y), Color.Gray);
            spriteBatch.DrawString(_font, "HARDCORE", new Vector2(HardcoreX, y), Color.Gray);
            spriteBatch.DrawString(_font, "GOLD", new Vector2(GoldenX, y), Color.Gray);
        }

        private void DrawRow(SpriteBatch spriteBatch, int index)
        {
            int level = index + 1;
            var row = _rows[index];
            row.Draw(spriteBatch);

            float textY = FirstRowY + index * RowStep + 5;
            if (!_save.IsUnlocked(level))
            {
                spriteBatch.DrawString(_font, $"LEVEL {level}", new Vector2(LevelX, textY), Color.DimGray);
                spriteBatch.DrawString(_font, "LOCKED", new Vector2(BestX, textY), Color.DimGray);
                return;
            }

            spriteBatch.DrawString(_font, $"LEVEL {level}", new Vector2(LevelX, textY), Color.White);
            spriteBatch.DrawString(_font, TimeFormat.FormatOrNone(_save.BestTime(level, hardcore: false)), new Vector2(BestX, textY), Color.White);
            spriteBatch.DrawString(_font, TimeFormat.FormatOrNone(_save.BestTime(level, hardcore: true)), new Vector2(HardcoreX, textY), Color.OrangeRed);

            int golden = _save.GoldenCherriesFound(level);
            if (golden > 0) spriteBatch.DrawString(_font, golden.ToString(), new Vector2(GoldenX, textY), Color.Gold);
        }

        // A yellow frame around the selected row (or the BACK button)
        private void DrawSelection(SpriteBatch spriteBatch)
        {
            Rectangle bounds = _navigator.Selected >= _levelCount
                ? new Rectangle(325, FirstRowY + _levelCount * RowStep + 8, 150, 40)
                : new Rectangle(RowX, FirstRowY + _navigator.Selected * RowStep, RowWidth, RowHeight);
            bounds.Inflate(4, 3);

            const int thickness = 2;
            PixelTexture.Fill(spriteBatch, new Rectangle(bounds.Left, bounds.Top, bounds.Width, thickness), Color.Yellow);
            PixelTexture.Fill(spriteBatch, new Rectangle(bounds.Left, bounds.Bottom - thickness, bounds.Width, thickness), Color.Yellow);
            PixelTexture.Fill(spriteBatch, new Rectangle(bounds.Left, bounds.Top, thickness, bounds.Height), Color.Yellow);
            PixelTexture.Fill(spriteBatch, new Rectangle(bounds.Right - thickness, bounds.Top, thickness, bounds.Height), Color.Yellow);
        }

        private void DrawCentered(SpriteBatch spriteBatch, string text, int y, Color color)
        {
            Vector2 size = _font.MeasureString(text);
            spriteBatch.DrawString(_font, text, new Vector2(400 - size.X / 2, y), color);
        }
    }
}
