using Microsoft.Xna.Framework;

namespace CherryCollector.Systems
{
    /// <summary>
    ///   GameSettings CLASS - DIFFICULTY AND COMFORT OPTIONS
    ///   PURPOSE:
    ///   Holds the options of the game: the difficulty the player picks on the start menu,
    ///   the audio volumes and mute, and reduce motion. Game1 owns one instance and passes it
    ///   to the objects that need it (Hero reads MaxLives, AudioManager the volumes, Camera2D
    ///   ReduceMotion), so nobody reaches into another object to change its fields. A settings
    ///   menu only has to set these properties.
    ///   RULES:
    ///     • Normal mode: 3 lives
    ///     • Hardcore mode: 1 life
    ///     • Volumes are 0 to 1; a value outside that range is clamped
    ///     • Muted silences music and effects (toggled with M)
    ///     • ReduceMotion turns screen shake off
    ///     • ShowTimer shows the level timer in the HUD (default on)
    ///     • Fullscreen is the window mode at start-up (default on); Game1 keeps it in sync with F11
    ///   ProgressTracker fills these from the save file at start-up and saves them again.
    /// </summary>
    public class GameSettings
    {
        public const int NormalLives = 3;
        public const int HardcoreLives = 1;

        public const float DefaultMusicVolume = 0.5f;
        public const float DefaultSfxVolume = 0.8f;

        private float _musicVolume = DefaultMusicVolume;
        private float _sfxVolume = DefaultSfxVolume;

        /// <summary>One life instead of three.</summary>
        public bool Hardcore { get; set; }

        /// <summary>Lives the hero starts a new game with.</summary>
        public int MaxLives => Hardcore ? HardcoreLives : NormalLives;

        /// <summary>Volume of the music, 0 to 1.</summary>
        public float MusicVolume
        {
            get => _musicVolume;
            set => _musicVolume = MathHelper.Clamp(value, 0f, 1f);
        }

        /// <summary>Volume of the sound effects, 0 to 1.</summary>
        public float SfxVolume
        {
            get => _sfxVolume;
            set => _sfxVolume = MathHelper.Clamp(value, 0f, 1f);
        }

        /// <summary>No sound at all, whatever the volumes are.</summary>
        public bool Muted { get; set; }

        /// <summary>Turns off screen shake for players who find it unpleasant.</summary>
        public bool ReduceMotion { get; set; }

        /// <summary>Shows the level timer in the HUD.</summary>
        public bool ShowTimer { get; set; } = true;

        /// <summary>Fullscreen (true) or a 1280x720 window (false).</summary>
        public bool Fullscreen { get; set; } = true;
    }
}
