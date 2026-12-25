using System;
using System.Collections;
using ButterflyGarden.Game.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ButterflyGarden.Game.UI
{
    public static class Theme
    {
        public static readonly Color Text = Pal.Hex("#4a3a55");
        public static readonly Color TextLight = Pal.Hex("#7d6d86");
        public static readonly Color Cream = Pal.Hex("#fff8ec");
        public static readonly Color Panel = Pal.Hex("#fffaf2");
        public static readonly Color Green = Pal.Hex("#5cbf5f");
        public static readonly Color Gold = Pal.Hex("#f6b62b");
        public static readonly Color Pink = Pal.Hex("#f2668b");
        public static readonly Color Sky = Pal.Hex("#49a8e3");
        public static readonly Color Purple = Pal.Hex("#9a7ae0");
        public static readonly Color Gray = Pal.Hex("#bdb5ad");
        public static readonly Color Dim = new Color(0.12f, 0.15f, 0.2f, 0.55f);
        public static readonly Color GemBlue = Pal.Hex("#2f9fd8");
    }

    /// <summary>Small factory for building uGUI hierarchies in code.</summary>
    public static class UIKit
    {
        static Font _font;
        public static Font Font => _font ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        public static Action<Sfx> ClickSound;
        public static Action<Sfx, float> SoundPitched;

        /// <summary>A few sparkle images flying out from a UI element (stars, rewards).</summary>
        public static IEnumerator SparkleBurst(RectTransform at, Transform layer, int count, Color color)
        {
            var parts = new System.Collections.Generic.List<RectTransform>();
            var dirs = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                var img = Image(layer, i % 2 == 0 ? "sparkle" : "dot", i % 2 == 0 ? Color.white : color, "Spark");
                var rt = img.rectTransform;
                rt.position = at.position;
                rt.sizeDelta = Vector2.one * (i % 2 == 0 ? 60 : 26);
                parts.Add(rt);
                float a = i / (float)count * Mathf.PI * 2f + UnityEngine.Random.value * 0.4f;
                dirs.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(140f, 240f));
            }
            var start = new System.Collections.Generic.List<Vector2>();
            foreach (var p in parts) start.Add(p.anchoredPosition);
            yield return Tween.Run(0.55f, t =>
            {
                for (int i = 0; i < parts.Count; i++)
                {
                    if (!parts[i]) continue;
                    parts[i].anchoredPosition = start[i] + dirs[i] * t;
                    parts[i].localScale = Vector3.one * (1f - t * 0.7f);
                    parts[i].localRotation = Quaternion.Euler(0, 0, t * 200f * (i % 2 == 0 ? 1 : -1));
                    var g = parts[i].GetComponent<Graphic>();
                    var c = g.color; c.a = 1f - t * t; g.color = c;
                }
            }, Ease.OutCubic, true);
            foreach (var p in parts) if (p) UnityEngine.Object.Destroy(p.gameObject);
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, string sprite, Color color, string name = "Image")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ArtLibrary.Get(sprite);
            img.color = color;
            var s = img.sprite;
            if (s != null && s.border.sqrMagnitude > 0) { img.type = UnityEngine.UI.Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold, bool outline = false)
        {
            var rt = Rect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.resizeTextForBestFit = false;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.2f, 0.1f, 0.25f, 0.45f);
                o.effectDistance = new Vector2(2.5f, -2.5f);
            }
            return t;
        }

        public static Button Button(Transform parent, string label, Color color, Action onClick, string icon = null, int fontSize = 52)
        {
            var img = Image(parent, "ui_button", color, "Button");
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick?.Invoke());
            img.gameObject.AddComponent<ButtonFx>();
            var content = Stretch(Rect("Content", img.transform), 24, 14, 24, 6);
            if (icon != null)
            {
                var ic = Image(content, "icon_" + icon, Color.white, "Icon");
                Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(54, 0), new Vector2(76, 76));
                var sh = ic.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.25f);
            }
            if (!string.IsNullOrEmpty(label))
            {
                var t = Label(content, label, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
                Stretch(t.rectTransform, icon != null ? 90 : 0, 0, 0, 0);
                FitText(t, 22);
            }
            return btn;
        }

        /// <summary>Shrinks text (down to <paramref name="minSize"/>) instead of letting it wrap out of its box.</summary>
        public static void FitText(Text t, int minSize)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Min(minSize, t.fontSize);
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        public static Button IconButton(Transform parent, string icon, Color color, Action onClick, float iconScale = 0.58f)
        {
            var img = Image(parent, "ui_circle", color, "IconButton");
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick?.Invoke());
            img.gameObject.AddComponent<ButtonFx>();
            var ic = Image(img.transform, "icon_" + icon, Color.white, "Icon");
            ic.rectTransform.anchorMin = new Vector2(0.5f - iconScale / 2, 0.5f - iconScale / 2 + 0.03f);
            ic.rectTransform.anchorMax = new Vector2(0.5f + iconScale / 2, 0.5f + iconScale / 2 + 0.03f);
            ic.rectTransform.offsetMin = ic.rectTransform.offsetMax = Vector2.zero;
            var sh = ic.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.25f);
            return btn;
        }

        public static Image Panel(Transform parent, Color? color = null, string name = "Panel")
        {
            var shadow = Image(parent, "ui_shadow", new Color(0.1f, 0.15f, 0.1f, 0.4f), name + "Shadow");
            var p = Image(shadow.transform, "ui_panel", color ?? Theme.Panel, name);
            Stretch(p.rectTransform, 30, 36, 30, 24);
            p.raycastTarget = true;
            return p;
        }

        /// <summary>Badge: small colored circle with a number.</summary>
        public static Text Badge(Transform parent, Color color, Vector2 anchor, Vector2 pos, float size = 58)
        {
            var b = Image(parent, "ui_badge", color, "Badge");
            Place(b.rectTransform, anchor, pos, new Vector2(size, size));
            var t = Label(b.transform, "", (int)(size * 0.55f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            Stretch(t.rectTransform, 0, 2, 0, 0);
            return t;
        }

        public static IEnumerator Fade(CanvasGroup g, float to, float duration)
        {
            float from = g.alpha;
            yield return Tween.Run(duration, t => g.alpha = Mathf.Lerp(from, to, t), Ease.OutCubic, true);
        }
    }

    /// <summary>Press squash and click sound for any button.</summary>
    public sealed class ButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 _base = Vector3.one;
        bool _down;
        void Awake() { _base = transform.localScale; }
        public void OnPointerDown(PointerEventData e)
        {
            var b = GetComponent<Button>();
            if (b != null && !b.interactable) return;
            _down = true;
            transform.localScale = _base * 0.93f;
            UIKit.ClickSound?.Invoke(Sfx.Click);
        }
        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { Release(); }
        void Release()
        {
            if (!_down) return;
            _down = false;
            StartCoroutine(Tween.Run(0.18f, t => transform.localScale = _base * Mathf.LerpUnclamped(0.93f, 1f, t), Ease.OutBack, true));
        }
    }

    /// <summary>Base class for full screens and popups with a fade/scale transition.</summary>
    public abstract class UIScreen : MonoBehaviour
    {
        protected UIManager Ui;
        protected GameRoot Root => GameRoot.I;
        public CanvasGroup Group { get; private set; }
        public RectTransform Rt => (RectTransform)transform;
        public bool IsOpen { get; private set; }
        protected RectTransform Card;   // optional element that pops in

        public void Init(UIManager ui)
        {
            Ui = ui;
            Group = gameObject.AddComponent<CanvasGroup>();
            Build();
            Group.alpha = 0;
            Group.blocksRaycasts = false;
            gameObject.SetActive(false);
        }

        protected abstract void Build();
        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
        public virtual void Refresh() { }

        public void Show()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            IsOpen = true;
            Group.blocksRaycasts = true;
            OnShow();
            Refresh();
            StopAllCoroutines();
            StartCoroutine(UIKit.Fade(Group, 1f, 0.22f));
            if (Card != null) StartCoroutine(Tween.Run(0.32f, t => Card.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, t), Ease.OutBack, true));
        }

        public void Hide()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Group.blocksRaycasts = false;
            OnHide();
            if (!gameObject.activeInHierarchy) return;
            StopAllCoroutines();
            StartCoroutine(HideRoutine());
        }

        IEnumerator HideRoutine()
        {
            yield return UIKit.Fade(Group, 0f, 0.15f);
            gameObject.SetActive(false);
        }

        /// <summary>Dimmed full-screen backdrop for popups.</summary>
        protected Image Dim(Action onTap = null)
        {
            var d = UIKit.Image(transform, "ui_white", Theme.Dim, "Dim");
            UIKit.Stretch(d.rectTransform, -200, -200, -200, -200);
            d.raycastTarget = true;
            if (onTap != null)
            {
                var b = d.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => onTap());
            }
            return d;
        }

        /// <summary>Centered card panel with a title.</summary>
        protected RectTransform MakeCard(string title, float width, float height, out Text titleText, bool closeButton = true)
        {
            var holder = UIKit.Rect("CardHolder", transform);
            UIKit.Place(holder, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            Card = holder;
            var panel = UIKit.Panel(holder);
            UIKit.Stretch((RectTransform)panel.transform.parent, 0, 0, 0, 0);
            var ribbon = UIKit.Image(holder, "ui_button", Theme.Pink, "Ribbon");
            UIKit.Place(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(Mathf.Min(width - 120, 640), 130));
            titleText = UIKit.Label(ribbon.transform, title, 58, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Stretch(titleText.rectTransform, 24, 14, 24, 6);
            UIKit.FitText(titleText, 30);
            if (closeButton)
            {
                var close = UIKit.IconButton(holder, "close", Theme.Gray, Hide);
                UIKit.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(-30, -40), new Vector2(110, 110));
            }
            var content = UIKit.Rect("Content", panel.transform);
            UIKit.Stretch(content, 50, 50, 50, 110);
            return content;
        }
    }

    /// <summary>Gem balance pill with a bump animation whenever the balance changes.</summary>
    public sealed class GemCounter : MonoBehaviour
    {
        Text _text;
        int _shown;
        RectTransform _icon;
        public RectTransform Icon => _icon;

        public static GemCounter Create(Transform parent)
        {
            var bg = UIKit.Image(parent, "ui_round", new Color(0.18f, 0.22f, 0.3f, 0.55f), "GemCounter");
            var gc = bg.gameObject.AddComponent<GemCounter>();
            var icon = UIKit.Image(bg.transform, "gem", Color.white, "Gem");
            UIKit.Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(20, 4), new Vector2(96, 96));
            gc._icon = icon.rectTransform;
            gc._text = UIKit.Label(bg.transform, "0", 50, Color.white, TextAnchor.MiddleRight, FontStyle.Bold, true);
            UIKit.Stretch(gc._text.rectTransform, 90, 0, 30, 0);
            return gc;
        }

        public void Set(int value, bool animate)
        {
            if (!animate || !isActiveAndEnabled) { _shown = value; _text.text = value.ToString("N0"); return; }
            StopAllCoroutines();
            StartCoroutine(Count(_shown, value));
        }

        IEnumerator Count(int from, int to)
        {
            var baseScale = Vector3.one;
            yield return Tween.Run(0.6f, t =>
            {
                _shown = Mathf.RoundToInt(Mathf.Lerp(from, to, t));
                _text.text = _shown.ToString("N0");
                _icon.localScale = baseScale * (1f + 0.25f * Mathf.Sin(t * Mathf.PI));
            }, Ease.OutCubic, true);
        }
    }
}
