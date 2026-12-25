using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

namespace ButterflyGarden.Game
{
    /// <summary>Samples frame time, managed allocation rate and memory for a while, then logs a summary.</summary>
    public sealed class PerfProbe : MonoBehaviour
    {
        public int Frames = 300;
        public string Report { get; private set; }
        public bool Done { get; private set; }
        public static PerfProbe Last;

        int _n;
        float _sum, _max;
        long _allocStart, _allocPeak;
        int _gcStart;
        long _monoStart;

        void Start()
        {
            Last = this;
            _gcStart = System.GC.CollectionCount(0);
            _monoStart = Profiler.GetMonoUsedSizeLong();
            _allocStart = System.GC.GetTotalMemory(false);
        }

        void Update()
        {
            if (Done) return;
            float ms = Time.unscaledDeltaTime * 1000f;
            if (_n > 5) { _sum += ms; _max = Mathf.Max(_max, ms); }
            _allocPeak = System.Math.Max(_allocPeak, System.GC.GetTotalMemory(false));
            if (++_n < Frames) return;

            long texBytes = 0; int texCount = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
            {
                if (t.hideFlags != HideFlags.None && t.hideFlags != HideFlags.DontUnloadUnusedAsset) continue;
                texBytes += Profiler.GetRuntimeMemorySizeLong(t);
                texCount++;
            }
            var sb = new StringBuilder();
            sb.AppendLine($"frames sampled: {_n - 6}, avg {_sum / (_n - 6):0.00} ms, worst {_max:0.0} ms");
            sb.AppendLine($"GC gen0 collections during sample: {System.GC.CollectionCount(0) - _gcStart}");
            sb.AppendLine($"managed heap grew {(System.GC.GetTotalMemory(false) - _allocStart) / 1024f:0} KB over the sample (~{(System.GC.GetTotalMemory(false) - _allocStart) / (float)(_n) :0} B/frame)");
            sb.AppendLine($"mono used: {Profiler.GetMonoUsedSizeLong() / (1024f * 1024f):0.0} MB, total allocated: {Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f):0.0} MB");
            sb.AppendLine($"textures loaded: {texCount}, {texBytes / (1024f * 1024f):0.0} MB");
            sb.AppendLine($"sprite renderers: {FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length}");
            Report = sb.ToString();
            Debug.Log("[PerfProbe]\n" + Report);
            Done = true;
        }
    }
}
