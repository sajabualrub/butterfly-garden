using System;
using System.Collections;
using ButterflyGarden.Game.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ButterflyGarden.Game.UI
{
    /// <summary>Owns the canvas, every screen and popup, toasts and gem fly animations.</summary>
    public sealed class UIManager : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public RectTransform SafeRoot { get; private set; }
        RectTransform _screens, _popups, _overlay;
        CanvasScaler _scaler;

        public MainMenuScreen Menu;
        public LevelSelectScreen Levels;
        public HudScreen Hud;
        public PauseScreen Pause;
        public SettingsScreen Settings;
        public CompleteScreen Complete;
        public DailyRewardScreen DailyReward;
        public AchievementsScreen Achievements;
        public CollectionScreen Collection;
        public ConfirmDialog Confirm;
        public TipPopup Tip;
        public LoadingOverlay Loading;
        public TransitionScreen Transition;

        public void Init(Camera cam)
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            var cgo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.layer = 5;
            cgo.transform.SetParent(transform, false);
            Canvas = cgo.GetComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            Canvas.worldCamera = cam;
            Canvas.planeDistance = 5f;
            Canvas.sortingOrder = 100;
            _scaler = cgo.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1080, 1920);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            UpdateScaler();

            SafeRoot = UIKit.Stretch(UIKit.Rect("SafeArea", cgo.transform));
            SafeRoot.gameObject.AddComponent<SafeArea>();
            _screens = UIKit.Stretch(UIKit.Rect("Screens", SafeRoot));
            _popups = UIKit.Stretch(UIKit.Rect("Popups", SafeRoot));
            _overlay = UIKit.Stretch(UIKit.Rect("Overlay", SafeRoot));

            Menu = Make<MainMenuScreen>("MainMenu", _screens);
            Levels = Make<LevelSelectScreen>("LevelSelect", _screens);
            Hud = Make<HudScreen>("Hud", _screens);
            Pause = Make<PauseScreen>("Pause", _popups);
            Settings = Make<SettingsScreen>("Settings", _popups);
            Complete = Make<CompleteScreen>("Complete", _popups);
            DailyReward = Make<DailyRewardScreen>("DailyReward", _popups);
            Achievements = Make<AchievementsScreen>("Achievements", _popups);
            Collection = Make<CollectionScreen>("Collection", _popups);
            Tip = Make<TipPopup>("Tip", _popups);
            Confirm = Make<ConfirmDialog>("Confirm", _popups);
            Loading = Make<LoadingOverlay>("Loading", _overlay);
            // The curtain sits outside the safe area so it covers the whole screen, notch included.
            Transition = TransitionScreen.Create(UIKit.Stretch(UIKit.Rect("TransitionLayer", Canvas.transform)));
            PrewarmFont();
        }

        /// <summary>
        /// Rasterizes the glyphs of the big display sizes during startup. Otherwise the first "Great!"
        /// or level banner forces the dynamic font atlas to rebuild mid-game, which stalls a frame.
        /// </summary>
        static void PrewarmFont()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!?+-.,:'() ";
            var f = UIKit.Font;
            foreach (int size in new[] { 110, 84, 76, 70, 58, 52, 50, 48, 46, 44, 42, 40, 38, 36, 34, 32, 30, 28, 26 })
            {
                f.RequestCharactersInTexture(chars, size, FontStyle.Bold);
                if (size <= 44) f.RequestCharactersInTexture(chars, size, FontStyle.Normal);
            }
        }

        T Make<T>(string name, Transform parent) where T : UIScreen
        {
            var rt = UIKit.Stretch(UIKit.Rect(name, parent));
            var s = rt.gameObject.AddComponent<T>();
            s.Init(this);
            return s;
        }

        void UpdateScaler()
        {
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            _scaler.matchWidthOrHeight = aspect < 0.62f ? 0f : 1f;
        }

        int _lastW, _lastH;
        void Update()
        {
            if (Screen.width != _lastW || Screen.height != _lastH)
            {
                _lastW = Screen.width; _lastH = Screen.height;
                UpdateScaler();
            }
        }

        public void ShowOnly(UIScreen screen)
        {
            foreach (var s in new UIScreen[] { Menu, Levels, Hud }) if (s != screen) s.Hide();
            screen.Show();
        }

        public void HidePopups()
        {
            foreach (var s in new UIScreen[] { Pause, Settings, Complete, DailyReward, Achievements, Collection, Tip, Confirm }) s.Hide();
        }

        public bool AnyPopupOpen => Pause.IsOpen || Settings.IsOpen || Complete.IsOpen || DailyReward.IsOpen || Achievements.IsOpen || Collection.IsOpen || Tip.IsOpen || Confirm.IsOpen;

        public void RefreshAll()
        {
            foreach (var s in new UIScreen[] { Menu, Levels, Hud, Collection, Achievements, DailyReward })
                if (s.IsOpen) s.Refresh();
        }

        // -------------------------------------------------------------- toasts & gems

        public void Toast(string message, Color? color = null, float duration = 2.2f)
        {
            StartCoroutine(ToastRoutine(message, color ?? new Color(0.25f, 0.2f, 0.3f, 0.92f), duration));
        }

        int _toastCount;
        IEnumerator ToastRoutine(string message, Color color, float duration)
        {
            int slot = _toastCount++;
            var bg = UIKit.Image(_overlay, "ui_round", color, "Toast");
            UIKit.Place(bg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 400 + slot * 130), new Vector2(900, 110));
            var t = UIKit.Label(bg.transform, message, 40, Color.white);
            UIKit.Stretch(t.rectTransform, 30, 6, 30, 6);
            var g = bg.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            g.alpha = 0;
            yield return Tween.Run(0.25f, k => { g.alpha = k; bg.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, k); }, Ease.OutBack, true);
            yield return new WaitForSecondsRealtime(duration);
            yield return Tween.Run(0.3f, k => g.alpha = 1 - k, Ease.Linear, true);
            Destroy(bg.gameObject);
            _toastCount = Mathf.Max(0, _toastCount - 1);
        }

        /// <summary>Gems fly from a world or screen position into a gem counter.</summary>
        public void FlyGems(Vector3 fromWorld, int amount, GemCounter target, Action onArrive)
        {
            StartCoroutine(FlyGemsRoutine(fromWorld, amount, target, onArrive));
        }

        IEnumerator FlyGemsRoutine(Vector3 fromWorld, int amount, GemCounter target, Action onArrive)
        {
            var cam = Canvas.worldCamera;
            Vector2 screen = cam.WorldToScreenPoint(fromWorld);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_overlay, screen, cam, out var startLocal);
            Vector2 targetLocal = startLocal + new Vector2(300, 600);
            if (target != null && target.Icon != null)
            {
                Vector2 ts = RectTransformUtility.WorldToScreenPoint(cam, target.Icon.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_overlay, ts, cam, out targetLocal);
            }
            int count = Mathf.Clamp(amount / 5, 3, 12);
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(OneGem(startLocal, targetLocal, i == count - 1 ? onArrive : null, i));
                yield return new WaitForSecondsRealtime(0.05f);
            }
        }

        IEnumerator OneGem(Vector2 from, Vector2 to, Action onArrive, int i)
        {
            var g = UIKit.Image(_overlay, "gem", Color.white, "FlyGem");
            g.rectTransform.anchorMin = g.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            g.rectTransform.sizeDelta = new Vector2(80, 80);
            Vector2 scatter = from + UnityEngine.Random.insideUnitCircle * 120f;
            yield return Tween.Run(0.25f, t => g.rectTransform.anchoredPosition = Vector2.Lerp(from, scatter, t), Ease.OutCubic, true);
            Vector2 ctrl = (scatter + to) / 2 + new Vector2(-200, 150);
            yield return Tween.Run(0.5f + i * 0.02f, t =>
            {
                Vector2 a = Vector2.Lerp(scatter, ctrl, t), b = Vector2.Lerp(ctrl, to, t);
                g.rectTransform.anchoredPosition = Vector2.Lerp(a, b, t);
                g.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.7f, t);
            }, Ease.InCubic, true);
            Destroy(g.gameObject);
            // Each arriving gem ticks a little higher.
            UIKit.SoundPitched?.Invoke(Sfx.Gem, 1f + Mathf.Min(i, 12) * 0.06f);
            Haptics.Tick();
            onArrive?.Invoke();
        }

        /// <summary>Big celebratory word ("Nice!", "Great!") that pops in above the garden and floats away.</summary>
        public void Praise(string text, Color color)
        {
            StartCoroutine(PraiseRoutine(text, color));
        }

        IEnumerator PraiseRoutine(string text, Color color)
        {
            var t = UIKit.Label(_overlay, text, 110, color, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.25f, 0.1f, 0.3f, 0.9f);
            o.effectDistance = new Vector2(6, -6);
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.3f);
            sh.effectDistance = new Vector2(0, -12);
            var rt = t.rectTransform;
            UIKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0, 520), new Vector2(1000, 160));
            rt.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-6f, 6f));
            yield return Tween.Run(0.35f, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, k), Ease.OutBack, true);
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Tween.Run(0.45f, k =>
            {
                rt.anchoredPosition = new Vector2(0, 520 + 90 * k);
                var c = t.color; c.a = 1f - k; t.color = c;
                o.effectColor = new Color(0.25f, 0.1f, 0.3f, 0.9f * (1f - k));
            }, Ease.InCubic, true);
            Destroy(t.gameObject);
        }
    }

    /// <summary>Keeps UI inside the device safe area (notches, rounded corners).</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        /// <summary>Editor testing only: simulated insets in pixels (left, bottom, right, top), e.g. a notch.</summary>
        public static Vector4 DebugInsets;
        Rect _last;
        void Update()
        {
            var sa = Screen.safeArea;
            if (DebugInsets != Vector4.zero)
                sa = new Rect(DebugInsets.x, DebugInsets.y, Screen.width - DebugInsets.x - DebugInsets.z, Screen.height - DebugInsets.y - DebugInsets.w);
            if (sa == _last || Screen.width == 0) return;
            _last = sa;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
