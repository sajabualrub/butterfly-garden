using System;
using System.Collections;
using ButterflyGarden.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace ButterflyGarden.Game.UI
{
    /// <summary>
    /// Quick "garden curtain" between screens: a leafy green panel with a scalloped edge sweeps in
    /// (~0.2 s), the next garden is built behind it, then it sweeps away (~0.28 s). A flapping
    /// butterfly and the level name ride on the curtain; a status line appears only if loading is slow.
    /// </summary>
    public sealed class TransitionScreen : MonoBehaviour
    {
        const float CoverTime = 0.2f, RevealTime = 0.28f;
        RectTransform _root, _curtain, _butterfly;
        Image _blocker;
        Text _title, _status;
        bool _revealRequested;
        public bool Busy { get; private set; }

        public static TransitionScreen Create(RectTransform parent)
        {
            var rt = UIKit.Stretch(UIKit.Rect("Transition", parent));
            var t = rt.gameObject.AddComponent<TransitionScreen>();
            t.Build(rt);
            return t;
        }

        void Build(RectTransform rt)
        {
            _root = rt;
            _blocker = UIKit.Image(rt, "ui_white", new Color(0, 0, 0, 0f), "Blocker");
            UIKit.Stretch(_blocker.rectTransform, -300, -300, -300, -300);

            _curtain = UIKit.Rect("Curtain", rt);
            _curtain.anchorMin = new Vector2(0, 0); _curtain.anchorMax = new Vector2(1, 1);
            _curtain.offsetMin = new Vector2(0, -300); _curtain.offsetMax = new Vector2(0, 300);

            Color green = Pal.Hex("#6dbd5d"), deep = Pal.Hex("#4f9a49");
            var fill = UIKit.Image(_curtain, "ui_white", green, "Fill");
            UIKit.Stretch(fill.rectTransform);
            // Mowing stripes like the lawn, for texture without noise.
            for (int i = 0; i < 14; i++)
            {
                var s = UIKit.Image(_curtain, "ui_white", Pal.Hex("#66b556"), "Stripe");
                s.rectTransform.anchorMin = new Vector2(0, i / 14f);
                s.rectTransform.anchorMax = new Vector2(1, i / 14f + 0.5f / 14f);
                s.rectTransform.offsetMin = s.rectTransform.offsetMax = Vector2.zero;
            }
            foreach (int side in new[] { -1, 1 })
            {
                var edge = UIKit.Image(_curtain, "ui_scallop", side < 0 ? deep : green, side < 0 ? "EdgeLeft" : "EdgeRight");
                edge.type = Image.Type.Tiled;
                var e = edge.rectTransform;
                e.anchorMin = new Vector2(side < 0 ? 0 : 1, 0);
                e.anchorMax = new Vector2(side < 0 ? 0 : 1, 1);
                e.pivot = new Vector2(0, 0.5f);
                e.sizeDelta = new Vector2(64, 0);
                e.anchoredPosition = Vector2.zero;
                e.localScale = new Vector3(side, 1, 1);
            }
            // A few garden flowers sprinkled on the curtain.
            float[][] spots = { new[] { 0.16f, 0.78f }, new[] { 0.82f, 0.7f }, new[] { 0.24f, 0.24f }, new[] { 0.78f, 0.3f }, new[] { 0.5f, 0.86f }, new[] { 0.5f, 0.14f } };
            for (int i = 0; i < spots.Length; i++)
            {
                var f = UIKit.Image(_curtain, "bg_flower_small", new Color(1, 1, 1, 0.85f), "Flower");
                f.rectTransform.anchorMin = f.rectTransform.anchorMax = new Vector2(spots[i][0], spots[i][1]);
                f.rectTransform.sizeDelta = Vector2.one * (70 + (i % 3) * 18);
                f.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 37f);
            }

            var center = UIKit.Rect("Center", _curtain);
            UIKit.Place(center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 600));
            var glow = UIKit.Image(center, "ui_glow", new Color(1f, 1f, 0.85f, 0.35f), "Glow");
            UIKit.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(560, 560));
            _butterfly = UIArt.Butterfly(center, 0, 0, 230);
            UIKit.Place(_butterfly, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(230, 230));
            _title = UIKit.Label(center, "", 92, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            var o = _title.gameObject.AddComponent<Outline>();
            o.effectColor = Pal.Hex("#2b6431"); o.effectDistance = new Vector2(5, -5);
            UIKit.Place(_title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(900, 130));
            _status = UIKit.Label(center, "Growing your garden...", 40, new Color(1, 1, 1, 0.9f), TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Place(_status.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(900, 60));

            _root.gameObject.SetActive(false);
        }

        float Width => Mathf.Max(800f, _root.rect.width);

        void SetX(float x) => _curtain.anchoredPosition = new Vector2(x, 0);

        /// <summary>
        /// Sweeps the curtain in, runs <paramref name="whileCovered"/>, then waits for
        /// <see cref="RequestReveal"/> before sweeping out.
        /// </summary>
        public void Run(string title, Action whileCovered)
        {
            if (Busy) return;
            Busy = true;
            SetX(Width + 140f);              // start off-screen so the first frame never flashes
            _root.gameObject.SetActive(true); // coroutines need an active object
            StartCoroutine(RunRoutine(title, whileCovered));
        }

        public void RequestReveal() => _revealRequested = true;

        IEnumerator RunRoutine(string title, Action whileCovered)
        {
            Busy = true;
            _revealRequested = false;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            _blocker.raycastTarget = true;
            _title.text = title;
            _status.gameObject.SetActive(false);
            float w = Width + 140f;
            UIKit.SoundPitched?.Invoke(Sfx.Whoosh, 1.15f);
            yield return Tween.Run(CoverTime, t => SetX(Mathf.Lerp(w, 0f, t)), Ease.OutCubic, true);

            float coveredAt = Time.unscaledTime;
            whileCovered?.Invoke();
            // Hold briefly so the title can be read, longer only if the garden is still growing.
            while (!_revealRequested || Time.unscaledTime - coveredAt < 0.12f)
            {
                if (Time.unscaledTime - coveredAt > 0.45f) _status.gameObject.SetActive(true);
                if (Time.unscaledTime - coveredAt > 30f) break;
                yield return null;
            }

            _blocker.raycastTarget = false;
            UIKit.SoundPitched?.Invoke(Sfx.Whoosh, 0.9f);
            yield return Tween.Run(RevealTime, t => SetX(Mathf.Lerp(0f, -w, t)), Ease.InCubic, true);
            _root.gameObject.SetActive(false);
            Busy = false;
        }

        void Update()
        {
            if (_butterfly == null) return;
            float t = Time.unscaledTime;
            float s = Mathf.Lerp(0.5f, 1f, Mathf.Abs(Mathf.Cos(t * 9f)));
            for (int c = 0; c < _butterfly.childCount; c++)
            {
                var wing = _butterfly.GetChild(c);
                if (wing.name == "Wing") wing.localScale = new Vector3(Mathf.Sign(wing.localScale.x) * s, 1, 1);
            }
            _butterfly.anchoredPosition = new Vector2(0, 110 + Mathf.Sin(t * 5f) * 12f);
        }
    }
}
