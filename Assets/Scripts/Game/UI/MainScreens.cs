using System.Collections.Generic;
using ButterflyGarden.Core;
using ButterflyGarden.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace ButterflyGarden.Game.UI
{
    /// <summary>UI composites of the game pieces (for the title, collection and tips).</summary>
    public static class UIArt
    {
        public static RectTransform Butterfly(Transform parent, int color, int style, float size)
        {
            var root = UIKit.Rect("ButterflyArt", parent);
            root.sizeDelta = new Vector2(size, size);
            var tint = ArtLibrary.PuzzleColor(color);
            foreach (int side in new[] { -1, 1 })
            {
                var pivot = UIKit.Rect("Wing", root);
                pivot.anchorMin = pivot.anchorMax = new Vector2(0.5f, 0.5f);
                pivot.sizeDelta = Vector2.zero;
                pivot.anchoredPosition = new Vector2(side * size * 0.02f, 0);
                pivot.localScale = new Vector3(side, 1, 1);
                var wb = UIKit.Image(pivot, "wing_base_" + style, tint, "Base");
                var wp = UIKit.Image(pivot, "wing_pattern_" + style, Color.white, "Pattern");
                foreach (var img in new[] { wb, wp })
                {
                    img.rectTransform.pivot = new Vector2(0.04f, 0.5f);
                    img.rectTransform.anchoredPosition = Vector2.zero;
                    img.rectTransform.sizeDelta = new Vector2(size * 0.52f, size * 0.52f);
                }
            }
            var body = UIKit.Image(root, "butterfly_body", Color.white, "Body");
            UIKit.Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -size * 0.04f), new Vector2(size * 0.62f, size * 0.62f));
            return root;
        }

        public static RectTransform Flower(Transform parent, int color, int style, float size)
        {
            var root = UIKit.Rect("FlowerArt", parent);
            root.sizeDelta = new Vector2(size, size);
            var leaves = UIKit.Image(root, "flower_leaves", Color.white, "Leaves");
            UIKit.Stretch(leaves.rectTransform);
            var petals = UIKit.Image(root, "flower_petals_" + style, ArtLibrary.PuzzleColor(color), "Petals");
            UIKit.Place(petals.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.82f);
            var center = UIKit.Image(root, "flower_center", Color.white, "Center");
            UIKit.Place(center.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.27f);
            return root;
        }
    }

    public sealed class MainMenuScreen : UIScreen
    {
        GemCounter _gems;
        Text _playLabel, _dailyBadge, _giftBadge;
        RectTransform _gift, _title, _logo;
        bool _canClaim;
        float _nextClaimCheck;
        readonly List<RectTransform> _titleButterflies = new List<RectTransform>();

        protected override void Build()
        {
            var top = UIKit.Rect("Top", transform);
            UIKit.Place(top, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(1000, 130), new Vector2(0.5f, 1f));
            var settings = UIKit.IconButton(top, "settings", Theme.Gray, () => Ui.Settings.Show());
            UIKit.Place((RectTransform)settings.transform, new Vector2(0, 0.5f), new Vector2(60, 0), new Vector2(120, 120));
            _gems = GemCounter.Create(top);
            UIKit.Place((RectTransform)_gems.transform, new Vector2(1, 0.5f), new Vector2(-170, 0), new Vector2(320, 110));

            _title = UIKit.Rect("Title", transform);
            UIKit.Place(_title, new Vector2(0.5f, 1f), new Vector2(0, -470), new Vector2(1000, 500));
            var glow = UIKit.Image(_title, "ui_glow", new Color(1, 1, 0.9f, 0.6f), "Glow");
            UIKit.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1100, 700));

            // The painted logo (Resources/Art/logo.png); styled text is only a fallback if it is missing.
            var logoSprite = Resources.Load<Sprite>("Art/logo");
            if (logoSprite != null)
            {
                var logo = UIKit.Image(_title, "logo", Color.white, "Logo");
                logo.sprite = logoSprite;
                logo.type = Image.Type.Simple;
                logo.preserveAspect = true;
                UIKit.Place(logo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(980, 630));
                _logo = logo.rectTransform;
            }
            else BuildTextTitle();
            BuildButtons();
        }

        void BuildTextTitle()
        {
            var b1 = UIArt.Butterfly(_title, 0, 0, 260);
            UIKit.Place(b1, new Vector2(0.5f, 0.5f), new Vector2(-330, 170), new Vector2(260, 260));
            b1.localRotation = Quaternion.Euler(0, 0, 20);
            var b2 = UIArt.Butterfly(_title, 2, 1, 200);
            UIKit.Place(b2, new Vector2(0.5f, 0.5f), new Vector2(350, -150), new Vector2(200, 200));
            b2.localRotation = Quaternion.Euler(0, 0, -25);
            _titleButterflies.Add(b1); _titleButterflies.Add(b2);
            var f1 = UIArt.Flower(_title, 1, 0, 150);
            UIKit.Place(f1, new Vector2(0.5f, 0.5f), new Vector2(-380, -170), new Vector2(150, 150));
            var t1 = UIKit.Label(_title, "Butterfly", 150, Pal.Hex("#ffffff"), TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Place(t1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(1000, 180));
            var outline1 = t1.gameObject.AddComponent<Outline>();
            outline1.effectColor = Pal.Hex("#d9467a"); outline1.effectDistance = new Vector2(6, -6);
            var t2 = UIKit.Label(_title, "Garden", 140, Pal.Hex("#fff6c2"), TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Place(t2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(40, -70), new Vector2(1000, 170));
            var outline2 = t2.gameObject.AddComponent<Outline>();
            outline2.effectColor = Pal.Hex("#3f8f45"); outline2.effectDistance = new Vector2(6, -6);
        }

        void BuildButtons()
        {
            var play = UIKit.Button(transform, "Play", Theme.Green, () => Root.Game.PlayLevel(Root.Progress.NextLevel), "play", 70);
            UIKit.Place((RectTransform)play.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(640, 200));
            _playLabel = play.GetComponentInChildren<Text>();
            StartCoroutine(Breathe((RectTransform)play.transform));

            var row = UIKit.Rect("Row", transform);
            UIKit.Place(row, new Vector2(0.5f, 0.5f), new Vector2(0, -420), new Vector2(960, 260));
            string[] icons = { "levels", "calendar", "palette", "trophy" };
            string[] labels = { "Gardens", "Daily", "Collection", "Awards" };
            Color[] colors = { Theme.Sky, Theme.Pink, Theme.Purple, Theme.Gold };
            System.Action[] actions =
            {
                () => Root.Game.ShowLevels(),
                () => Root.Game.PlayDaily(),
                () => Ui.Collection.Show(),
                () => Ui.Achievements.Show(),
            };
            for (int i = 0; i < 4; i++)
            {
                var cell = UIKit.Rect(labels[i], row);
                UIKit.Place(cell, new Vector2(0.5f, 0.5f), new Vector2(-360 + i * 240, 20), new Vector2(220, 240));
                var b = UIKit.IconButton(cell, icons[i], colors[i], actions[i]);
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(170, 170));
                var l = UIKit.Label(cell, labels[i], 38, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
                UIKit.Place(l.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 25), new Vector2(240, 60));
                if (i == 1) _dailyBadge = UIKit.Badge(b.transform, Theme.Pink, new Vector2(1, 1), new Vector2(-14, -14), 60);
            }

            var gift = UIKit.IconButton(transform, "gift", Theme.Gold, () => Ui.DailyReward.Show(), 0.6f);
            _gift = (RectTransform)gift.transform;
            UIKit.Place(_gift, new Vector2(1, 0.5f), new Vector2(-110, 230), new Vector2(160, 160));
            _giftBadge = UIKit.Badge(gift.transform, Theme.Pink, new Vector2(1, 1), new Vector2(-12, -12), 58);
            var giftLabel = UIKit.Label(_gift, "Gift", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Place(giftLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0, -20), new Vector2(200, 50));

            var foot = UIKit.Label(transform, "Progress is saved on this device. No account, no ads, no waiting.", 30, new Color(1, 1, 1, 0.9f), TextAnchor.MiddleCenter, FontStyle.Normal, true);
            UIKit.Place(foot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(980, 80));
        }

        System.Collections.IEnumerator Breathe(RectTransform rt)
        {
            while (true)
            {
                if (IsOpen) rt.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(Time.unscaledTime * 2.4f));
                yield return null;
            }
        }

        void Update()
        {
            float t = Time.unscaledTime;
            if (_logo != null)
            {
                // Gentle float and sway so the title feels alive.
                _logo.anchoredPosition = new Vector2(0, 20 + 10f * Mathf.Sin(t * 1.2f));
                _logo.localRotation = Quaternion.Euler(0, 0, 1.2f * Mathf.Sin(t * 0.8f));
            }
            for (int i = 0; i < _titleButterflies.Count; i++)
            {
                var b = _titleButterflies[i];
                float s = Mathf.Lerp(0.55f, 1f, Mathf.Pow(Mathf.Abs(Mathf.Cos(t * (2.2f + i) + i)), 0.4f));
                for (int c = 0; c < b.childCount; c++)
                {
                    var wing = b.GetChild(c);
                    if (wing.name != "Wing") continue;
                    wing.localScale = new Vector3(Mathf.Sign(wing.localScale.x) * s, 1, 1);
                }
                b.anchoredPosition += new Vector2(0, Mathf.Sin(t * 1.5f + i * 2f) * 0.4f);
            }
            if (t >= _nextClaimCheck && Root != null) { _canClaim = Root.Daily.CanClaim(); _nextClaimCheck = t + 1f; }
            if (_gift != null && _canClaim)
                _gift.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 6f) * 6f * Mathf.Max(0, Mathf.Sin(t * 1.5f)));
            else if (_gift != null) _gift.localRotation = Quaternion.identity;
        }

        protected override void OnShow()
        {
            Root.Wallet.Changed += OnGems;
        }

        protected override void OnHide()
        {
            Root.Wallet.Changed -= OnGems;
        }

        void OnGems(int value, int delta) => _gems.Set(value, true);
        public GemCounter Gems => _gems;

        public override void Refresh()
        {
            _gems.Set(Root.Wallet.Gems, false);
            _playLabel.text = "Level " + Root.Progress.NextLevel;
            bool dailyOpen = !Root.DailyChallenge.CompletedToday;
            _dailyBadge.transform.parent.gameObject.SetActive(dailyOpen);
            _dailyBadge.text = "!";
            bool canClaim = Root.Daily.CanClaim();
            _giftBadge.transform.parent.gameObject.SetActive(canClaim);
            _giftBadge.text = "1";
        }
    }

    public sealed class LevelSelectScreen : UIScreen
    {
        const int PerPage = 20;
        GemCounter _gems;
        Text _pageLabel;
        RectTransform _grid;
        Button _prev, _next;
        int _page;

        protected override void Build()
        {
            var header = UIKit.Rect("Header", transform);
            UIKit.Place(header, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(1000, 140), new Vector2(0.5f, 1f));
            var back = UIKit.IconButton(header, "back", Theme.Gray, () => Root.Game.ShowMenu());
            UIKit.Place((RectTransform)back.transform, new Vector2(0, 0.5f), new Vector2(60, 0), new Vector2(120, 120));
            var title = UIKit.Label(header, "Gardens", 76, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-40, 0), new Vector2(480, 130));
            _gems = GemCounter.Create(header);
            UIKit.Place((RectTransform)_gems.transform, new Vector2(1, 0.5f), new Vector2(-160, 0), new Vector2(300, 105));

            var panel = UIKit.Panel(transform, new Color(1, 0.98f, 0.94f, 0.94f));
            var holder = (RectTransform)panel.transform.parent;
            UIKit.Place(holder, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1000, 1320));
            _grid = UIKit.Rect("Grid", panel.transform);
            UIKit.Stretch(_grid, 40, 140, 40, 40);

            var nav = UIKit.Rect("Nav", panel.transform);
            UIKit.Place(nav, new Vector2(0.5f, 0f), new Vector2(0, 75), new Vector2(880, 120));
            _prev = UIKit.IconButton(nav, "back", Theme.Sky, () => { _page--; Refresh(); });
            UIKit.Place((RectTransform)_prev.transform, new Vector2(0, 0.5f), new Vector2(60, 0), new Vector2(110, 110));
            _next = UIKit.IconButton(nav, "next", Theme.Sky, () => { _page++; Refresh(); });
            UIKit.Place((RectTransform)_next.transform, new Vector2(1, 0.5f), new Vector2(-60, 0), new Vector2(110, 110));
            _pageLabel = UIKit.Label(nav, "", 44, Theme.Text);
            UIKit.Stretch(_pageLabel.rectTransform, 140, 0, 140, 0);
        }

        protected override void OnShow()
        {
            _page = (Root.Progress.NextLevel - 1) / PerPage;
        }

        public override void Refresh()
        {
            _gems.Set(Root.Wallet.Gems, false);
            foreach (Transform c in _grid) Destroy(c.gameObject);
            int first = _page * PerPage + 1;
            int next = Root.Progress.NextLevel;
            _pageLabel.text = "Levels " + first + " - " + (first + PerPage - 1);
            _prev.interactable = _page > 0;
            _prev.gameObject.SetActive(_page > 0);
            // There is no final level: the player can always browse one page past their progress.
            int maxPage = (next - 1) / PerPage + 1;
            _next.gameObject.SetActive(_page < maxPage);

            for (int i = 0; i < PerPage; i++)
            {
                int level = first + i;
                int col = i % 4, row = i / 4;
                var cell = UIKit.Rect("L" + level, _grid);
                cell.anchorMin = new Vector2(col / 4f, 1f - (row + 1) / 5f);
                cell.anchorMax = new Vector2((col + 1) / 4f, 1f - row / 5f);
                cell.offsetMin = cell.offsetMax = Vector2.zero;
                BuildNode(cell, level, next);
            }
        }

        void BuildNode(RectTransform cell, int level, int next)
        {
            bool unlocked = level <= next;
            bool done = level < next || Root.Progress.Stars(level) > 0;
            bool challenge = Progression.IsChallenge(level);
            bool current = level == next;
            Color c = !unlocked ? Theme.Gray : current ? Theme.Gold : challenge ? Theme.Purple : Theme.Green;
            var btn = UIKit.IconButton(cell, unlocked ? "leaf" : "lock", c, () =>
            {
                if (unlocked) Root.Game.PlayLevel(level);
                else Ui.Toast("Finish level " + next + " to open this garden");
            }, unlocked ? 0.0f : 0.42f);
            var rt = (RectTransform)btn.transform;
            UIKit.Place(rt, new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(170, 170));
            if (unlocked)
            {
                var num = UIKit.Label(rt, level.ToString(), level >= 1000 ? 44 : 58, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
                UIKit.Stretch(num.rectTransform, 0, 8, 0, 0);
            }
            if (challenge)
            {
                var crown = UIKit.Image(rt, "icon_crown", Theme.Gold, "Crown");
                UIKit.Place(crown.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 6), new Vector2(70, 70));
            }
            if (current) StartCoroutine(Pulse(rt));
            int stars = Root.Progress.Stars(level);
            if (done)
            {
                for (int s = 0; s < 3; s++)
                {
                    var st = UIKit.Image(cell, "icon_star", s < stars ? Theme.Gold : new Color(0.6f, 0.55f, 0.5f, 0.5f), "Star");
                    UIKit.Place(st.rectTransform, new Vector2(0.5f, 0.1f), new Vector2(-46 + s * 46, 0), new Vector2(46, 46));
                }
            }
        }

        System.Collections.IEnumerator Pulse(RectTransform rt)
        {
            while (rt != null)
            {
                rt.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f));
                yield return null;
            }
        }
    }

    public sealed class HudScreen : UIScreen
    {
        GemCounter _gems;
        Text _title, _subtitle, _status;
        readonly Dictionary<string, BoosterSlot> _slots = new Dictionary<string, BoosterSlot>();
        RectTransform _banner, _revealBar, _bar;
        Text _bannerText;

        sealed class BoosterSlot
        {
            public Button Button;
            public Text Count, Label, Price;
            public GameObject CountBadge, PriceTag;
            public Image Icon;
        }

        protected override void Build()
        {
            var top = UIKit.Rect("Top", transform);
            UIKit.Place(top, new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(1040, 250), new Vector2(0.5f, 1f));
            var pause = UIKit.IconButton(top, "pause", Theme.Sky, () => Root.Game.Pause());
            UIKit.Place((RectTransform)pause.transform, new Vector2(0, 1), new Vector2(70, -70), new Vector2(120, 120));
            var restart = UIKit.IconButton(top, "restart", Theme.Gray, () => Root.Game.RequestRestart());
            UIKit.Place((RectTransform)restart.transform, new Vector2(0, 1), new Vector2(200, -70), new Vector2(105, 105));
            _gems = GemCounter.Create(top);
            UIKit.Place((RectTransform)_gems.transform, new Vector2(1, 1), new Vector2(-160, -70), new Vector2(300, 105));

            var titleBg = UIKit.Image(top, "ui_round", new Color(1f, 0.98f, 0.93f, 0.92f), "TitleBg");
            UIKit.Place(titleBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(620, 120));
            _title = UIKit.Label(titleBg.transform, "Level 1", 50, Theme.Text);
            UIKit.Stretch(_title.rectTransform, 10, 46, 10, 6);
            _subtitle = UIKit.Label(titleBg.transform, "", 30, Theme.TextLight, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIKit.Stretch(_subtitle.rectTransform, 10, 8, 10, 66);
            _status = UIKit.Label(top, "", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Place(_status.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(800, 50));

            _bar = UIKit.Rect("BoosterBar", transform);
            UIKit.Place(_bar, new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(1040, 300), new Vector2(0.5f, 0f));
            var barBg = UIKit.Image(_bar, "ui_round", new Color(1f, 0.98f, 0.93f, 0.9f), "BarBg");
            UIKit.Stretch(barBg.rectTransform, 0, 0, 0, 20);

            AddSlot("undo", "Undo", Theme.Sky, 0, () => Root.Game.Undo());
            AddSlot("hint", "Hint", Theme.Gold, 1, () => Root.Game.UseHint());
            AddSlot("reveal", "Reveal", Theme.Purple, 2, () => Root.Game.UseReveal());
            AddSlot("stone", "Clear", Pal.Hex("#a0897a"), 3, () => Root.Game.UseClearStone());
            AddSlot("assist", "Assist", Theme.Pink, 4, () => Root.Game.UseAssist());

            _banner = UIKit.Rect("Banner", transform);
            UIKit.Place(_banner, new Vector2(0.5f, 0f), new Vector2(0, 360), new Vector2(960, 140));
            var bb = UIKit.Image(_banner, "ui_round", new Color(0.25f, 0.2f, 0.3f, 0.92f), "BannerBg");
            UIKit.Stretch(bb.rectTransform);
            _bannerText = UIKit.Label(_banner, "", 40, Color.white);
            UIKit.Stretch(_bannerText.rectTransform, 30, 0, 210, 0);
            var cancel = UIKit.Button(_banner, "Cancel", Theme.Gray, () => Root.Game.CancelTargeting(), null, 38);
            UIKit.Place((RectTransform)cancel.transform, new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(200, 100));
            _banner.gameObject.SetActive(false);

            _revealBar = UIKit.Rect("RevealBar", transform);
            UIKit.Place(_revealBar, new Vector2(0.5f, 0f), new Vector2(0, 360), new Vector2(960, 140));
            var rb = UIKit.Image(_revealBar, "ui_round", new Color(0.25f, 0.2f, 0.3f, 0.92f), "RevealBg");
            UIKit.Stretch(rb.rectTransform);
            var playMove = UIKit.Button(_revealBar, "Play this move", Theme.Green, () => Root.Game.PlayRevealedMove(), "play", 40);
            UIKit.Place((RectTransform)playMove.transform, new Vector2(0, 0.5f), new Vector2(290, 0), new Vector2(520, 110));
            var close = UIKit.Button(_revealBar, "Got it", Theme.Gray, () => Root.Game.ClearHints(), null, 40);
            UIKit.Place((RectTransform)close.transform, new Vector2(1, 0.5f), new Vector2(-170, 0), new Vector2(300, 110));
            _revealBar.gameObject.SetActive(false);

            _intro = UIKit.Rect("IntroBanner", transform);
            UIKit.Place(_intro, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(860, 230));
            var ib = UIKit.Image(_intro, "ui_round", new Color(1f, 0.98f, 0.93f, 0.96f), "Bg");
            UIKit.Stretch(ib.rectTransform);
            ib.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -10);
            _introTitle = UIKit.Label(_intro, "", 84, Theme.Pink, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Stretch(_introTitle.rectTransform, 20, 70, 20, 10);
            _introSub = UIKit.Label(_intro, "", 38, Theme.TextLight, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIKit.Stretch(_introSub.rectTransform, 20, 18, 20, 150);
            _intro.gameObject.SetActive(false);
        }

        RectTransform _intro;
        Text _introTitle, _introSub;
        Coroutine _introCo;

        /// <summary>"Level 12" card that swings in, holds, then slides away as the garden appears.</summary>
        public void ShowIntro(string title, string subtitle)
        {
            if (_introCo != null) StopCoroutine(_introCo);
            _introCo = StartCoroutine(IntroRoutine(title, subtitle));
        }

        System.Collections.IEnumerator IntroRoutine(string title, string subtitle)
        {
            _introTitle.text = title;
            _introSub.text = subtitle;
            _intro.gameObject.SetActive(true);
            yield return Tween.Run(0.45f, t =>
            {
                _intro.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-1300f, 0f, t), 260);
                _intro.localRotation = Quaternion.Euler(0, 0, (1f - t) * 8f);
            }, Ease.OutBack, true);
            yield return new WaitForSecondsRealtime(0.85f);
            yield return Tween.Run(0.35f, t => _intro.anchoredPosition = new Vector2(Mathf.Lerp(0f, 1300f, t), 260), Ease.InCubic, true);
            _intro.gameObject.SetActive(false);
            _introCo = null;
        }

        void AddSlot(string key, string label, Color color, int index, System.Action onClick)
        {
            var cell = UIKit.Rect(key, _bar);
            cell.anchorMin = new Vector2(index / 5f, 0); cell.anchorMax = new Vector2((index + 1) / 5f, 1);
            cell.offsetMin = new Vector2(0, 0); cell.offsetMax = new Vector2(0, -20);
            var slot = new BoosterSlot();
            slot.Button = UIKit.IconButton(cell, key == "stone" ? "stone" : key, color, onClick);
            UIKit.Place((RectTransform)slot.Button.transform, new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(150, 150));
            slot.Icon = slot.Button.GetComponent<Image>();
            slot.Label = UIKit.Label(cell, label, 34, Theme.Text);
            UIKit.Place(slot.Label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 42), new Vector2(200, 50));
            slot.Count = UIKit.Badge(slot.Button.transform, Theme.Green, new Vector2(1, 1), new Vector2(-12, -12), 62);
            slot.CountBadge = slot.Count.transform.parent.gameObject;
            var tag = UIKit.Image(slot.Button.transform, "ui_round", new Color(0.18f, 0.22f, 0.3f, 0.85f), "Price");
            UIKit.Place(tag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 0), new Vector2(130, 52));
            var gem = UIKit.Image(tag.transform, "gem", Color.white, "Gem");
            UIKit.Place(gem.rectTransform, new Vector2(0, 0.5f), new Vector2(26, 2), new Vector2(50, 50));
            slot.Price = UIKit.Label(tag.transform, "", 32, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Stretch(slot.Price.rectTransform, 50, 0, 14, 0);
            slot.PriceTag = tag.gameObject;
            _slots[key] = slot;
        }

        protected override void OnShow() { Root.Wallet.Changed += OnGems; }
        protected override void OnHide()
        {
            Root.Wallet.Changed -= OnGems;
            if (_intro != null) _intro.gameObject.SetActive(false);
            _introCo = null;
        }
        void OnGems(int v, int d) => _gems.Set(v, true);
        public GemCounter Gems => _gems;

        public void ShowBanner(string text)
        {
            _bannerText.text = text;
            _banner.gameObject.SetActive(true);
        }

        public void HideBanner() => _banner.gameObject.SetActive(false);
        public void ShowRevealBar(bool on) => _revealBar.gameObject.SetActive(on);

        public override void Refresh()
        {
            var g = Root.Game;
            var s = g.Session;
            if (s == null) return;
            _gems.Set(Root.Wallet.Gems, false);
            _title.text = g.IsDaily ? "Daily Garden" : "Level " + s.Level.index;
            _subtitle.text = g.IsDaily ? "Today's special garden" : s.Level.isChallenge ? s.Level.name : s.Level.name + (s.Level.isRecovery ? "  -  a gentle breather" : "");
            int left = s.RemainingButterflies;
            _status.text = (left == 1 ? "1 butterfly waiting" : left + " butterflies waiting") + "   -   " + s.Moves + (s.Moves == 1 ? " move" : " moves");
            if (left != _lastLeft && _lastLeft >= 0 && isActiveAndEnabled) StartCoroutine(Punch(_status.rectTransform, 0.18f));
            _lastLeft = left;

            var undo = _slots["undo"];
            bool free = s.NextUndoFree;
            undo.CountBadge.SetActive(free);
            undo.Count.text = s.FreeUndosLeft.ToString();
            undo.PriceTag.SetActive(!free);
            undo.Price.text = Root.Boosters.UndoCost.ToString();
            undo.Button.interactable = s.CanUndo;
            undo.Icon.color = s.CanUndo ? Theme.Sky : Theme.Gray;

            SetBooster("hint", BoosterType.Hint, Theme.Gold, true);
            SetBooster("reveal", BoosterType.Reveal, Theme.Purple, true);
            SetBooster("stone", BoosterType.ClearStone, Pal.Hex("#a0897a"), s.HasStones);
            SetBooster("assist", BoosterType.Assist, Theme.Pink, true);
        }

        int _lastLeft = -1;
        readonly Dictionary<string, int> _lastCounts = new Dictionary<string, int>();

        static System.Collections.IEnumerator Punch(RectTransform rt, float amount)
        {
            yield return Tween.Run(0.3f, t => { if (rt) rt.localScale = Vector3.one * (1f + amount * Mathf.Sin(t * Mathf.PI)); }, Ease.Linear, true);
            if (rt) rt.localScale = Vector3.one;
        }

        void SetBooster(string key, BoosterType type, Color color, bool usable)
        {
            var slot = _slots[key];
            int count = Root.Boosters.Count(type);
            if (_lastCounts.TryGetValue(key, out int prev) && prev != count && isActiveAndEnabled)
                StartCoroutine(Punch((RectTransform)slot.Button.transform, 0.15f));
            _lastCounts[key] = count;
            slot.CountBadge.SetActive(count > 0);
            slot.Count.text = count.ToString();
            slot.PriceTag.SetActive(count == 0);
            slot.Price.text = Root.Boosters.Cost(type).ToString();
            slot.Icon.color = usable ? color : Theme.Gray;
            slot.Button.interactable = usable;
            ((RectTransform)slot.Button.transform.parent).gameObject.SetActive(true);
        }
    }
}
