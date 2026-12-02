using System.Collections.Generic;

namespace CherryCollector.Systems.Save
{
    /// <summary>
    ///   SettingsData CLASS - THE SETTINGS PART OF THE SAVE FILE
    ///   PURPOSE:
    ///   The values of GameSettings that the player keeps between sessions (hardcore is picked
    ///   per game on the start menu, so it is not saved). ApplyTo copies them into the running
    ///   GameSettings at start-up, CopyFrom takes them back before a save.
    ///   KeyBindings holds the rebound keys (action name to comma separated key names, see
    ///   InputBindings.ToSaved); an empty map means the standard keys.
    /// </summary>
    public class SettingsData
    {
        public float MusicVolume { get; set; } = GameSettings.DefaultMusicVolume;
        public float SfxVolume { get; set; } = GameSettings.DefaultSfxVolume;
        public bool Muted { get; set; }
        public bool Fullscreen { get; set; } = true;
        public bool ReduceMotion { get; set; }
        public bool ShowTimer { get; set; } = true;

        /// <summary>Key bindings: action name to comma separated key names, e.g. "Left" to "Left,A".</summary>
        public Dictionary<string, string> KeyBindings { get; set; } = new();

        /// <summary>Puts these values into the running settings (their setters clamp the volumes).</summary>
        public void ApplyTo(GameSettings settings)
        {
            settings.MusicVolume = MusicVolume;
            settings.SfxVolume = SfxVolume;
            settings.Muted = Muted;
            settings.Fullscreen = Fullscreen;
            settings.ReduceMotion = ReduceMotion;
            settings.ShowTimer = ShowTimer;
        }

        /// <summary>Takes the values of the running settings.</summary>
        public void CopyFrom(GameSettings settings)
        {
            MusicVolume = settings.MusicVolume;
            SfxVolume = settings.SfxVolume;
            Muted = settings.Muted;
            Fullscreen = settings.Fullscreen;
            ReduceMotion = settings.ReduceMotion;
            ShowTimer = settings.ShowTimer;
        }

        /// <summary>Repairs values from a file: a missing key map becomes empty, volumes go back to 0..1.</summary>
        public void Normalize()
        {
            KeyBindings ??= new Dictionary<string, string>();
            MusicVolume = float.IsFinite(MusicVolume) ? System.Math.Clamp(MusicVolume, 0f, 1f) : GameSettings.DefaultMusicVolume;
            SfxVolume = float.IsFinite(SfxVolume) ? System.Math.Clamp(SfxVolume, 0f, 1f) : GameSettings.DefaultSfxVolume;
        }
    }
}
