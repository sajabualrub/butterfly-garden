using System;
using System.Collections;
using System.Collections.Generic;
using ButterflyGarden.Core;
using ButterflyGarden.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace ButterflyGarden.Game.UI
{
    public sealed class PauseScreen : UIScreen
    {
        protected override void Build()
        {
            Dim(() => Root.Game.Resume());
            var c = MakeCard("Paused", 760, 980, out _, false);
            string[] labels = { "Resume", "Restart", "Settings", "Gardens", "Home" };
            string[] icons = { "play", "restart", "settings", "levels", "home" };
            Color[] colors = { Theme.Green, Theme.Sky, Theme.Purple, Theme.Gold, Theme.Gray };
            Action[] actions =
            {
                () => Root.Game.Resume(),
                () => { Hide(); Root.Game.RequestRestart(); },
                () => Ui.Settings.Show(),
                () => { Hide(); Root.Game.ShowLevels(); },
                () => { Hide(); Root.Game.ShowMenu(); },
            };
            for (int i = 0; i < labels.Length; i++)
            {
                var b = UIKit.Button(c, labels[i], colors[i], actions[i], icons[i], 50);
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0, -90 - i * 160), new Vector2(560, 140));
            }
        }
    }

    public sealed class SettingsScreen : UIScreen
    {
        Slider _music, _sfx;
        Text _tipsLabel, _motionLabel, _hapticsLabel;

        protected override void Build()
        {
            Dim(Hide);
            var c = MakeCard("Settings", 900, 1440, out _);
            _music = MakeSlider(c, "Music", "music", -60, v => Apply());
            _sfx = MakeSlider(c, "Sounds", "sound", -230, v => Apply());
            _tipsLabel = MakeToggle(c, -410, () => { var s = Root.Save.Data.settings; s.tips = !s.tips; Apply(); });
            _motionLabel = MakeToggle(c, -560, () => { var s = Root.Save.Data.settings; s.reducedMotion = !s.reducedMotion; Apply(); });
            _hapticsLabel = MakeToggle(c, -710, () =>
            {
                var s = Root.Save.Data.settings;
                s.haptics = !s.haptics;
                Apply();
                if (s.haptics) Haptics.Medium();
            });

            var note = UIKit.Label(c, "Your progress, gems and boosters are stored locally on this device. Local saves can be edited and are not synced between devices.", 30, Theme.TextLight, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIKit.Place(note.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 300), new Vector2(760, 150));
            var reset = UIKit.Button(c, "Reset progress", Theme.Pink, () =>
                Ui.Confirm.Ask("Reset progress?", "This deletes all levels, gems, boosters and cosmetics on this device.", 0, "Reset", () => Root.ResetProgress()), "restart", 40);
            UIKit.Place((RectTransform)reset.transform, new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(560, 120));
        }

        Slider MakeSlider(RectTransform parent, string label, string icon, float y, Action<float> onChange)
        {
            var row = UIKit.Rect(label, parent);
            UIKit.Place(row, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(780, 140), new Vector2(0.5f, 1f));
            var ic = UIKit.Image(row, "icon_" + icon, Theme.Text, "Icon");
            UIKit.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(80, 80));
            var l = UIKit.Label(row, label, 42, Theme.Text, TextAnchor.MiddleLeft);
            UIKit.Place(l.rectTransform, new Vector2(0, 0.5f), new Vector2(210, 0), new Vector2(200, 80));

            var sRt = UIKit.Rect("Slider", row);
            UIKit.Place(sRt, new Vector2(1, 0.5f), new Vector2(-220, 0), new Vector2(420, 60));
            var bg = UIKit.Image(sRt, "ui_bar", new Color(0.85f, 0.8f, 0.75f), "Bg");
            UIKit.Stretch(bg.rectTransform);
            var fillArea = UIKit.Stretch(UIKit.Rect("FillArea", sRt), 10, 10, 10, 10);
            var fill = UIKit.Image(fillArea, "ui_bar", Theme.Green, "Fill");
            UIKit.Stretch(fill.rectTransform);
            var handleArea = UIKit.Stretch(UIKit.Rect("HandleArea", sRt), 20, 0, 20, 0);
            var handle = UIKit.Image(handleArea, "ui_circle", Color.white, "Handle");
            handle.rectTransform.sizeDelta = new Vector2(80, 80);
            handle.raycastTarget = true;
            var s = sRt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.minValue = 0; s.maxValue = 1;
            s.onValueChanged.AddListener(v => onChange(v));
            bg.raycastTarget = true;
            return s;
        }

        Text MakeToggle(RectTransform parent, float y, Action onClick)
        {
            var b = UIKit.Button(parent, "", Theme.Sky, onClick, "check", 42);
            UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(720, 130), new Vector2(0.5f, 1f));
            var t = UIKit.Label(b.transform, "", 42, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Stretch(t.rectTransform, 110, 10, 20, 0);
            return t;
        }

        static void SetCheck(Text label, bool on)
        {
            var icon = label.transform.parent.Find("Content/Icon");
            if (icon != null) icon.GetComponent<Image>().color = on ? Color.white : new Color(1, 1, 1, 0.2f);
        }

        bool _refreshing;
        void Apply()
        {
            if (_refreshing) return;
            var s = Root.Save.Data.settings;
            s.music = _music.value;
            s.sfx = _sfx.value;
            Root.ApplySettings();
            Root.Save.Save();
            Refresh();
        }

        public override void Refresh()
        {
            _refreshing = true;
            var s = Root.Save.Data.settings;
            _music.value = s.music;
            _sfx.value = s.sfx;
            _tipsLabel.text = "Tutorial tips: " + (s.tips ? "On" : "Off");
            _motionLabel.text = "Reduced motion: " + (s.reducedMotion ? "On" : "Off");
            _hapticsLabel.text = "Vibration: " + (s.haptics ? "On" : "Off");
            SetCheck(_tipsLabel, s.tips);
            SetCheck(_motionLabel, s.reducedMotion);
            SetCheck(_hapticsLabel, s.haptics);
            _refreshing = false;
        }
    }

    public sealed class CompleteScreen : UIScreen
    {
        Text _title, _sub, _gemsText, _breakdown;
        readonly List<Image> _stars = new List<Image>();
        Button _next, _replay, _home;
        Text _nextLabel;
        RectTransform _card;

        protected override void Build()
        {
            Dim();
            _card = MakeCard("Garden in Bloom!", 900, 1180, out _title, false);
            for (int i = 0; i < 3; i++)
            {
                var st = UIKit.Image(_card, "icon_star", Theme.Gold, "Star" + i);
                UIKit.Place(st.rectTransform, new Vector2(0.5f, 1f), new Vector2(-200 + i * 200, i == 1 ? -110 : -150), new Vector2(i == 1 ? 220 : 180, i == 1 ? 220 : 180));
                st.gameObject.AddComponent<Shadow>().effectColor = new Color(0.5f, 0.3f, 0f, 0.4f);
                _stars.Add(st);
            }
            _sub = UIKit.Label(_card, "", 40, Theme.Text);
            UIKit.Place(_sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -360), new Vector2(780, 120));
            var gemRow = UIKit.Image(_card, "ui_round", new Color(0.18f, 0.22f, 0.3f, 0.85f), "GemRow");
            UIKit.Place(gemRow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -470), new Vector2(560, 120));
            var gem = UIKit.Image(gemRow.transform, "gem", Color.white, "Gem");
            UIKit.Place(gem.rectTransform, new Vector2(0, 0.5f), new Vector2(70, 4), new Vector2(110, 110));
            _gemsText = UIKit.Label(gemRow.transform, "", 50, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Stretch(_gemsText.rectTransform, 120, 0, 20, 0);
            _breakdown = UIKit.Label(_card, "", 32, Theme.TextLight, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIKit.Place(_breakdown.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -562), new Vector2(760, 44));
            UIKit.FitText(_breakdown, 22);

            _next = UIKit.Button(_card, "Next garden", Theme.Green, () => Root.Game.NextAfterComplete(), "play", 50);
            UIKit.Place((RectTransform)_next.transform, new Vector2(0.5f, 0f), new Vector2(0, 260), new Vector2(620, 140));
            _nextLabel = _next.GetComponentInChildren<Text>();
            _replay = UIKit.Button(_card, "Replay", Theme.Sky, () => { Hide(); Root.Game.Replay(); }, "restart", 42);
            UIKit.Place((RectTransform)_replay.transform, new Vector2(0.5f, 0f), new Vector2(-160, 95), new Vector2(300, 125));
            _home = UIKit.Button(_card, "Home", Theme.Gray, () => { Hide(); Root.Game.ShowMenu(); }, "home", 42);
            UIKit.Place((RectTransform)_home.transform, new Vector2(0.5f, 0f), new Vector2(160, 95), new Vector2(300, 125));
        }

        public void Present(int stars, int gems, string subtitle, bool daily, string breakdown)
        {
            _title.text = daily ? "Daily Garden Done!" : "Garden in Bloom!";
            _sub.text = subtitle;
            _gemsText.text = gems > 0 ? "+" + gems : "Replay - no gems";
            _breakdown.text = gems > 0 ? breakdown : "";
            _nextLabel.text = daily ? "Back to garden" : "Next garden";
            _replay.gameObject.SetActive(!daily);
            Show();
            StartCoroutine(StarsIn(stars));
        }

        IEnumerator StarsIn(int stars)
        {
            for (int i = 0; i < 3; i++) { _stars[i].rectTransform.localScale = Vector3.zero; _stars[i].color = new Color(0.75f, 0.7f, 0.65f, 0.6f); }
            yield return new WaitForSecondsRealtime(0.25f);
            for (int i = 0; i < 3; i++)
            {
                var st = _stars[i];
                bool earned = i < stars;
                st.color = earned ? Theme.Gold : new Color(0.75f, 0.7f, 0.65f, 0.6f);
                if (earned)
                {
                    UIKit.SoundPitched?.Invoke(Sfx.Star, 1f + i * 0.15f);
                    Haptics.Light();
                }
                yield return Tween.Run(0.3f, t =>
                {
                    st.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, t);
                    st.rectTransform.localRotation = Quaternion.Euler(0, 0, (1f - t) * 140f);
                }, Ease.OutBack, true);
                if (earned) StartCoroutine(UIKit.SparkleBurst(st.rectTransform, _card, 10, Theme.Gold));
            }
        }

        public RectTransform GemAnchor => _gemsText.rectTransform;
    }

    public sealed class DailyRewardScreen : UIScreen
    {
        readonly List<Image> _tiles = new List<Image>();
        readonly List<Text> _tileText = new List<Text>();
        readonly List<Image> _checks = new List<Image>();
        readonly List<Image> _boosterIcons = new List<Image>();
        Button _claim;
        Text _claimLabel, _info;

        protected override void Build()
        {
            Dim(Hide);
            var c = MakeCard("Daily Gift", 960, 1240, out _);
            _info = UIKit.Label(c, "Come back each day for a gift. Missing a day never resets anything.", 32, Theme.TextLight, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIKit.Place(_info.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(820, 90));
            for (int i = 0; i < 7; i++)
            {
                int col = i < 4 ? i : i - 4;
                int row = i < 4 ? 0 : 1;
                float x = -300 + col * 200;
                if (i == 6) x = 200;   // the big day-7 tile spans the last two columns
                var tile = UIKit.Image(c, "ui_button", Theme.Cream, "Day" + (i + 1));
                UIKit.Place(tile.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, -230 - row * 290), new Vector2(i == 6 ? 380 : 180, 260));
                var day = UIKit.Label(tile.transform, "Day " + (i + 1), 34, Theme.Text);
                UIKit.Place(day.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(180, 50));
                var gem = UIKit.Image(tile.transform, "gem", Color.white, "Gem");
                UIKit.Place(gem.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(i == 6 ? -50 : 0, 0), new Vector2(90, 90));
                var bIcon = UIKit.Image(tile.transform, "icon_hint", Theme.Purple, "Booster");
                UIKit.Place(bIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(i == 6 ? 70 : 52, -22), new Vector2(64, 64));
                _boosterIcons.Add(bIcon);
                var amt = UIKit.Label(tile.transform, "", 36, Theme.Text);
                UIKit.Place(amt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(180, 50));
                var check = UIKit.Image(tile.transform, "icon_check", Theme.Green, "Check");
                UIKit.Place(check.rectTransform, new Vector2(1, 1), new Vector2(-30, -30), new Vector2(70, 70));
                _tiles.Add(tile); _tileText.Add(amt); _checks.Add(check);
            }
            _claim = UIKit.Button(c, "Claim", Theme.Green, Claim, "gift", 52);
            UIKit.Place((RectTransform)_claim.transform, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(560, 150));
            _claimLabel = _claim.GetComponentInChildren<Text>();
        }

        void Claim()
        {
            var res = Root.Daily.Claim();
            if (res == null) { Ui.Toast("Already claimed today. See you tomorrow!"); return; }
            Root.Audio.Play(Sfx.Unlock);
            string msg = "+" + res.gems + " gems";
            if (res.entry.booster >= 0) msg += ", +" + res.entry.boosterAmount + " " + BoosterNames.Name((BoosterType)res.entry.booster);
            if (res.cosmeticId != null) msg += ", new look: " + CosmeticCatalog.Get(res.cosmeticId).name;
            Ui.Toast(msg, Theme.Green);
            Ui.FlyGems(Root.Cam.ScreenToWorldPoint(new Vector3(Screen.width / 2f, Screen.height / 2f, 5)), res.gems, Ui.Menu.Gems, null);
            Root.Achievements.Evaluate();
            Refresh();
            Ui.RefreshAll();
        }

        public override void Refresh()
        {
            int claimed = Root.Daily.ClaimCount;
            int cycle = Root.Daily.CycleDay;
            bool can = Root.Daily.CanClaim();
            int cycleStart = claimed - cycle;
            for (int i = 0; i < 7; i++)
            {
                var e = Root.Daily.Preview(i);
                _tileText[i].text = e.gems + (e.cosmetic ? " + look" : "");
                bool done = i < cycle;
                bool today = i == cycle && can;
                _checks[i].gameObject.SetActive(done);
                _tiles[i].color = today ? Theme.Gold : done ? Pal.Hex("#d9f2d0") : Theme.Cream;
                _boosterIcons[i].gameObject.SetActive(e.booster >= 0 || e.cosmetic);
                if (e.booster >= 0) _boosterIcons[i].sprite = ArtLibrary.Get(BoosterNames.Icon((BoosterType)e.booster));
                else if (e.cosmetic) _boosterIcons[i].sprite = ArtLibrary.Get("icon_palette");
            }
            _claim.interactable = can;
            _claim.GetComponent<Image>().color = can ? Theme.Green : Theme.Gray;
            _claimLabel.text = can ? "Claim day " + (cycle + 1) : "Come back tomorrow";
        }
    }

    public static class BoosterNames
    {
        public static string Name(BoosterType t)
        {
            switch (t)
            {
                case BoosterType.Hint: return "Hint";
                case BoosterType.Reveal: return "Reveal";
                case BoosterType.ClearStone: return "Clear Stone";
                default: return "Butterfly Assist";
            }
        }

        public static string Icon(BoosterType t)
        {
            switch (t)
            {
                case BoosterType.Hint: return "icon_hint";
                case BoosterType.Reveal: return "icon_reveal";
                case BoosterType.ClearStone: return "icon_stone";
                default: return "icon_assist";
            }
        }

        public static string Description(BoosterType t)
        {
            switch (t)
            {
                case BoosterType.Hint: return "Highlights a safe butterfly and its flower.";
                case BoosterType.Reveal: return "Shows the full flight of the next solution move.";
                case BoosterType.ClearStone: return "Removes one stone for this attempt.";
                default: return "Guides a chosen butterfly home with legal moves.";
            }
        }
    }

    /// <summary>Scrollable vertical list inside a card.</summary>
    public static class ScrollList
    {
        public static RectTransform Create(RectTransform parent, float spacing)
        {
            var view = UIKit.Stretch(UIKit.Rect("Scroll", parent));
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            var viewport = UIKit.Stretch(UIKit.Rect("Viewport", view));
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0.001f);
            var content = UIKit.Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlHeight = false; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            layout.padding = new RectOffset(4, 4, 14, 30);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30;
            return content;
        }

        public static RectTransform Row(RectTransform content, float height, Color color)
        {
            var img = UIKit.Image(content, "ui_button", color, "Row");
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            img.rectTransform.sizeDelta = new Vector2(0, height);
            return img.rectTransform;
        }
    }

    public sealed class AchievementsScreen : UIScreen
    {
        RectTransform _content;
        Text _summary;

        protected override void Build()
        {
            Dim(Hide);
            var c = MakeCard("Awards", 960, 1500, out _);
            _summary = UIKit.Label(c, "", 36, Theme.TextLight, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIKit.Place(_summary.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(800, 60));
            var area = UIKit.Rect("Area", c);
            UIKit.Stretch(area, 0, 0, 0, 90);
            _content = ScrollList.Create(area, 18);
        }

        public override void Refresh()
        {
            foreach (Transform t in _content) Destroy(t.gameObject);
            int unlocked = 0;
            foreach (var a in AchievementCatalog.All)
            {
                bool done = Root.Achievements.IsUnlocked(a.id);
                if (done) unlocked++;
                var row = ScrollList.Row(_content, 170, done ? Pal.Hex("#e3f5d8") : Theme.Cream);
                var icon = UIKit.Image(row, done ? "icon_trophy" : "icon_star", done ? Theme.Gold : Theme.Gray, "Icon");
                UIKit.Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(80, 4), new Vector2(100, 100));
                var title = UIKit.Label(row, a.title, 40, Theme.Text, TextAnchor.MiddleLeft);
                UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(160, -50), new Vector2(520, 60), new Vector2(0, 0.5f));
                var desc = UIKit.Label(row, a.description, 28, Theme.TextLight, TextAnchor.MiddleLeft, FontStyle.Normal);
                UIKit.Place(desc.rectTransform, new Vector2(0, 1), new Vector2(160, -100), new Vector2(520, 50), new Vector2(0, 0.5f));
                int p = Root.Achievements.Progress(a);
                var barBg = UIKit.Image(row, "ui_bar", new Color(0.85f, 0.8f, 0.75f), "Bar");
                UIKit.Place(barBg.rectTransform, new Vector2(0, 0), new Vector2(160, 30), new Vector2(460, 26), new Vector2(0, 0.5f));
                var fill = UIKit.Image(barBg.transform, "ui_bar", done ? Theme.Green : Theme.Sky, "Fill");
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.06f, p / (float)a.target), 1);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                var reward = UIKit.Label(row, done ? "Earned" : p + "/" + a.target, 32, Theme.Text, TextAnchor.MiddleCenter);
                UIKit.Place(reward.rectTransform, new Vector2(1, 0.5f), new Vector2(-110, 30), new Vector2(200, 50));
                var gem = UIKit.Image(row, "gem", Color.white, "Gem");
                UIKit.Place(gem.rectTransform, new Vector2(1, 0.5f), new Vector2(-160, -30), new Vector2(56, 56));
                var g = UIKit.Label(row, a.gems.ToString(), 34, Theme.GemBlue, TextAnchor.MiddleLeft);
                UIKit.Place(g.rectTransform, new Vector2(1, 0.5f), new Vector2(-70, -30), new Vector2(110, 50));
            }
            _summary.text = unlocked + " of " + AchievementCatalog.All.Count + " awards earned";
        }
    }

    public sealed class CollectionScreen : UIScreen
    {
        RectTransform _content;
        GemCounter _gems;
        int _tab;
        readonly List<Image> _tabs = new List<Image>();

        protected override void Build()
        {
            Dim(Hide);
            var c = MakeCard("Collection", 980, 1560, out _);
            _gems = GemCounter.Create(c);
            UIKit.Place((RectTransform)_gems.transform, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(300, 100));
            string[] names = { "Wings", "Flowers", "Boosters" };
            for (int i = 0; i < 3; i++)
            {
                int tab = i;
                var b = UIKit.Button(c, names[i], Theme.Sky, () => { _tab = tab; Refresh(); }, null, 40);
                UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(-290 + i * 290, -170), new Vector2(270, 110));
                _tabs.Add(b.GetComponent<Image>());
            }
            var area = UIKit.Rect("Area", c);
            UIKit.Stretch(area, 0, 0, 0, 240);
            _content = ScrollList.Create(area, 16);
        }

        protected override void OnShow() { Root.Wallet.Changed += OnGems; }
        protected override void OnHide() { Root.Wallet.Changed -= OnGems; }
        void OnGems(int v, int d) => _gems.Set(v, true);

        public override void Refresh()
        {
            _gems.Set(Root.Wallet.Gems, false);
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].color = i == _tab ? Theme.Pink : Theme.Sky;
            foreach (Transform t in _content) Destroy(t.gameObject);
            if (_tab == 2) { BuildShop(); return; }
            var kind = _tab == 0 ? CosmeticKind.Wings : CosmeticKind.Flower;
            foreach (var def in CosmeticCatalog.All)
            {
                if (def.kind != kind) continue;
                var d = def;
                bool owned = Root.Cosmetics.IsOwned(d.id);
                bool equipped = Root.Cosmetics.Equipped(kind) == d.id;
                var row = ScrollList.Row(_content, 230, equipped ? Pal.Hex("#ffeec8") : Theme.Cream);
                RectTransform art = kind == CosmeticKind.Wings ? UIArt.Butterfly(row, (d.styleIndex + 2) % 6, d.styleIndex, 190) : UIArt.Flower(row, (d.styleIndex + 4) % 6, d.styleIndex, 180);
                UIKit.Place(art, new Vector2(0, 0.5f), new Vector2(130, 4), art.sizeDelta);
                var title = UIKit.Label(row, d.name, 38, Theme.Text, TextAnchor.MiddleLeft);
                UIKit.Place(title.rectTransform, new Vector2(0, 0.5f), new Vector2(250, 30), new Vector2(320, 60), new Vector2(0, 0.5f));
                var desc = UIKit.Label(row, d.description, 26, Theme.TextLight, TextAnchor.UpperLeft, FontStyle.Normal);
                UIKit.Place(desc.rectTransform, new Vector2(0, 0.5f), new Vector2(250, -34), new Vector2(320, 76), new Vector2(0, 0.5f));
                Button b;
                if (equipped) b = UIKit.Button(row, "In use", Theme.Gray, null, null, 38);
                else if (owned) b = UIKit.Button(row, "Equip", Theme.Green, () => { Root.Cosmetics.Equip(d.id); Root.Audio.Play(Sfx.Unlock); Refresh(); }, null, 40);
                else b = UIKit.Button(row, d.cost.ToString(), Theme.Gold, () => Buy(d), null, 40);
                UIKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(240, 120));
                if (!owned)
                {
                    var gem = UIKit.Image(b.transform, "gem", Color.white, "Gem");
                    UIKit.Place(gem.rectTransform, new Vector2(0, 0.5f), new Vector2(46, 4), new Vector2(64, 64));
                }
            }
        }

        void Buy(CosmeticDef d)
        {
            if (!Root.Wallet.CanAfford(d.cost)) { Ui.Toast("You need " + (d.cost - Root.Wallet.Gems) + " more gems. Clear gardens to earn them!"); return; }
            Ui.Confirm.Ask("Unlock " + d.name + "?", d.description, d.cost, "Unlock", () =>
            {
                if (Root.Cosmetics.TryBuy(d.id))
                {
                    Root.Cosmetics.Equip(d.id);
                    Root.Audio.Play(Sfx.Unlock);
                    Root.Achievements.Evaluate();
                    Ui.Toast(d.name + " unlocked!", Theme.Green);
                }
                Refresh();
            });
        }

        void BuildShop()
        {
            foreach (BoosterType t in new[] { BoosterType.Hint, BoosterType.Reveal, BoosterType.ClearStone, BoosterType.Assist })
            {
                var type = t;
                var row = ScrollList.Row(_content, 210, Theme.Cream);
                var icon = UIKit.Image(row, "ui_circle", Theme.Purple, "IconBg");
                UIKit.Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(110, 4), new Vector2(140, 140));
                var ic = UIKit.Image(icon.transform, BoosterNames.Icon(type), Color.white, "Icon");
                UIKit.Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(84, 84));
                var owned = UIKit.Badge(icon.transform, Theme.Green, new Vector2(1, 1), new Vector2(-8, -8), 56);
                owned.text = Root.Boosters.Count(type).ToString();
                var title = UIKit.Label(row, BoosterNames.Name(type), 38, Theme.Text, TextAnchor.MiddleLeft);
                UIKit.Place(title.rectTransform, new Vector2(0, 0.5f), new Vector2(205, 38), new Vector2(360, 56), new Vector2(0, 0.5f));
                var desc = UIKit.Label(row, BoosterNames.Description(type), 26, Theme.TextLight, TextAnchor.UpperLeft, FontStyle.Normal);
                UIKit.Place(desc.rectTransform, new Vector2(0, 0.5f), new Vector2(205, -28), new Vector2(360, 76), new Vector2(0, 0.5f));
                int cost = Root.Boosters.Cost(type);
                var b = UIKit.Button(row, cost.ToString(), Theme.Gold, () =>
                {
                    Ui.Confirm.Ask("Buy " + BoosterNames.Name(type) + "?", BoosterNames.Description(type), cost, "Buy", () =>
                    {
                        if (Root.Boosters.Buy(type)) { Root.Audio.Play(Sfx.Unlock); Ui.Toast("+1 " + BoosterNames.Name(type), Theme.Green); }
                        else Ui.Toast("Not enough gems yet.");
                        Refresh();
                    });
                }, null, 40);
                UIKit.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(-130, 0), new Vector2(220, 120));
                var gem = UIKit.Image(b.transform, "gem", Color.white, "Gem");
                UIKit.Place(gem.rectTransform, new Vector2(0, 0.5f), new Vector2(46, 4), new Vector2(64, 64));
            }
        }
    }

    public sealed class ConfirmDialog : UIScreen
    {
        Text _title, _message, _costText, _yesLabel;
        GameObject _costRow;
        Action _onYes;
        bool _answered;

        protected override void Build()
        {
            Dim(Hide);
            var c = MakeCard("Confirm", 860, 820, out _title);
            _message = UIKit.Label(c, "", 40, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIKit.Place(_message.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(720, 180));
            var row = UIKit.Image(c, "ui_round", new Color(0.18f, 0.22f, 0.3f, 0.85f), "Cost");
            UIKit.Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -290), new Vector2(600, 110));
            var gem = UIKit.Image(row.transform, "gem", Color.white, "Gem");
            UIKit.Place(gem.rectTransform, new Vector2(0, 0.5f), new Vector2(60, 4), new Vector2(96, 96));
            _costText = UIKit.Label(row.transform, "", 50, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Stretch(_costText.rectTransform, 100, 0, 20, 0);
            _costRow = row.gameObject;
            var yes = UIKit.Button(c, "Yes", Theme.Green, () =>
            {
                if (_answered) return;   // double taps cannot confirm twice
                _answered = true;
                var a = _onYes;
                Hide();
                a?.Invoke();
            }, null, 46);
            UIKit.Place((RectTransform)yes.transform, new Vector2(0.5f, 0f), new Vector2(170, 80), new Vector2(320, 130));
            _yesLabel = yes.GetComponentInChildren<Text>();
            var no = UIKit.Button(c, "Cancel", Theme.Gray, Hide, null, 46);
            UIKit.Place((RectTransform)no.transform, new Vector2(0.5f, 0f), new Vector2(-170, 80), new Vector2(320, 130));
        }

        public void Ask(string title, string message, int gemCost, string yesLabel, Action onYes)
        {
            _title.text = title;
            _message.text = message;
            _costRow.SetActive(gemCost > 0);
            _costText.text = gemCost + (gemCost > 0 ? "   (you have " + Root.Wallet.Gems + ")" : "");
            _costText.fontSize = 36;
            _yesLabel.text = yesLabel;
            _onYes = onYes;
            _answered = false;
            Show();
        }
    }

    public sealed class TipPopup : UIScreen
    {
        Text _title, _body;
        RectTransform _art;
        Action _onClose;

        protected override void Build()
        {
            Dim();
            var c = MakeCard("Tip", 880, 900, out _title, false);
            _art = UIKit.Rect("Art", c);
            UIKit.Place(_art, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(260, 220));
            _body = UIKit.Label(c, "", 42, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIKit.Place(_body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(740, 260));
            var ok = UIKit.Button(c, "Got it!", Theme.Green, () => { Hide(); var a = _onClose; _onClose = null; a?.Invoke(); }, "check", 48);
            UIKit.Place((RectTransform)ok.transform, new Vector2(0.5f, 0f), new Vector2(0, 80), new Vector2(460, 140));
        }

        public void Present(string title, string body, string mechanic, Action onClose = null)
        {
            _title.text = title;
            _body.text = body;
            _onClose = onClose;
            foreach (Transform t in _art) Destroy(t.gameObject);
            RectTransform a;
            switch (mechanic)
            {
                case "stone": a = (RectTransform)UIKit.Image(_art, "tile_stone", Color.white, "Stone").transform; break;
                case "breeze": a = (RectTransform)UIKit.Image(_art, "tile_breeze", Color.white, "Breeze").transform; break;
                case "vine": a = (RectTransform)UIKit.Image(_art, "tile_vine", Color.white, "Vine").transform; break;
                case "capacity":
                case "capacity3":
                case "bloom": a = UIArt.Flower(_art, 0, Root.Cosmetics.EquippedDef(CosmeticKind.Flower).styleIndex, 200); break;
                case "booster": a = (RectTransform)UIKit.Image(_art, "icon_hint", Theme.Gold, "Hint").transform; break;
                default: a = UIArt.Butterfly(_art, 2, Root.Cosmetics.EquippedDef(CosmeticKind.Wings).styleIndex, 220); break;
            }
            UIKit.Place(a, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 200));
            Show();
        }
    }

    public sealed class LoadingOverlay : UIScreen
    {
        RectTransform _flower;

        protected override void Build()
        {
            var d = Dim();
            d.color = new Color(0.12f, 0.2f, 0.15f, 0.35f);
            _flower = UIArt.Flower(transform, 0, 0, 220);
            UIKit.Place(_flower, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(220, 220));
            var t = UIKit.Label(transform, "Growing your garden...", 48, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            UIKit.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(900, 90));
        }

        void Update()
        {
            if (_flower) _flower.localRotation = Quaternion.Euler(0, 0, -Time.unscaledTime * 90f);
        }
    }
}
