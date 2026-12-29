using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Short vibrations that follow the sounds. Android only for now: iPhone needs a small native add-on,
    /// planned with the iOS build. Does nothing in the editor or when switched off in Settings.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaClass _effect;
        private static bool _ready;
        private static int _sdk;

        private static bool Prepare()
        {
            if (_ready) return _vibrator != null;
            _ready = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = version.GetStatic<int>("SDK_INT");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                if (_vibrator != null && !_vibrator.Call<bool>("hasVibrator")) _vibrator = null;
                if (_vibrator != null && _sdk >= 26) _effect = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch (System.Exception) { _vibrator = null; }
            return _vibrator != null;
        }
#endif

        /// <summary>One pulse. Strength is 1 (barely there) to 255 (strongest).</summary>
        public static void Pulse(int milliseconds, int strength)
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Prepare()) return;
            try
            {
                if (_effect != null)
                {
                    using (var effect = _effect.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, Mathf.Clamp(strength, 1, 255)))
                    {
                        _vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    _vibrator.Call("vibrate", (long)milliseconds);
                }
            }
            catch (System.Exception) { }
#endif
        }

        /// <summary>Several pulses: alternating wait and buzz lengths in milliseconds, starting with a wait.</summary>
        public static void Pattern(long[] timings, int[] strengths)
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Prepare()) return;
            try
            {
                if (_effect != null)
                {
                    using (var effect = _effect.CallStatic<AndroidJavaObject>("createWaveform", timings, strengths, -1))
                    {
                        _vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    _vibrator.Call("vibrate", timings, -1);
                }
            }
            catch (System.Exception) { }
#endif
        }

        /// <summary>The vibration that goes with a sound effect.</summary>
        public static void For(Sfx sound)
        {
            if (!Enabled) return;
            switch (sound)
            {
                case Sfx.Tap: Pulse(10, 60); break;
                case Sfx.Step: Pulse(8, 45); break;
                case Sfx.Deploy: Pulse(18, 110); break;
                case Sfx.DiceShake: Pattern(new long[] { 0, 12, 50, 12, 60, 12, 45, 12, 70, 12 }, new[] { 0, 70, 0, 90, 0, 70, 0, 100, 0, 80 }); break;
                case Sfx.DiceLand: Pulse(28, 170); break;
                case Sfx.Capture: Pulse(60, 255); break;
                case Sfx.ShieldBreak: Pulse(50, 230); break;
                case Sfx.Tower: Pulse(30, 150); break;
                case Sfx.Checkpoint: Pattern(new long[] { 0, 25, 80, 40 }, new[] { 0, 120, 0, 200 }); break;
                case Sfx.DuelTie: Pattern(new long[] { 0, 15, 60, 15 }, new[] { 0, 110, 0, 110 }); break;
                case Sfx.DuelWin: Pattern(new long[] { 0, 20, 70, 20, 70, 45 }, new[] { 0, 130, 0, 170, 0, 230 }); break;
                case Sfx.DuelLose: Pulse(90, 200); break;
                case Sfx.Blocked: Pattern(new long[] { 0, 14, 50, 14 }, new[] { 0, 90, 0, 90 }); break;
                case Sfx.SixAgain: Pattern(new long[] { 0, 14, 45, 22 }, new[] { 0, 120, 0, 180 }); break;
                case Sfx.Victory: Pattern(new long[] { 0, 30, 90, 30, 90, 30, 120, 120 }, new[] { 0, 150, 0, 180, 0, 210, 0, 255 }); break;
                case Sfx.TileBoost: Pattern(new long[] { 0, 12, 40, 18, 40, 26 }, new[] { 0, 100, 0, 160, 0, 220 }); break;
                case Sfx.TileTrap: Pattern(new long[] { 0, 26, 40, 18, 40, 12 }, new[] { 0, 220, 0, 160, 0, 100 }); break;
                case Sfx.TileShield: Pulse(40, 140); break;
                case Sfx.TileSwap: Pattern(new long[] { 0, 20, 90, 20 }, new[] { 0, 180, 0, 180 }); break;
                case Sfx.TileBonus: Pattern(new long[] { 0, 14, 45, 14 }, new[] { 0, 150, 0, 150 }); break;
                case Sfx.TileReveal: Pulse(20, 100); break;
            }
        }

        // Never called. Its only job is to make Unity add the VIBRATE permission to the Android manifest.
        private static void KeepVibratePermission()
        {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }
}
