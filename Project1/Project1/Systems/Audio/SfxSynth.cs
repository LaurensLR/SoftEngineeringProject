using System;

namespace CherryCollector.Systems.Audio
{
    /// <summary>The kinds of sound effect the game has.</summary>
    public enum Sfx
    {
        Jump,
        Stomp,
        Cherry,
        Hurt,
        DoorOpen,
        Death,
        ButtonClick,
        LevelComplete,
        Spring,
        Checkpoint,
        ExtraLife,
        Crumble,
        FrogJump,
        Shoot,
    }

    /// <summary>The wave shapes of the synthesizer.</summary>
    public enum Wave
    {
        /// <summary>Hollow 8-bit lead, 50% duty.</summary>
        Square,
        /// <summary>Thinner, more nasal square, 25% duty.</summary>
        Pulse,
        /// <summary>Soft and round, good for bass.</summary>
        Triangle,
        /// <summary>Pure tone.</summary>
        Sine,
        /// <summary>Random values held for one wave period; the pitch sets how rough it sounds.</summary>
        Noise,
    }

    /// <summary>
    ///   SfxSynth CLASS - CHIPTUNE SOUND GENERATION WITHOUT ASSET FILES
    ///   PURPOSE:
    ///   Makes every sound effect of the game from maths: square, triangle and noise waves
    ///   with a pitch slide and a volume envelope, as 16 bit samples. No audio files are
    ///   downloaded or loaded, so there are no licenses to track. This class is pure (no
    ///   MonoGame types), so it is unit tested; AudioManager turns the samples into
    ///   SoundEffects.
    ///   HOW A TONE IS MADE:
    ///   The frequency moves in a straight line from a start to an end pitch while the phase
    ///   (0 to 1, one period) is accumulated, so a slide has no clicks. The volume rises over
    ///   a few milliseconds (no click at the start) and then falls to zero at the end.
    ///   Noise uses a seeded Random, so every call gives the same samples.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only produces samples. Playing, mixing with the settings and the event
    ///       subscriptions are AudioManager's job; the music notes are MusicComposer's.
    /// </summary>
    public static class SfxSynth
    {
        public const int SampleRate = 22050;

        private const float AttackSeconds = 0.003f;

        /// <summary>A silent buffer (all zeros) long enough for <paramref name="seconds"/> of sound.</summary>
        public static float[] CreateBuffer(float seconds)
        {
            return new float[(int)Math.Round(seconds * SampleRate)];
        }

        /// <summary>
        /// Adds one tone into <paramref name="buffer"/> (sounds on top of what is there). Samples that
        /// fall outside the buffer are dropped.
        /// </summary>
        /// <param name="startSecond">Where in the buffer the tone begins.</param>
        /// <param name="startHz">Pitch at the start (for noise: how fast the random value changes).</param>
        /// <param name="endHz">Pitch at the end; different from startHz makes a slide.</param>
        /// <param name="volume">Peak amplitude, 0 to 1.</param>
        /// <param name="decayPower">1 = volume falls in a straight line, below 1 the note is fuller for longer, above 1 it is plucked.</param>
        public static void AddTone(float[] buffer, float startSecond, Wave wave, float startHz, float endHz,
            float seconds, float volume, float decayPower = 1f)
        {
            int first = (int)Math.Round(startSecond * SampleRate);
            int length = (int)Math.Round(seconds * SampleRate);
            var random = new Random(1);
            float phase = 0f;
            float noise = 0f;

            for (int i = 0; i < length && first + i < buffer.Length; i++)
            {
                float t = (float)i / length; // 0 to 1 over the tone
                float hz = startHz + (endHz - startHz) * t;

                phase += hz / SampleRate;
                if (phase >= 1f)
                {
                    phase -= (float)Math.Floor(phase);
                    noise = random.NextSingle() * 2f - 1f;
                }

                float attack = Math.Min(1f, i / (AttackSeconds * SampleRate));
                float fall = (float)Math.Pow(1f - t, decayPower);
                buffer[first + i] += Sample(wave, phase, noise) * volume * attack * fall;
            }
        }

        /// <summary>One sample (-1 to 1) of the wave at the given phase (0 to 1).</summary>
        private static float Sample(Wave wave, float phase, float noise)
        {
            switch (wave)
            {
                case Wave.Square: return phase < 0.5f ? 1f : -1f;
                case Wave.Pulse: return phase < 0.25f ? 1f : -1f;
                case Wave.Triangle: return 4f * Math.Abs(phase - 0.5f) - 1f;
                case Wave.Sine: return (float)Math.Sin(phase * Math.PI * 2.0);
                default: return noise;
            }
        }

        /// <summary>Converts mixed float samples to 16 bit, clipping anything beyond -1 to 1.</summary>
        public static short[] ToPcm(float[] samples)
        {
            var pcm = new short[samples.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                float clipped = Math.Max(-1f, Math.Min(1f, samples[i]));
                pcm[i] = (short)Math.Round(clipped * short.MaxValue);
            }
            return pcm;
        }

        /// <summary>The bytes of a mono 16 bit little-endian buffer, the format of SoundEffect.</summary>
        public static byte[] ToBytes(short[] pcm)
        {
            var bytes = new byte[pcm.Length * 2];
            for (int i = 0; i < pcm.Length; i++)
            {
                bytes[i * 2] = (byte)(pcm[i] & 0xFF);
                bytes[i * 2 + 1] = (byte)((pcm[i] >> 8) & 0xFF);
            }
            return bytes;
        }

        /// <summary>The samples of one sound effect.</summary>
        public static short[] Create(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Jump: return Jump();
                case Sfx.Stomp: return Stomp();
                case Sfx.Cherry: return Cherry();
                case Sfx.Hurt: return Hurt();
                case Sfx.DoorOpen: return DoorOpen();
                case Sfx.Death: return Death();
                case Sfx.ButtonClick: return ButtonClick();
                case Sfx.LevelComplete: return LevelComplete();
                case Sfx.Spring: return Spring();
                case Sfx.Checkpoint: return Checkpoint();
                case Sfx.ExtraLife: return ExtraLife();
                case Sfx.Crumble: return Crumble();
                case Sfx.FrogJump: return FrogJump();
                case Sfx.Shoot: return Shoot();
                default: throw new ArgumentOutOfRangeException(nameof(sfx), sfx, "No recipe for this sound.");
            }
        }

        // A quick rising chirp
        private static short[] Jump()
        {
            var b = CreateBuffer(0.18f);
            AddTone(b, 0f, Wave.Square, 300f, 750f, 0.18f, 0.30f);
            return ToPcm(b);
        }

        // A falling thump with a burst of noise on top
        private static short[] Stomp()
        {
            var b = CreateBuffer(0.2f);
            AddTone(b, 0f, Wave.Square, 520f, 110f, 0.15f, 0.30f);
            AddTone(b, 0f, Wave.Noise, 3500f, 3500f, 0.06f, 0.22f);
            return ToPcm(b);
        }

        // Two bright notes going up
        private static short[] Cherry()
        {
            var b = CreateBuffer(0.22f);
            AddTone(b, 0f, Wave.Square, 988f, 988f, 0.07f, 0.26f);
            AddTone(b, 0.07f, Wave.Square, 1319f, 1319f, 0.15f, 0.26f);
            return ToPcm(b);
        }

        // A long falling buzz with rough noise
        private static short[] Hurt()
        {
            var b = CreateBuffer(0.35f);
            AddTone(b, 0f, Wave.Square, 420f, 70f, 0.35f, 0.30f);
            AddTone(b, 0f, Wave.Noise, 1800f, 600f, 0.2f, 0.18f);
            return ToPcm(b);
        }

        // Three soft notes going up, like a lock clicking open
        private static short[] DoorOpen()
        {
            var b = CreateBuffer(0.4f);
            AddTone(b, 0f, Wave.Triangle, 523f, 523f, 0.1f, 0.40f);
            AddTone(b, 0.1f, Wave.Triangle, 659f, 659f, 0.1f, 0.40f);
            AddTone(b, 0.2f, Wave.Triangle, 784f, 784f, 0.2f, 0.40f);
            return ToPcm(b);
        }

        // A slow fall of pitch into noise
        private static short[] Death()
        {
            var b = CreateBuffer(0.8f);
            AddTone(b, 0f, Wave.Square, 600f, 55f, 0.8f, 0.30f, 0.7f);
            AddTone(b, 0.1f, Wave.Noise, 1500f, 300f, 0.5f, 0.15f);
            return ToPcm(b);
        }

        // A short blip
        private static short[] ButtonClick()
        {
            var b = CreateBuffer(0.07f);
            AddTone(b, 0f, Wave.Square, 1100f, 1100f, 0.03f, 0.22f);
            AddTone(b, 0.03f, Wave.Square, 1650f, 1650f, 0.04f, 0.22f);
            return ToPcm(b);
        }

        // A rubbery "boing": a fast rising sweep with a lower wobble underneath
        private static short[] Spring()
        {
            var b = CreateBuffer(0.3f);
            AddTone(b, 0f, Wave.Triangle, 180f, 900f, 0.3f, 0.45f, 1.5f);
            AddTone(b, 0f, Wave.Square, 360f, 1300f, 0.2f, 0.15f);
            return ToPcm(b);
        }

        // Two short notes up and a held third: a flag going up
        private static short[] Checkpoint()
        {
            var b = CreateBuffer(0.45f);
            AddTone(b, 0f, Wave.Pulse, 659f, 659f, 0.08f, 0.25f);
            AddTone(b, 0.08f, Wave.Pulse, 880f, 880f, 0.08f, 0.25f);
            AddTone(b, 0.16f, Wave.Pulse, 1175f, 1175f, 0.29f, 0.25f, 1.5f);
            return ToPcm(b);
        }

        // A warm, quick arpeggio that ends high: a heart pickup
        private static short[] ExtraLife()
        {
            var b = CreateBuffer(0.5f);
            float[] notes = { 523f, 659f, 784f, 1047f, 1319f };
            for (int i = 0; i < notes.Length; i++)
            {
                float length = i == notes.Length - 1 ? 0.2f : 0.07f;
                AddTone(b, i * 0.07f, Wave.Triangle, notes[i], notes[i], length, 0.4f, 0.8f);
            }
            return ToPcm(b);
        }

        // Dry noise crackle with a low rumble falling away
        private static short[] Crumble()
        {
            var b = CreateBuffer(0.35f);
            AddTone(b, 0f, Wave.Noise, 900f, 400f, 0.3f, 0.3f, 1.2f);
            AddTone(b, 0f, Wave.Square, 120f, 60f, 0.3f, 0.2f);
            return ToPcm(b);
        }

        // A short low "blup": a quick falling then rising croak
        private static short[] FrogJump()
        {
            var b = CreateBuffer(0.2f);
            AddTone(b, 0f, Wave.Triangle, 320f, 140f, 0.09f, 0.4f);
            AddTone(b, 0.08f, Wave.Triangle, 140f, 380f, 0.11f, 0.4f, 1.2f);
            return ToPcm(b);
        }

        // A dry "pew": a fast falling pulse with a puff of noise
        private static short[] Shoot()
        {
            var b = CreateBuffer(0.22f);
            AddTone(b, 0f, Wave.Pulse, 900f, 220f, 0.2f, 0.25f, 1.4f);
            AddTone(b, 0f, Wave.Noise, 1500f, 800f, 0.06f, 0.15f);
            return ToPcm(b);
        }

        // A four note fanfare: C E G high C
        private static short[] LevelComplete()
        {
            var b = CreateBuffer(0.7f);
            float[] notes = { 523f, 659f, 784f, 1047f };
            for (int i = 0; i < notes.Length; i++)
            {
                float length = i == notes.Length - 1 ? 0.3f : 0.1f;
                AddTone(b, i * 0.1f, Wave.Square, notes[i], notes[i], length, 0.25f, 0.6f);
                AddTone(b, i * 0.1f, Wave.Triangle, notes[i] / 2f, notes[i] / 2f, length, 0.25f, 0.6f);
            }
            return ToPcm(b);
        }
    }
}
