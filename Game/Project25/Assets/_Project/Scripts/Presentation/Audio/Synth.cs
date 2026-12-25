using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Tiny additive synthesiser used to build the game's sounds at start-up, so the prototype needs no
    /// audio files. Everything writes into plain float buffers that are then turned into AudioClips.
    /// </summary>
    public static class Synth
    {
        public const int Rate = 44100;
        private const float TwoPi = Mathf.PI * 2f;

        public static float[] Buffer(float seconds, int rate = Rate)
        {
            return new float[Mathf.Max(1, (int)(seconds * rate))];
        }

        /// <summary>Adds a tone with a quick attack and an exponential decay. Optional pitch glide and harmonics.</summary>
        public static void Tone(float[] buffer, float start, float duration, float frequency, float amplitude, float decay,
            float glideTo = 0f, float second = 0f, float third = 0f, float attack = 0.004f, int rate = Rate)
        {
            int first = (int)(start * rate);
            int count = (int)(duration * rate);
            int fade = Mathf.Max(1, (int)(0.006f * rate));
            double phase = 0.0;
            for (int i = 0; i < count; i++)
            {
                int index = first + i;
                if (index >= buffer.Length) break;
                float t = i / (float)rate;
                float f = glideTo > 0f ? Mathf.Lerp(frequency, glideTo, i / (float)count) : frequency;
                phase += TwoPi * f / rate;
                float envelope = Mathf.Min(1f, t / attack) * Mathf.Exp(-decay * t);
                if (count - i < fade) envelope *= (count - i) / (float)fade;
                float p = (float)phase;
                float value = Mathf.Sin(p);
                if (second != 0f) value += second * Mathf.Sin(2f * p);
                if (third != 0f) value += third * Mathf.Sin(3f * p);
                buffer[index] += value * amplitude * envelope;
            }
        }

        /// <summary>A struck-bell colour: the note plus two quieter, slightly out-of-tune partials.</summary>
        public static void Bell(float[] buffer, float start, float duration, float frequency, float amplitude, float decay = 6f, int rate = Rate)
        {
            Tone(buffer, start, duration, frequency, amplitude, decay, 0f, 0.25f, 0f, 0.003f, rate);
            Tone(buffer, start, duration * 0.6f, frequency * 2.76f, amplitude * 0.18f, decay * 2.2f, 0f, 0f, 0f, 0.002f, rate);
            Tone(buffer, start, duration * 0.4f, frequency * 5.4f, amplitude * 0.07f, decay * 3.5f, 0f, 0f, 0f, 0.002f, rate);
        }

        /// <summary>Adds filtered noise with an exponential decay. smoothing near 0 is dull, near 1 is bright.</summary>
        public static void Noise(float[] buffer, System.Random random, float start, float duration, float amplitude, float decay,
            float smoothing, bool removeLows = false, int rate = Rate)
        {
            int first = (int)(start * rate);
            int count = (int)(duration * rate);
            int fade = Mathf.Max(1, (int)(0.004f * rate));
            float low = 0f, slow = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = first + i;
                if (index >= buffer.Length) break;
                float t = i / (float)rate;
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low += smoothing * (white - low);
                float value = low;
                if (removeLows)
                {
                    slow += 0.02f * (low - slow);
                    value = low - slow;
                }
                float envelope = Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-decay * t);
                if (count - i < fade) envelope *= (count - i) / (float)fade;
                buffer[index] += value * amplitude * envelope;
            }
        }

        /// <summary>Scales the buffer so its loudest sample sits at <paramref name="peak"/>.</summary>
        public static void Normalize(float[] buffer, float peak)
        {
            float max = 0f;
            for (int i = 0; i < buffer.Length; i++) max = Mathf.Max(max, Mathf.Abs(buffer[i]));
            if (max < 0.0001f) return;
            float scale = peak / max;
            for (int i = 0; i < buffer.Length; i++) buffer[i] *= scale;
        }

        public static AudioClip ToClip(string name, float[] buffer, int rate = Rate)
        {
            var clip = AudioClip.Create(name, buffer.Length, 1, rate, false);
            clip.SetData(buffer, 0);
            return clip;
        }
    }
}
