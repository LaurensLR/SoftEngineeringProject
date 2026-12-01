namespace CherryCollector.Systems
{
    /// <summary>
    ///   GameSettings CLASS - DIFFICULTY OPTIONS
    ///   PURPOSE:
    ///   Holds the options the player picks on the start menu. Game1 owns one
    ///   instance and passes it to the objects that need it (Hero reads MaxLives),
    ///   so the menu no longer reaches into the Hero to change its fields.
    ///   RULES:
    ///     • Normal mode: 3 lives
    ///     • Hardcore mode: 1 life
    /// </summary>
    public class GameSettings
    {
        public const int NormalLives = 3;
        public const int HardcoreLives = 1;

        /// <summary>One life instead of three.</summary>
        public bool Hardcore { get; set; }

        /// <summary>Lives the hero starts a new game with.</summary>
        public int MaxLives => Hardcore ? HardcoreLives : NormalLives;
    }
}
