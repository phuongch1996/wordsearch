using System.Collections.Generic;
using UnityEngine;

namespace WordPuzzle
{
    internal static class TrailMusic
    {
        private enum Voice { Strings, Bell, Pluck, Flute }

        private readonly struct Score
        {
            internal readonly int Key, Tempo;
            internal readonly int[] Scale, Motif;
            internal readonly Voice Lead;

            internal Score(int key, int tempo, int[] scale, Voice lead, params int[] motif)
            {
                Key = key;
                Tempo = tempo;
                Scale = scale;
                Lead = lead;
                Motif = motif;
            }
        }

        private const int Rate = 16000;
        private const int Rest = -1;
        private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };
        private static readonly int[] Dorian = { 0, 2, 3, 5, 7, 9, 10 };
        private static readonly int[] HarmonicMinor = { 0, 2, 3, 5, 7, 8, 11 };
        private static readonly int[] Pentatonic = { 0, 2, 4, 7, 9 };
        private static readonly int[] InScale = { 0, 1, 5, 7, 8 };
        private static readonly int[,] Progression =
        {
            { 0, 0, 3, 3, 5, 3, 4, 0 },
            { 5, 5, 2, 3, 0, 3, 4, 4 },
            { 3, 3, 5, 5, 2, 2, 3, 4 },
            { 0, 2, 3, 3, 5, 4, 0, 0 }
        };
        private static readonly Dictionary<string, Score> Scores = new()
        {
            ["new-zealand"] = new(53, 66, Major, Voice.Bell, 2, Rest, 4, 3, 2, Rest, 1, 0),
            ["japan"] = new(57, 80, InScale, Voice.Pluck, 4, Rest, 3, 1, Rest, 2, 1, 0),
            ["norway"] = new(50, 66, Minor, Voice.Strings, 0, Rest, 3, Rest, 4, 6, Rest, 4),
            ["canada"] = new(52, 72, Dorian, Voice.Pluck, 0, 2, Rest, 4, 3, Rest, 5, 3),
            ["portugal"] = new(53, 94, Major, Voice.Pluck, 4, 5, Rest, 4, 2, 1, 2, Rest),
            ["costa-rica"] = new(55, 100, Pentatonic, Voice.Bell, 1, 2, 3, Rest, 4, 3, Rest, 1),
            ["morocco"] = new(52, 88, HarmonicMinor, Voice.Pluck, 0, 1, 2, Rest, 4, 3, 2, Rest),
            ["iceland"] = new(54, 60, Dorian, Voice.Bell, 4, Rest, Rest, 2, 5, Rest, 3, Rest),
            ["vietnam"] = new(55, 82, Pentatonic, Voice.Pluck, 3, 4, 3, 2, Rest, 1, 2, 0),
            ["greece"] = new(50, 92, Dorian, Voice.Pluck, 2, 3, 4, 6, 5, Rest, 4, 2),
            ["kenya"] = new(53, 104, Pentatonic, Voice.Bell, 0, 3, Rest, 1, 2, Rest, 4, 2),
            ["australia"] = new(48, 68, Minor, Voice.Flute, 2, Rest, 4, Rest, 6, 4, Rest, 3),
            ["chile"] = new(52, 84, Minor, Voice.Flute, 4, 2, 3, Rest, 2, 0, Rest, 1),
            ["peru"] = new(57, 96, Pentatonic, Voice.Flute, 4, 3, 2, 3, 4, Rest, 1, 0),
            ["switzerland"] = new(53, 78, Major, Voice.Bell, 0, Rest, 4, Rest, 5, 2, Rest, 4),
            ["egypt"] = new(50, 76, HarmonicMinor, Voice.Flute, 0, Rest, 1, 2, 4, 6, 4, 3),
            ["italy"] = new(55, 90, Major, Voice.Strings, 2, 3, 4, Rest, 6, 5, 4, 3),
            ["indonesia"] = new(54, 86, InScale, Voice.Bell, 0, 2, Rest, 1, 3, 2, 4, Rest),
            ["turkey"] = new(57, 83, HarmonicMinor, Voice.Pluck, 4, 5, 6, 4, Rest, 3, 1, 2),
            ["spain"] = new(52, 98, HarmonicMinor, Voice.Pluck, 2, 1, 0, 2, 3, 4, 3, Rest),
            ["nepal"] = new(50, 70, Pentatonic, Voice.Flute, 3, Rest, 4, 5, Rest, 3, 2, Rest),
            ["finland"] = new(52, 63, Minor, Voice.Strings, 5, Rest, 4, Rest, 2, 1, 3, Rest),
            ["madagascar"] = new(55, 106, Major, Voice.Pluck, 0, 2, 3, Rest, 5, 4, 2, 3),
            ["south-africa"] = new(53, 96, Pentatonic, Voice.Bell, 2, Rest, 0, 1, 3, 4, 3, Rest),
            ["mexico"] = new(52, 89, Major, Voice.Pluck, 4, 6, 5, 4, Rest, 2, 1, 0),
            ["brazil"] = new(53, 108, Dorian, Voice.Pluck, 1, 3, Rest, 4, Rest, 6, 5, 3),
            ["argentina"] = new(57, 84, Minor, Voice.Strings, 4, 3, Rest, 5, 7, 6, 4, Rest),
            ["south-korea"] = new(55, 77, Pentatonic, Voice.Flute, 2, Rest, 1, 4, 3, 2, Rest, 0),
            ["slovenia"] = new(50, 73, Major, Voice.Bell, 5, Rest, 4, 2, Rest, 3, 1, 2)
        };

        internal static AudioClip Create(int region)
        {
            var destination = TrailCampaign.Regions[region];
            var score = Scores[destination.artwork];
            float beat = 60f / Mathf.Lerp(52f, 64f, Mathf.InverseLerp(60f, 108f, score.Tempo));
            int barsPerSection = Progression.GetLength(1);
            var wave = new float[Mathf.RoundToInt(4f * Progression.Length * beat * Rate)];

            for (int bar = 0; bar < Progression.Length; bar++)
            {
                int section = bar / barsPerSection;
                int phraseBar = bar % barsPerSection;
                int root = Progression[section, phraseBar] % score.Scale.Length;
                float start = bar * 4f * beat;
                Mix(wave, start, 4.3f * beat, Pitch(score, root, -12), .11f, Voice.Strings);
                Mix(wave, start + .6f * beat, 3.5f * beat, Pitch(score, root + 2, -12), .065f, Voice.Strings);
                Mix(wave, start + 1.5f * beat, 2.7f * beat, Pitch(score, root + 4, -12), .05f, Voice.Strings);

                // The bridge leaves room for sustained harmony before the melody returns.
                if (section == 2 && phraseBar % 2 == 0) continue;
                if (bar == Progression.Length - 1)
                    Mix(wave, start + beat, 3.3f * beat, Pitch(score, 0, 0), .11f, score.Lead);
                else
                    MixMelody(wave, score, section, phraseBar, start, beat);
            }

            var clip = AudioClip.Create(destination.artwork, wave.Length, 1, Rate, false);
            clip.SetData(wave, 0);
            return clip;
        }

        private static void MixMelody(float[] wave, Score score, int section, int bar, float start, float beat)
        {
            int motifStart = (bar % 2) * 4;
            int turns = section == 1 ? 4 : 3;
            for (int note = 0; note < turns; note++)
            {
                int motifIndex = (motifStart + note + (section == 1 ? 2 : 0)) % score.Motif.Length;
                int degree = score.Motif[motifIndex];
                if (degree == Rest) continue;
                if (section == 1 && note == 1) degree++;
                if (section == 3 && bar >= 4) degree = Mathf.Max(0, degree - 1);

                float onset = start + (.35f + note + (section == 2 ? .5f : 0f)) * beat;
                float duration = (note == turns - 1 ? 1.75f : 1.45f) * beat;
                float frequency = Pitch(score, degree, 0);
                Mix(wave, onset, duration, frequency, note == 0 ? .135f : .105f, score.Lead);
                Mix(wave, onset + .62f * beat, duration, frequency, .025f, score.Lead);
            }
        }

        private static float Pitch(Score score, int degree, int register)
        {
            int midi = score.Key + register + score.Scale[degree % score.Scale.Length] + 12 * (degree / score.Scale.Length);
            return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        }

        private static void Mix(float[] wave, float start, float duration, float frequency, float gain, Voice voice)
        {
            int offset = Mathf.RoundToInt(start * Rate) % wave.Length;
            int count = Mathf.RoundToInt(duration * Rate);
            bool sustained = voice is Voice.Strings or Voice.Flute;
            float attack = Mathf.Min(duration * .3f, sustained ? .58f : .095f) * Rate;
            float release = Mathf.Min(duration * .45f, sustained ? .85f : .48f) * Rate;
            float decay = Mathf.Exp(-(sustained ? .3f : 2.5f) / count);
            float overtoneGain = voice switch { Voice.Strings => .085f, Voice.Bell => .12f, Voice.Pluck => .15f, _ => .06f };
            double step = 2.0 * System.Math.PI * frequency / Rate;
            double fundamental = 0, previous = -System.Math.Sin(step);
            double overtone = 0, previousOvertone = -System.Math.Sin(step * 2);
            double frequencyFactor = 2 * System.Math.Cos(step), overtoneFactor = 2 * System.Math.Cos(step * 2);
            for (int i = 0; i < count; i++)
            {
                float envelope = Mathf.Min(1f, Mathf.Min(i / attack, (count - 1 - i) / release));
                float smoothEnvelope = envelope * envelope * (3f - 2f * envelope);
                wave[offset] += (float)(fundamental + overtoneGain * overtone) * smoothEnvelope * gain;
                (fundamental, previous) = (frequencyFactor * fundamental - previous, fundamental);
                (overtone, previousOvertone) = (overtoneFactor * overtone - previousOvertone, overtone);
                gain *= decay;
                if (++offset == wave.Length) offset = 0;
            }
        }
    }
}
