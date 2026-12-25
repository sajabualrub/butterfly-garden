using UnityEngine;

namespace ButterflyGarden.Game
{
    /// <summary>
    /// Writes one short frame-time summary line to the log every 10 seconds (visible with
    /// "adb logcat -s Unity"). Lets real-device performance be checked without a profiler.
    /// </summary>
    public sealed class FrameStats : MonoBehaviour
    {
        const float Window = 10f;
        float _start, _sum, _worst;
        int _frames, _slow;

        /// <summary>Label of the last notable game step, reported if the next frame is very slow.</summary>
        public static string LastMark = "startup";
        public static void Mark(string what) => LastMark = what;

        void OnEnable() { _start = Time.unscaledTime; }

        void Update()
        {
            float ms = Time.unscaledDeltaTime * 1000f;
            if (ms > 200f && Time.frameCount > 10) Debug.Log($"[FrameStats] slow frame {ms:0} ms after '{LastMark}'");
            _frames++;
            _sum += ms;
            if (ms > _worst) _worst = ms;
            if (ms > 34f) _slow++;
            if (Time.unscaledTime - _start < Window) return;
            Debug.Log($"[FrameStats] avg {_sum / _frames:0.0} ms ({_frames / Window:0} fps), worst {_worst:0} ms, frames over 34 ms: {_slow}");
            _start = Time.unscaledTime; _sum = 0; _worst = 0; _frames = 0; _slow = 0;
        }
    }
}
