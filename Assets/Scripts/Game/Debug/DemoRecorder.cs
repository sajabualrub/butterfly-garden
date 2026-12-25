#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Text;
using ButterflyGarden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ButterflyGarden.Game
{
    /// <summary>
    /// Editor-only: records a scripted showcase of the real game as a JPG frame sequence at a fixed
    /// 30 fps (Time.captureFramerate), for making promo videos. Started by the "bg_record_active"
    /// flag file that DemoRecordTrigger writes before entering play mode. Uses a temporary save.
    /// Frames go to "Recordings/frames"; event markers to "Recordings/marks.txt".
    /// </summary>
    public sealed class DemoRecorder : MonoBehaviour
    {
        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        public static string ActiveFlag => Path.Combine(ProjectRoot, "Temp", "bg_record_active");
        public static string DoneFlag => Path.Combine(ProjectRoot, "Recordings", "done.txt");

        string _dir;
        int _frame;
        bool _recording;
        readonly StringBuilder _marks = new StringBuilder();
        GameRoot R => GameRoot.I;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!File.Exists(ActiveFlag)) return;
            File.Delete(ActiveFlag);
            string save = Path.Combine(Application.temporaryCachePath, "bg_demo_save.json");
            foreach (var p in new[] { save, save + ".bak", save + ".tmp" }) if (File.Exists(p)) File.Delete(p);
            GameRoot.SavePathOverride = save;
            var go = new GameObject("DemoRecorder");
            DontDestroyOnLoad(go);
            go.AddComponent<DemoRecorder>();
        }

        void Start()
        {
            _dir = Path.Combine(ProjectRoot, "Recordings", "frames");
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            if (File.Exists(DoneFlag)) File.Delete(DoneFlag);
            Time.captureFramerate = 30;
            StartCoroutine(Capture());
            StartCoroutine(Showcase());
        }

        IEnumerator Capture()
        {
            var eof = new WaitForEndOfFrame();
            while (true)
            {
                yield return eof;
                if (!_recording) continue;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(_dir, _frame.ToString("D5") + ".jpg"), tex.EncodeToJPG(90));
                Destroy(tex);
                _frame++;
            }
        }

        void Mark(string name) => _marks.AppendLine(_frame + " " + name);

        static IEnumerator Wait(float seconds) { yield return new WaitForSeconds(seconds); }

        IEnumerator Until(System.Func<bool> condition, float timeout = 20f)
        {
            float t = 0;
            while (!condition() && t < timeout) { t += Time.deltaTime; yield return null; }
        }

        static void Press(string path)
        {
            var go = GameObject.Find(path);
            if (go != null) go.GetComponent<Button>().onClick.Invoke();
        }

        bool Playing => R.Game.State == GameController.Mode.Playing && !R.Ui.Transition.Busy && !R.Ui.AnyPopupOpen;

        IEnumerator Move()
        {
            var s = R.Game.Session;
            var h = s.FindSafeMove();
            if (!h.available) yield break;
            Mark("move");
            R.Game.HandleTap(R.Board.CellWorld(s.Board.BCell[h.butterfly]));
            yield return Until(() => R.Game.State != GameController.Mode.Animating, 10f);
            yield return Wait(0.35f);
        }

        IEnumerator Showcase()
        {
            yield return null;
            // A believable mid-game state, without tutorial popups.
            R.Save.Data.settings.tips = false;
            R.Save.Data.progress.highestCompleted = 14;
            R.Wallet.TryGrant("demo:gems", 360, "demo");
            R.Save.Save();
            yield return Wait(1.0f);
            R.Ui.HidePopups();
            R.Game.ShowMenu();
            yield return Wait(0.3f);

            _recording = true;
            Mark("menu");
            yield return Wait(3.0f);

            Mark("play");
            Press("Canvas/SafeArea/Screens/MainMenu/Button");
            yield return Until(() => Playing);
            Mark("level");
            yield return Wait(1.0f);

            // Play the garden: a few clean moves, one bump, then finish it.
            int n = 0;
            while (R.Game.Session != null && !R.Game.Session.IsComplete && n < 40)
            {
                if (n == 2)
                {
                    var s = R.Game.Session;
                    for (int i = 0; i < s.Board.ButterflyCount; i++)
                    {
                        if (!s.State.IsWaiting(i) || s.Preview(i).Legal) continue;
                        Mark("blocked");
                        R.Game.HandleTap(R.Board.CellWorld(s.Board.BCell[i]));
                        yield return Until(() => R.Game.State != GameController.Mode.Animating, 10f);
                        yield return Wait(0.5f);
                        break;
                    }
                }
                yield return Until(() => Playing, 10f);
                yield return Move();
                n++;
            }
            Mark("complete");
            yield return Until(() => R.Ui.Complete.IsOpen, 15f);
            yield return Wait(3.2f);

            Mark("next");
            Press("Canvas/SafeArea/Popups/Complete/CardHolder/PanelShadow/Panel/Content/Button");
            yield return Until(() => Playing);
            Mark("level2");
            yield return Wait(0.8f);
            yield return Move();
            Mark("hint");
            R.Game.UseHint();
            yield return Wait(2.2f);
            for (int i = 0; i < 3 && R.Game.Session != null && !R.Game.Session.IsComplete; i++) yield return Move();
            yield return Wait(0.6f);

            Mark("collection");
            R.Game.ShowMenu();
            yield return Until(() => !R.Ui.Transition.Busy, 10f);
            R.Ui.Collection.Show();
            yield return Wait(2.6f);
            R.Ui.Collection.Hide();
            Mark("daily");
            R.Ui.DailyReward.Show();
            yield return Wait(2.6f);
            Mark("end");
            _recording = false;

            Time.captureFramerate = 0;
            File.WriteAllText(Path.Combine(ProjectRoot, "Recordings", "marks.txt"), _marks.ToString());
            File.WriteAllText(DoneFlag, _frame + " frames");
            UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif
