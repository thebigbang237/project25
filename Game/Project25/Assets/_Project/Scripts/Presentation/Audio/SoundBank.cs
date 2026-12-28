using System.Collections.Generic;
using UnityEngine;

namespace Game.Presentation.Audio
{
    public enum Sfx
    {
        Tap, DiceShake, DiceLand, Step, Deploy, Capture, Tower, Checkpoint, DuelTie, DuelWin, DuelLose, Blocked, SixAgain, Victory,
        TileBoost, TileTrap, TileShield, TileSwap, TileBonus, TileReveal, ShieldBreak,
    }

    /// <summary>
    /// Builds every sound effect and the ambient loop with <see cref="Synth"/>. These are first-pass
    /// placeholder sounds with the right timing and character; recorded or designed audio can replace
    /// any of them later by loading a clip under the same <see cref="Sfx"/> entry.
    /// </summary>
    public static class SoundBank
    {
        // Note frequencies (Hz).
        private const float F4 = 349.23f, A4 = 440f, C5 = 523.25f, E5 = 659.25f, G5 = 783.99f, C6 = 1046.5f, E6 = 1318.5f, G6 = 1568f;

        public static Dictionary<Sfx, AudioClip> BuildEffects()
        {
            var random = new System.Random(2025);
            var clips = new Dictionary<Sfx, AudioClip>();

            // Interface tap: a short soft click.
            var b = Synth.Buffer(0.06f);
            Synth.Tone(b, 0f, 0.06f, 880f, 0.6f, 70f, 660f);
            clips[Sfx.Tap] = Finish("Tap", b, 0.5f);

            // Die shaken: a handful of dry knocks, uneven like a real rattle.
            b = Synth.Buffer(0.5f);
            float time = 0f;
            for (int i = 0; i < 8; i++)
            {
                Synth.Noise(b, random, time, 0.035f, 0.9f, 110f, 0.3f, true);
                Synth.Tone(b, time, 0.03f, 1500f + (float)random.NextDouble() * 900f, 0.25f, 140f);
                time += 0.04f + (float)random.NextDouble() * 0.05f;
            }
            clips[Sfx.DiceShake] = Finish("DiceShake", b, 0.55f);

            // Die lands: a low knock on wood with a click on top.
            b = Synth.Buffer(0.22f);
            Synth.Tone(b, 0f, 0.2f, 170f, 1f, 28f, 85f, 0.3f);
            Synth.Noise(b, random, 0f, 0.03f, 0.6f, 160f, 0.6f, true);
            clips[Sfx.DiceLand] = Finish("DiceLand", b, 0.8f);

            // Pawn step: a wooden tick. Played at rising pitch along a move.
            b = Synth.Buffer(0.11f);
            Synth.Tone(b, 0f, 0.1f, 620f, 0.9f, 60f, 520f, 0.35f, 0.12f);
            Synth.Noise(b, random, 0f, 0.012f, 0.35f, 300f, 0.7f, true);
            clips[Sfx.Step] = Finish("Step", b, 0.6f);

            // Pawn comes out: two quick rising notes.
            b = Synth.Buffer(0.3f);
            Synth.Bell(b, 0f, 0.2f, C5, 0.7f, 14f);
            Synth.Bell(b, 0.09f, 0.21f, G5, 0.8f, 12f);
            clips[Sfx.Deploy] = Finish("Deploy", b, 0.6f);

            // Capture: a falling swoop ending in a thump.
            b = Synth.Buffer(0.5f);
            Synth.Tone(b, 0f, 0.28f, 820f, 0.6f, 6f, 160f, 0.4f, 0.2f);
            Synth.Tone(b, 0.26f, 0.22f, 130f, 1f, 22f, 60f, 0.3f);
            Synth.Noise(b, random, 0.26f, 0.05f, 0.5f, 90f, 0.4f);
            clips[Sfx.Capture] = Finish("Capture", b, 0.8f);

            // Tower built: two bright chimes stacking up.
            b = Synth.Buffer(0.6f);
            Synth.Bell(b, 0f, 0.5f, E5, 0.7f, 7f);
            Synth.Bell(b, 0.12f, 0.48f, C6, 0.8f, 6f);
            clips[Sfx.Tower] = Finish("Tower", b, 0.6f);

            // Reaching the checkpoint: a rising call that asks a question.
            b = Synth.Buffer(1.0f);
            Synth.Tone(b, 0f, 0.3f, 110f, 0.7f, 10f, 70f, 0.3f);
            Synth.Bell(b, 0.02f, 0.5f, C5, 0.6f, 5f);
            Synth.Bell(b, 0.16f, 0.5f, E5, 0.6f, 5f);
            Synth.Bell(b, 0.30f, 0.7f, G5, 0.75f, 4f);
            clips[Sfx.Checkpoint] = Finish("Checkpoint", b, 0.7f);

            // Duel tie: the same note twice, unresolved.
            b = Synth.Buffer(0.5f);
            Synth.Bell(b, 0f, 0.25f, G5, 0.7f, 9f);
            Synth.Bell(b, 0.18f, 0.3f, G5, 0.7f, 8f);
            clips[Sfx.DuelTie] = Finish("DuelTie", b, 0.6f);

            // Duel won: a quick climb to a bright top note.
            b = Synth.Buffer(1.2f);
            float[] climb = { C5, E5, G5, C6, E6 };
            for (int i = 0; i < climb.Length; i++) Synth.Bell(b, i * 0.085f, 0.6f, climb[i], 0.6f, 5f);
            Synth.Bell(b, 0.46f, 0.7f, G6, 0.35f, 4f);
            clips[Sfx.DuelWin] = Finish("DuelWin", b, 0.75f);

            // Duel lost: a slow, duller fall.
            b = Synth.Buffer(1.0f);
            float[] fall = { E5, C5, A4, F4 };
            for (int i = 0; i < fall.Length; i++) Synth.Tone(b, i * 0.15f, 0.45f, fall[i], 0.7f, 6f, 0f, 0.5f, 0.15f, 0.01f);
            Synth.Tone(b, 0.6f, 0.35f, 90f, 0.8f, 12f, 55f);
            clips[Sfx.DuelLose] = Finish("DuelLose", b, 0.7f);

            // Not allowed: two soft low buzzes.
            b = Synth.Buffer(0.28f);
            Synth.Tone(b, 0f, 0.1f, 196f, 0.8f, 18f, 0f, 0.6f, 0.4f);
            Synth.Tone(b, 0.13f, 0.12f, 175f, 0.8f, 16f, 0f, 0.6f, 0.4f);
            clips[Sfx.Blocked] = Finish("Blocked", b, 0.5f);

            // Rolled a six: a short upward flick.
            b = Synth.Buffer(0.35f);
            Synth.Bell(b, 0f, 0.15f, G5, 0.6f, 16f);
            Synth.Bell(b, 0.07f, 0.26f, E6, 0.7f, 9f);
            clips[Sfx.SixAgain] = Finish("SixAgain", b, 0.55f);

            // Match won: a small fanfare over two chords.
            b = Synth.Buffer(2.6f);
            float[] fanfare = { C5, E5, G5, C6, G5, C6, E6, G6 };
            float[] times = { 0f, 0.14f, 0.28f, 0.42f, 0.70f, 0.84f, 0.98f, 1.12f };
            for (int i = 0; i < fanfare.Length; i++) Synth.Bell(b, times[i], 1.0f, fanfare[i], 0.5f, 3.2f);
            Synth.Tone(b, 0.42f, 1.4f, C5 * 0.5f, 0.35f, 2.2f, 0f, 0.3f);
            Synth.Tone(b, 1.12f, 1.4f, C5 * 0.5f, 0.4f, 1.8f, 0f, 0.3f);
            Synth.Tone(b, 1.12f, 1.4f, E5 * 0.5f, 0.3f, 1.8f);
            Synth.Tone(b, 1.12f, 1.4f, G5 * 0.5f, 0.3f, 1.8f);
            clips[Sfx.Victory] = Finish("Victory", b, 0.8f);

            // Special tiles.
            // Boost: a quick rising run.
            b = Synth.Buffer(0.4f);
            Synth.Bell(b, 0f, 0.2f, C5, 0.5f, 14f);
            Synth.Bell(b, 0.07f, 0.2f, E5, 0.5f, 14f);
            Synth.Bell(b, 0.14f, 0.26f, G5, 0.6f, 10f);
            clips[Sfx.TileBoost] = Finish("TileBoost", b, 0.6f);

            // Trap: a falling slide.
            b = Synth.Buffer(0.45f);
            Synth.Tone(b, 0f, 0.4f, 440f, 0.7f, 7f, 130f);
            clips[Sfx.TileTrap] = Finish("TileTrap", b, 0.6f);

            // Shield picked up: a bright, slightly long ring.
            b = Synth.Buffer(0.6f);
            Synth.Bell(b, 0f, 0.6f, E6, 0.5f, 5f);
            Synth.Bell(b, 0.03f, 0.55f, G6, 0.35f, 6f);
            clips[Sfx.TileShield] = Finish("TileShield", b, 0.55f);

            // Swap: two notes trading places.
            b = Synth.Buffer(0.5f);
            Synth.Bell(b, 0f, 0.2f, G5, 0.5f, 12f);
            Synth.Bell(b, 0.12f, 0.2f, C5, 0.5f, 12f);
            Synth.Bell(b, 0.24f, 0.26f, G5, 0.55f, 10f);
            clips[Sfx.TileSwap] = Finish("TileSwap", b, 0.6f);

            // Roll again: a cheerful double ping.
            b = Synth.Buffer(0.35f);
            Synth.Bell(b, 0f, 0.15f, C6, 0.55f, 16f);
            Synth.Bell(b, 0.1f, 0.25f, C6, 0.6f, 10f);
            clips[Sfx.TileBonus] = Finish("TileBonus", b, 0.55f);

            // A face-down tile turns over: a small questioning rise.
            b = Synth.Buffer(0.35f);
            Synth.Tone(b, 0f, 0.3f, 392f, 0.6f, 9f, 784f);
            clips[Sfx.TileReveal] = Finish("TileReveal", b, 0.5f);

            // A shield takes a hit: a dull knock with a short crack of noise.
            b = Synth.Buffer(0.4f);
            Synth.Tone(b, 0f, 0.3f, 220f, 0.8f, 12f, 110f);
            Synth.Noise(b, random, 0f, 0.08f, 0.7f, 60f, 0.3f, true);
            clips[Sfx.ShieldBreak] = Finish("ShieldBreak", b, 0.7f);

            return clips;
        }

        /// <summary>
        /// A calm, seamless bed: a slow chord whose notes swell in and out at different speeds, with a breath
        /// of wind. Every frequency and swell completes a whole number of cycles in the loop, so it joins itself
        /// without a click.
        /// </summary>
        public static AudioClip BuildAmbientLoop()
        {
            const int rate = 22050;
            const float length = 12f;
            int count = (int)(length * rate);
            var b = new float[count];

            float[] notes = { 110f, 164.81f, 220f, 246.94f, 329.63f, 440f };
            float[] levels = { 0.9f, 0.7f, 0.6f, 0.35f, 0.4f, 0.18f };
            int[] swells = { 1, 2, 3, 2, 3, 5 };
            var random = new System.Random(7);

            for (int n = 0; n < notes.Length; n++)
            {
                // Two slightly detuned voices per note, each snapped to a whole number of cycles per loop.
                for (int voice = 0; voice < 2; voice++)
                {
                    float f = Mathf.Round((notes[n] + (voice == 0 ? 0f : 0.35f)) * length) / length;
                    float phase = (float)random.NextDouble() * Mathf.PI * 2f;
                    float swellPhase = (float)random.NextDouble() * Mathf.PI * 2f;
                    float w = Mathf.PI * 2f * f / rate;
                    float sw = Mathf.PI * 2f * swells[n] / count;
                    for (int i = 0; i < count; i++)
                    {
                        float swell = 0.55f + 0.45f * Mathf.Sin(sw * i + swellPhase);
                        b[i] += Mathf.Sin(w * i + phase) * levels[n] * swell * 0.5f;
                    }
                }
            }

            // Wind: dull noise that rises and falls twice per loop, cross-faded over its own start to stay seamless.
            int overlap = rate / 2;
            var wind = new float[count + overlap];
            float low = 0f;
            for (int i = 0; i < wind.Length; i++)
            {
                low += 0.03f * ((float)(random.NextDouble() * 2.0 - 1.0) - low);
                wind[i] = low;
            }
            for (int i = 0; i < count; i++)
            {
                float value = wind[i];
                if (i < overlap)
                {
                    float k = i / (float)overlap;
                    value = wind[i] * k + wind[count + i] * (1f - k);
                }
                float gust = 0.5f + 0.5f * Mathf.Sin(Mathf.PI * 2f * 2f * i / count);
                b[i] += value * gust * 2.2f;
            }

            Synth.Normalize(b, 0.6f);
            return Synth.ToClip("Ambient", b, rate);
        }

        private static AudioClip Finish(string name, float[] buffer, float peak)
        {
            Synth.Normalize(buffer, peak);
            return Synth.ToClip(name, buffer);
        }
    }
}
