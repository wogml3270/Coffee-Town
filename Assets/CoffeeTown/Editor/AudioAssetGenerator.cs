using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CoffeeTown.Editor
{
    public static class AudioAssetGenerator
    {
        private const int SampleRate = 44100;

        public static void GenerateAll()
        {
            var directory = Path.Combine(Application.dataPath, "CoffeeTown", "Resources", "Audio");
            Directory.CreateDirectory(directory);
            Write(Path.Combine(directory, "cafe-morning-loop.wav"), 16f, CafeLoop);
            Write(Path.Combine(directory, "shift-open.wav"), .8f, (time, duration) => Bell(time, 523.25f) + Bell(time, 659.25f) * .7f);
            Write(Path.Combine(directory, "station-start.wav"), .32f, (time, duration) => Noise(time, 31) * Envelope(time, duration) * .28f + Square(time, 110f) * .18f);
            Write(Path.Combine(directory, "station-complete.wav"), .38f, (time, duration) => Sine(time, 440f + time * 420f) * Envelope(time, duration) * .55f);
            Write(Path.Combine(directory, "perfect.wav"), .65f, Perfect);
            Write(Path.Combine(directory, "order-complete.wav"), 1.05f, OrderComplete);
            AssetDatabase.Refresh();
        }

        private static float CafeLoop(float time, float duration)
        {
            // Warm, toy-piano cafe loop in C major. Keep the register bright and avoid
            // sustained low drones, which made the previous loop feel ominous.
            var melodyNotes = new[]
            {
                523.25f, 659.25f, 783.99f, 659.25f,
                587.33f, 698.46f, 880f, 698.46f,
                659.25f, 783.99f, 987.77f, 783.99f,
                587.33f, 659.25f, 783.99f, 523.25f
            };
            var chordRoots = new[] { 261.63f, 349.23f, 220f, 392f };
            var eighth = time % .5f;
            var melodyStep = Mathf.FloorToInt(time * 2f) % melodyNotes.Length;
            var bar = Mathf.FloorToInt(time / 4f) % chordRoots.Length;
            var root = chordRoots[bar];
            var melody = Triangle(time, melodyNotes[melodyStep]) * Mathf.Exp(-eighth * 6.5f) * .19f;
            var chordPulse = (Sine(time, root) + Sine(time, root * 1.25f) * .5f + Sine(time, root * 1.5f) * .4f)
                             * Mathf.Exp(-(time % 1f) * 4.5f) * .045f;
            var shaker = Noise(time, melodyStep * 131 + 11) * Mathf.Exp(-(time % .25f) * 34f) * .018f;
            return (melody + chordPulse + shaker) * FadeEdges(time, duration, .08f);
        }

        private static float Perfect(float time, float duration)
        {
            var notes = new[] { 659.25f, 783.99f, 1046.5f };
            var index = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(time / .16f));
            return Square(time, notes[index]) * Envelope(time % .16f, .16f) * .34f;
        }

        private static float OrderComplete(float time, float duration)
        {
            var notes = new[] { 523.25f, 659.25f, 783.99f, 1046.5f };
            var index = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(time / .22f));
            return (Triangle(time, notes[index]) * .42f + Sine(time, notes[index] * 2f) * .12f)
                   * Envelope(time % .22f, .22f);
        }

        private static float Bell(float time, float frequency) =>
            (Sine(time, frequency) + Sine(time, frequency * 2.01f) * .35f) * Mathf.Exp(-time * 5f) * .42f;

        private static float Sine(float time, float frequency) => Mathf.Sin(time * frequency * Mathf.PI * 2f);
        private static float Square(float time, float frequency) => Sine(time, frequency) >= 0f ? 1f : -1f;
        private static float Triangle(float time, float frequency) => Mathf.Asin(Sine(time, frequency)) * (2f / Mathf.PI);
        private static float Noise(float time, int seed)
        {
            var value = Mathf.Sin((Mathf.Floor(time * SampleRate) + seed) * 12.9898f) * 43758.5453f;
            return (value - Mathf.Floor(value)) * 2f - 1f;
        }
        private static float Envelope(float time, float duration) => Mathf.Clamp01(1f - time / duration) * Mathf.Clamp01(time * 40f);
        private static float FadeEdges(float time, float duration, float edge) => Mathf.Min(1f, time / edge, (duration - time) / edge);

        private static void Write(string path, float seconds, Func<float, float, float> generator)
        {
            var sampleCount = Mathf.CeilToInt(seconds * SampleRate);
            using (var stream = File.Create(path))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + sampleCount * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(SampleRate); writer.Write(SampleRate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(sampleCount * 2);
                for (var index = 0; index < sampleCount; index++)
                {
                    var sample = Mathf.Clamp(generator(index / (float)SampleRate, seconds), -.92f, .92f);
                    writer.Write((short)(sample * short.MaxValue));
                }
            }
        }
    }
}
