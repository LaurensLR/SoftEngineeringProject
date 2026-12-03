using System;

namespace CherryCollector.Systems.Audio
{
    /// <summary>
    ///   MusicComposer CLASS - ONE LOOPING CHIPTUNE TRACK PER LEVEL
    ///   PURPOSE:
    ///   Builds a short song (four bars) from a note table: a pulse-wave melody, a triangle
    ///   bass and a noise hi-hat on the off-beats. Every level index gets its own track
    ///   (different key, tempo and tune); a level number beyond the last track wraps around.
    ///   The last note of a track ends before the track does, so the sound loops without a
    ///   click. Pure maths on top of SfxSynth, so it is unit tested without a sound card.
    ///   NOTE TABLE:
    ///   Notes are semitones above the track's root note (MIDI number), one entry per
    ///   eighth note (melody) or quarter note (bass). <see cref="Rest"/> is a pause.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only decides which notes play and mixes them; making a tone is SfxSynth's job.
    /// </summary>
    public static class MusicComposer
    {
        /// <summary>A pause in a note table.</summary>
        public const int Rest = int.MinValue;

        private const int Steps = 32;          // eighth notes per track: four bars of 4/4
        private const int R = Rest;

        private sealed class Track
        {
            public int Bpm;
            public int RootMidi;
            public int[] Melody;               // Steps entries, semitones above the root, one octave up when played
            public int[] Bass;                 // Steps / 2 entries, one per quarter note, one octave below the root
        }

        // Level 1: calm minor pentatonic. Level 2: brighter major. Level 3: fast and driving.
        private static readonly Track[] Tracks =
        {
            new Track
            {
                Bpm = 132, RootMidi = 57,
                Melody = new[] { 12, R, 15, 12, 10, R, 7, 10, 12, R, 15, 17, 15, R, 12, R,
                                 12, R, 15, 12, 10, R, 7, 10, 5, 7, 10, 12, 7, R, R, R },
                Bass = new[] { 0, 0, 7, 0, 0, 0, 10, 7, 0, 0, 7, 0, 5, 5, 7, 7 },
            },
            new Track
            {
                Bpm = 150, RootMidi = 52,
                Melody = new[] { 12, 14, 16, 14, 12, R, 9, R, 11, 12, 14, 16, 19, R, 16, R,
                                 12, 14, 16, 14, 12, R, 9, R, 7, 9, 11, 12, 14, R, R, R },
                Bass = new[] { 0, 0, 7, 7, 5, 5, 7, 7, 0, 0, 7, 7, 9, 9, 7, 7 },
            },
            new Track
            {
                Bpm = 168, RootMidi = 50,
                Melody = new[] { 12, 12, R, 15, 17, R, 15, R, 12, 12, R, 15, 19, R, 17, R,
                                 10, 10, R, 14, 17, R, 14, R, 12, 15, 17, 19, 22, R, R, R },
                Bass = new[] { 0, 0, 0, 0, 3, 3, 5, 5, 0, 0, 0, 0, 7, 7, 5, 5 },
            },
        };

        /// <summary>How many different tracks there are.</summary>
        public static int TrackCount => Tracks.Length;

        /// <summary>The track a level index (0 for level 1) plays: levels beyond the last track repeat them.</summary>
        public static int TrackIndexForLevel(int levelIndex)
        {
            return ((levelIndex % TrackCount) + TrackCount) % TrackCount;
        }

        /// <summary>Length of one loop in seconds.</summary>
        public static float LoopSeconds(int trackIndex)
        {
            return Steps * StepSeconds(Tracks[trackIndex]);
        }

        /// <summary>The samples of one loop of a track (mono, SfxSynth.SampleRate).</summary>
        public static short[] CreateTrack(int trackIndex)
        {
            var track = Tracks[trackIndex];
            float step = StepSeconds(track);
            var buffer = SfxSynth.CreateBuffer(Steps * step);

            for (int i = 0; i < Steps; i++)
            {
                float start = i * step;

                if (track.Melody[i] != Rest)
                {
                    float hz = Frequency(track.RootMidi + track.Melody[i]);
                    SfxSynth.AddTone(buffer, start, Wave.Pulse, hz, hz, step * 0.9f, 0.16f, 0.6f);
                }

                if (i % 2 == 0 && track.Bass[i / 2] != Rest)
                {
                    float hz = Frequency(track.RootMidi - 12 + track.Bass[i / 2]);
                    SfxSynth.AddTone(buffer, start, Wave.Triangle, hz, hz, step * 1.8f, 0.30f, 0.3f);
                }

                if (i % 2 == 1)
                {
                    SfxSynth.AddTone(buffer, start, Wave.Noise, 6000f, 6000f, 0.03f, 0.05f);
                }
            }

            return SfxSynth.ToPcm(buffer);
        }

        // An eighth note, from the tempo in quarter notes per minute
        private static float StepSeconds(Track track)
        {
            return 60f / track.Bpm / 2f;
        }

        /// <summary>Pitch of a MIDI note number (69 is the A of 440 Hz).</summary>
        public static float Frequency(int midi)
        {
            return 440f * (float)Math.Pow(2.0, (midi - 69) / 12.0);
        }
    }
}
