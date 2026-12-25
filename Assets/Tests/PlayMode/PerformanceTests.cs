using System.Collections;
using System.IO;
using ButterflyGarden.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ButterflyGarden.Tests
{
    /// <summary>Frame time, allocation and memory sampling while the game plays a large late-game garden.</summary>
    public class PerformanceTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator LateGameGardenRunsSmoothly()
        {
            string path = Path.Combine(Application.temporaryCachePath, "bg_perf_save.json");
            if (GameRoot.I != null) { Object.Destroy(GameRoot.I.gameObject); yield return null; yield return new WaitForSecondsRealtime(0.5f); }
            foreach (var p in new[] { path, path + ".bak" }) if (File.Exists(p)) File.Delete(p);
            GameRoot.SavePathOverride = path;
            SceneManager.LoadScene("SampleScene");
            yield return null; yield return null;
            var R = GameRoot.I;
            R.Save.Data.progress.highestCompleted = 199;
            foreach (var t in new[] { "tip:vine", "tip:capacity3", "tip:boosters", "tip:wrongflower" }) R.Progress.MarkTip(t);
            R.Ui.HidePopups();

            var ap = new GameObject("AutoPlayer").AddComponent<AutoPlayer>();
            ap.Levels = 2;
            ap.ExerciseBoosters = false;
            // Measure gameplay only: start sampling once the first garden is on screen and playable.
            float w0 = 0;
            while ((R.Game.State != GameController.Mode.Playing || R.Game.Session == null) && w0 < 60f) { w0 += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(0.5f);
            var probe = new GameObject("Probe").AddComponent<PerfProbe>();
            probe.Frames = 600;
            float waited = 0;
            while ((!probe.Done || !ap.Done) && waited < 240f) { waited += Time.unscaledDeltaTime; yield return null; }
            Debug.Log("Perf (editor, desktop CPU):\n" + probe.Report + "\n" + ap.Log);
            File.WriteAllText("Docs/perf_report.txt", "Editor play-mode sample while auto-playing levels 200-201 (desktop CPU; not a phone):\n" + probe.Report + "\n" + ap.Log);
            Assert.IsTrue(probe.Done);
            Assert.AreEqual(0, ap.Failures, ap.Log.ToString());
            GameRoot.SavePathOverride = null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator IdleBoardDoesNotAllocateEveryFrame()
        {
            string path = Path.Combine(Application.temporaryCachePath, "bg_perf_save2.json");
            if (GameRoot.I != null) { Object.Destroy(GameRoot.I.gameObject); yield return null; yield return new WaitForSecondsRealtime(0.5f); }
            foreach (var p in new[] { path, path + ".bak" }) if (File.Exists(p)) File.Delete(p);
            GameRoot.SavePathOverride = path;
            SceneManager.LoadScene("SampleScene");
            yield return null; yield return null;
            var R = GameRoot.I;
            R.Save.Data.progress.highestCompleted = 199;
            foreach (var t in new[] { "tip:vine", "tip:capacity3", "tip:boosters" }) R.Progress.MarkTip(t);
            R.Ui.HidePopups();
            R.Game.PlayLevel(200);
            float w = 0;
            while (R.Game.State != GameController.Mode.Playing && w < 30f) { w += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(1.5f);   // let intro animations finish

            // The editor itself allocates every frame, so measure only the game's own per-frame code:
            // bind every Update/LateUpdate of game components to delegates and run them many times.
            var calls = new System.Collections.Generic.List<System.Action>();
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                var type = mb.GetType();
                if (type.Namespace == null || !type.Namespace.StartsWith("ButterflyGarden.Game") || type == typeof(AutoPlayer) || type == typeof(PerfProbe)) continue;
                foreach (var name in new[] { "Update", "LateUpdate" })
                {
                    var m = type.GetMethod(name, flags, null, System.Type.EmptyTypes, null);
                    if (m != null) calls.Add((System.Action)System.Delegate.CreateDelegate(typeof(System.Action), mb, m));
                }
            }
            foreach (var c in calls) c();   // warm up
            const int Iterations = 300;
            long before = System.GC.GetTotalMemory(false);
            for (int i = 0; i < Iterations; i++) foreach (var c in calls) c();
            long after = System.GC.GetTotalMemory(false);
            float perFrame = (after - before) / (float)Iterations;
            string msg = $"Idle board (level 200): {calls.Count} per-frame methods, managed allocation {perFrame:0} bytes per simulated frame";
            Debug.Log(msg);
            File.AppendAllText("Docs/perf_report.txt", "\n" + msg + "\n");
            GameRoot.SavePathOverride = null;
            Assert.Less(perFrame, 64f, msg);
            yield return null;
        }
    }
}
