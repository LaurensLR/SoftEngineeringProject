using System;
using System.Collections.Generic;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework.Audio;

namespace CherryCollector.Systems.Audio
{
    /// <summary>
    ///   AudioManager CLASS - SOUND EFFECTS AND MUSIC
    ///   PURPOSE:
    ///   Plays the sound effects and the looping music of the level. It only listens to the
    ///   event bus (jump, stomp, cherry, hurt, door opened, death, button click, level
    ///   completed, level started, returned to menu, frog jump, turret shot and the Sprint 4 pickups), so no game object knows it exists. All
    ///   sounds are made at start-up by SfxSynth and MusicComposer; there are no audio files.
    ///   MUSIC:
    ///   LevelStarted starts the track of that level. HeroDied (game over), LevelCompleted
    ///   (the next level starts its own track, the last one leaves the win screen silent) and
    ///   ReturnedToMenu stop it, so the menus are silent.
    ///   VOLUME AND MUTE:
    ///   Volumes and Muted come from GameSettings (M toggles Muted in Game1). Sound effects
    ///   read them each time they play; Update() applies them to the music that is playing,
    ///   so a settings menu can change them at any moment.
    ///   NO AUDIO DEVICE:
    ///   Making a SoundEffect throws (for example NoAudioHardwareException) on a computer
    ///   without a sound card or OpenAL. The manager then switches itself off and every call
    ///   does nothing, so the game never fails because of sound. Game1 does not create an
    ///   AudioManager in capture mode, and the tests never do.
    ///   CLEAN-UP:
    ///   Dispose() (called from Game1.UnloadContent) stops the music and frees every
    ///   SoundEffect and the music instance.
    ///   DESIGN PATTERNS APPLIED:
    ///   [OBSERVER] A subscriber of IEventBus.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only turns events into playing sounds; the samples come from SfxSynth and
    ///       MusicComposer.
    /// </summary>
    public class AudioManager : IDisposable
    {
        private readonly GameSettings _settings;
        private readonly Dictionary<Sfx, SoundEffect> _effects = new();
        private readonly List<SoundEffect> _tracks = new();
        private SoundEffectInstance _music;
        private bool _available;

        public AudioManager(IEventBus events, GameSettings settings)
        {
            _settings = settings;

            try
            {
                foreach (Sfx sfx in Enum.GetValues(typeof(Sfx)))
                {
                    _effects[sfx] = CreateEffect(SfxSynth.Create(sfx));
                }
                for (int i = 0; i < MusicComposer.TrackCount; i++)
                {
                    _tracks.Add(CreateEffect(MusicComposer.CreateTrack(i)));
                }
                _available = true;
            }
            catch (Exception)
            {
                // No sound card, no OpenAL, or any other audio failure: the game runs silent
                Dispose(); // frees what was made before the failure
                return;
            }

            events.Subscribe<HeroJumped>(_ => Play(Sfx.Jump));
            events.Subscribe<EnemyStomped>(_ => Play(Sfx.Stomp));
            events.Subscribe<CherryCollected>(_ => Play(Sfx.Cherry));
            events.Subscribe<HeroHurt>(_ => Play(Sfx.Hurt));
            events.Subscribe<DoorOpened>(_ => Play(Sfx.DoorOpen));
            events.Subscribe<ButtonClicked>(_ => Play(Sfx.ButtonClick));
            events.Subscribe<GoldenCherryCollected>(_ => Play(Sfx.Cherry));
            events.Subscribe<SpringBounced>(_ => Play(Sfx.Spring));
            events.Subscribe<CheckpointReached>(_ => Play(Sfx.Checkpoint));
            events.Subscribe<ExtraLifeCollected>(_ => Play(Sfx.ExtraLife));
            events.Subscribe<BlockCrumbled>(_ => Play(Sfx.Crumble));
            events.Subscribe<FrogJumped>(_ => Play(Sfx.FrogJump));
            events.Subscribe<TurretFired>(_ => Play(Sfx.Shoot));
            events.Subscribe<HeroDied>(_ =>
            {
                StopMusic();
                Play(Sfx.Death);
            });
            events.Subscribe<LevelCompleted>(_ =>
            {
                StopMusic(); // the next level starts its own track, the last level leaves silence for the win screen
                Play(Sfx.LevelComplete);
            });
            events.Subscribe<LevelStarted>(e => StartMusic(e.LevelNumber - 1));
            events.Subscribe<ReturnedToMenu>(_ => StopMusic());
        }

        /// <summary>False when no sound could be set up (the manager does nothing then).</summary>
        public bool IsAvailable => _available;

        /// <summary>Applies the music volume and mute to the music that is playing. Call once per frame.</summary>
        public void Update()
        {
            if (_music == null) return;

            try
            {
                _music.Volume = _settings.Muted ? 0f : _settings.MusicVolume;
            }
            catch (Exception)
            {
                _available = false;
                _music = null; // don't throw again every frame
            }
        }

        /// <summary>Stops the music and frees all sounds; the manager does nothing afterwards.</summary>
        public void Dispose()
        {
            StopMusic();
            _available = false;

            foreach (var effect in _effects.Values) effect.Dispose();
            foreach (var track in _tracks) track.Dispose();
            _effects.Clear();
            _tracks.Clear();
        }

        private static SoundEffect CreateEffect(short[] pcm)
        {
            return new SoundEffect(SfxSynth.ToBytes(pcm), SfxSynth.SampleRate, AudioChannels.Mono);
        }

        private void Play(Sfx sfx)
        {
            if (!_available || _settings.Muted) return;

            try
            {
                _effects[sfx].Play(_settings.SfxVolume, 0f, 0f);
            }
            catch (Exception)
            {
                _available = false;
            }
        }

        private void StartMusic(int levelIndex)
        {
            StopMusic();
            if (!_available) return;

            try
            {
                _music = _tracks[MusicComposer.TrackIndexForLevel(levelIndex)].CreateInstance();
                _music.IsLooped = true;
                _music.Volume = _settings.Muted ? 0f : _settings.MusicVolume;
                _music.Play();
            }
            catch (Exception)
            {
                _available = false;
            }
        }

        private void StopMusic()
        {
            if (_music == null) return;

            try
            {
                _music.Stop();
                _music.Dispose();
            }
            catch (Exception)
            {
                _available = false;
            }
            _music = null;
        }
    }
}
