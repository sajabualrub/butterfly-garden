using System.IO;
using ButterflyGarden.Core;
using ButterflyGarden.Game.UI;
using UnityEngine;

namespace ButterflyGarden.Game
{
    /// <summary>
    /// Composition root: creates the persistent services, the 2D scene (camera, backdrop, board)
    /// and the UI. Lives on a single GameObject in the scene.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameRoot : MonoBehaviour
    {
        public static GameRoot I { get; private set; }
        /// <summary>Tests point this at a temporary file so they never touch the player's real save.</summary>
        public static string SavePathOverride;
        public static string SavePath => SavePathOverride ?? Path.Combine(Application.persistentDataPath, "butterfly_garden_save.json");

        public EconomyConfig Config { get; private set; }
        public SaveSystem Save { get; private set; }
        public Wallet Wallet { get; private set; }
        public BoosterService Boosters { get; private set; }
        public CosmeticService Cosmetics { get; private set; }
        public AchievementTracker Achievements { get; private set; }
        public ProgressService Progress { get; private set; }
        public DailyRewardScheduler Daily { get; private set; }
        public DailyChallengeService DailyChallenge { get; private set; }
        public LevelProvider Levels { get; private set; }
        public IClock Clock { get; private set; }

        public Camera Cam { get; private set; }
        public BackgroundView Background { get; private set; }
        public BoardView Board { get; private set; }
        public UIManager Ui { get; private set; }
        public AudioManager Audio { get; private set; }
        public GameController Game { get; private set; }
        public CameraFeel Feel { get; private set; }
        public FxPool Fx { get; private set; }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60;
#if UNITY_EDITOR
            Application.runInBackground = true;   // lets automated play tests run while the editor is unfocused
#endif
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            var cfgAsset = Resources.Load<TextAsset>("Config/economy");
            Config = EconomyConfig.FromJson(cfgAsset != null ? cfgAsset.text : null);
            Clock = new SystemClock();
            Save = new SaveSystem(new FileStorage(SavePath));
            Wallet = new Wallet(Save, Config);
            Boosters = new BoosterService(Save, Wallet, Config);
            Cosmetics = new CosmeticService(Save, Wallet);
            Achievements = new AchievementTracker(Save, Wallet);
            Progress = new ProgressService(Save, Wallet, Config, Achievements);
            Levels = new LevelProvider();
            Daily = new DailyRewardScheduler(Save, Wallet, Boosters, Cosmetics, Config, Clock);
            DailyChallenge = new DailyChallengeService(Save, Wallet, Config, Levels, Clock);
            Boosters.GrantStarterPack();

            Cam = Camera.main;
            if (Cam == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera));
                camGo.tag = "MainCamera";
                Cam = camGo.GetComponent<Camera>();
            }
            Cam.orthographic = true;
            Cam.orthographicSize = 6f;
            Cam.transform.position = new Vector3(0, 0, -10);
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.75f, 0.88f, 0.95f);

            Background = new GameObject("Background").AddComponent<BackgroundView>();
            Background.transform.SetParent(transform, false);
            Background.Init(Cam);

            Feel = Cam.gameObject.GetComponent<CameraFeel>();
            if (Feel == null) Feel = Cam.gameObject.AddComponent<CameraFeel>();
            Feel.Init(Cam);
            Fx = new GameObject("Effects").AddComponent<FxPool>();
            Fx.transform.SetParent(transform, false);
            Fx.Prewarm();
            gameObject.AddComponent<FrameStats>();

            Board = new GameObject("Board").AddComponent<BoardView>();
            Board.transform.SetParent(transform, false);
            Board.Fx = Fx;
            Board.Feel = Feel;

            Audio = new GameObject("Audio").AddComponent<AudioManager>();
            Audio.transform.SetParent(transform, false);
            var st = Save.Data.settings;
            Audio.Init(st.music, st.sfx);
            UIKit.ClickSound = s => Audio.Play(s);
            UIKit.SoundPitched = (s, pitch) => Audio.Play(s, pitch);
            Board.Sound += (s, pitch) => Audio.Play(s, pitch);

            Ui = new GameObject("UI").AddComponent<UIManager>();
            Ui.transform.SetParent(transform, false);
            Ui.Init(Cam);

            Game = gameObject.AddComponent<GameController>();
            Achievements.Unlocked += a => Ui.Toast("Award earned: " + a.title + "  +" + a.gems + " gems", Theme.Gold);
            ApplySettings();
        }

        void Start()
        {
            Game.ShowMenu();
            // Only offer the gift if the player is still on the main menu (not already loading a level).
            if (Daily.CanClaim()) StartCoroutine(Tween.Delay(0.8f, () =>
            {
                if (!Ui.AnyPopupOpen && Ui.Menu.IsOpen && Game.State == GameController.Mode.Menu) Ui.DailyReward.Show();
            }));
        }

        public void ApplySettings()
        {
            var s = Save.Data.settings;
            Audio.SetVolumes(s.music, s.sfx);
            Background.ReducedMotion = s.reducedMotion;
            Board.ReducedMotion = s.reducedMotion;
            Feel.Reduced = s.reducedMotion;
            Fx.Reduced = s.reducedMotion;
            ButterflyView.ReducedMotion = s.reducedMotion;
            Haptics.Enabled = s.haptics;
        }

        public void ResetProgress()
        {
            Save.ResetAll();
            Boosters.GrantStarterPack();
            ApplySettings();
            Ui.HidePopups();
            Game.ShowMenu();
            Ui.Toast("Progress reset. A fresh garden awaits!");
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Save != null) Save.Save();
        }
    }
}
