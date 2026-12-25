using System;
using UnityEngine;

namespace ButterflyGarden.Game
{
    /// <summary>
    /// Short, gentle vibrations for key moments (landing, bloom, blocked, win). Android only; uses
    /// VibrationEffect amplitudes where supported. Off when the player disables vibration.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;
        static float _lastTime = -1f;

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static AndroidJavaClass _effect;
        static int _sdk;
        static bool _init, _ok;

        static void Init()
        {
            if (_init) return;
            _init = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = version.GetStatic<int>("SDK_INT");
                var activity = UnityEngine.Android.AndroidApplication.currentActivity;
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                _ok = _vibrator != null && _vibrator.Call<bool>("hasVibrator");
                if (_sdk >= 26) _effect = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Haptics unavailable: " + e.Message);
                _ok = false;
            }
        }

        static void Vibrate(long ms, int amplitude)
        {
            Init();
            if (!_ok) return;
            try
            {
                if (_effect != null)
                {
                    using (var eff = _effect.CallStatic<AndroidJavaObject>("createOneShot", ms, Mathf.Clamp(amplitude, 1, 255)))
                        _vibrator.Call("vibrate", eff);
                }
                else _vibrator.Call("vibrate", ms);
            }
            catch (Exception) { _ok = false; }
        }
#else
        static void Vibrate(long ms, int amplitude) { }
#endif

        static void Pulse(long ms, int amplitude, float minGap = 0.05f)
        {
            if (!Enabled) return;
            // Never stack vibrations faster than the motor can render them.
            if (Time.unscaledTime - _lastTime < minGap) return;
            _lastTime = Time.unscaledTime;
            Vibrate(ms, amplitude);
        }

        public static void Tick() => Pulse(8, 40, 0.03f);
        public static void Light() => Pulse(14, 70);
        public static void Medium() => Pulse(26, 140);
        public static void Heavy() => Pulse(55, 230, 0.1f);
        public static void Blocked() => Pulse(30, 110);
    }
}
