using CherryCollector.Systems.Audio;

namespace CherryCollector.Tests
{
    public class AudioSynthTests
    {
        public static IEnumerable<object[]> AllSounds() =>
            Enum.GetValues<Sfx>().Select(s => new object[] { s });

        [Theory]
        [MemberData(nameof(AllSounds))]
        public void EverySound_HasSamples_ThatAreNotSilent(Sfx sfx)
        {
            var samples = SfxSynth.Create(sfx);

            Assert.True(samples.Length > SfxSynth.SampleRate / 40, "at least a few milliseconds long");
            Assert.Contains(samples, s => Math.Abs((int)s) > 1000);
        }

        [Theory]
        [MemberData(nameof(AllSounds))]
        public void EverySound_StartsAndEndsQuietly_SoItDoesNotClick(Sfx sfx)
        {
            var samples = SfxSynth.Create(sfx);

            Assert.True(Math.Abs((int)samples[0]) < 2000);
            Assert.True(Math.Abs((int)samples[^1]) < 2000);
        }

        [Theory]
        [MemberData(nameof(AllSounds))]
        public void EverySound_IsTheSameEveryTime(Sfx sfx)
        {
            Assert.Equal(SfxSynth.Create(sfx), SfxSynth.Create(sfx));
        }

        [Fact]
        public void CreateBuffer_HasTheRequestedLength()
        {
            var buffer = SfxSynth.CreateBuffer(0.5f);

            Assert.Equal(SfxSynth.SampleRate / 2, buffer.Length);
        }

        [Fact]
        public void Tone_WithAPitchSlideUp_CrossesZeroMoreOftenAtTheEnd()
        {
            var buffer = SfxSynth.CreateBuffer(0.4f);
            SfxSynth.AddTone(buffer, 0f, Wave.Square, 200f, 1600f, 0.4f, 0.5f, 0f); // decayPower 0: constant volume
            int half = buffer.Length / 2;

            int early = CountZeroCrossings(buffer, 0, half);
            int late = CountZeroCrossings(buffer, half, buffer.Length);

            Assert.True(late > early * 2, $"early {early}, late {late}");
        }

        [Fact]
        public void Tone_VolumeScalesTheAmplitude()
        {
            var quiet = SfxSynth.CreateBuffer(0.1f);
            var loud = SfxSynth.CreateBuffer(0.1f);
            SfxSynth.AddTone(quiet, 0f, Wave.Triangle, 440f, 440f, 0.1f, 0.1f);
            SfxSynth.AddTone(loud, 0f, Wave.Triangle, 440f, 440f, 0.1f, 0.4f);

            Assert.True(loud.Max() > quiet.Max() * 3f);
        }

        [Fact]
        public void ToPcm_ClipsInsteadOfWrapping()
        {
            var pcm = SfxSynth.ToPcm(new[] { 2f, -2f, 0f });

            Assert.Equal(short.MaxValue, pcm[0]);
            Assert.Equal(-short.MaxValue, pcm[1]);
            Assert.Equal(0, pcm[2]);
        }

        [Fact]
        public void ToBytes_IsLittleEndianPcm16()
        {
            var bytes = SfxSynth.ToBytes(new short[] { 0x1234, -2 });

            Assert.Equal(new byte[] { 0x34, 0x12, 0xFE, 0xFF }, bytes);
        }

        [Fact]
        public void Music_EveryLevelHasItsOwnTrack_ThatLoopsFromSilence()
        {
            var tracks = Enumerable.Range(0, MusicComposer.TrackCount).Select(MusicComposer.CreateTrack).ToList();

            Assert.True(MusicComposer.TrackCount >= 3);
            for (int i = 0; i < tracks.Count; i++)
            {
                Assert.Equal((int)Math.Round(MusicComposer.LoopSeconds(i) * SfxSynth.SampleRate), tracks[i].Length);
                Assert.Contains(tracks[i], s => Math.Abs((int)s) > 1000);
                Assert.True(Math.Abs((int)tracks[i][^1]) < 2000, "the loop ends quietly");
                for (int j = i + 1; j < tracks.Count; j++)
                    Assert.False(tracks[i].SequenceEqual(tracks[j]), $"track {i} and {j} are the same");
            }
        }

        [Fact]
        public void Music_LevelsBeyondTheLastTrack_WrapAround()
        {
            Assert.Equal(0, MusicComposer.TrackIndexForLevel(0));
            Assert.Equal(1, MusicComposer.TrackIndexForLevel(1));
            Assert.Equal(0, MusicComposer.TrackIndexForLevel(MusicComposer.TrackCount));
            Assert.Equal(1, MusicComposer.TrackIndexForLevel(MusicComposer.TrackCount + 1));
        }

        [Fact]
        public void Music_Frequency_FollowsEqualTemperament()
        {
            Assert.Equal(440f, MusicComposer.Frequency(69), 0.01f);
            Assert.Equal(880f, MusicComposer.Frequency(81), 0.01f);
            Assert.Equal(261.63f, MusicComposer.Frequency(60), 0.01f);
        }

        private static int CountZeroCrossings(float[] samples, int from, int to)
        {
            int count = 0;
            for (int i = from + 1; i < to; i++)
            {
                if ((samples[i - 1] <= 0) != (samples[i] <= 0)) count++;
            }
            return count;
        }
    }
}
