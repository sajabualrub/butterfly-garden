using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using ButterflyGarden.Core;
using ButterflyGarden.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ButterflyGarden.Game
{
    /// <summary>
    /// Runs gameplay: loads levels (generated off the main thread), turns taps into moves,
    /// runs boosters (validate first, then charge, then apply), and pays rewards on completion.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        public enum Mode { Menu, Loading, Playing, Animating, SelectStone, SelectAssist, Complete }

        public Mode State { get; private set; } = Mode.Menu;
        public GameSession Session { get; private set; }
        public bool IsDaily { get; private set; }
        int _dailyKey;
        int _revealMove = -1;
        bool _deadEndWarned;

        // Streak of successful moves without a bump or undo: each landing climbs a pentatonic scale.
        int _streak;
        static readonly float[] StreakPitch = { 1f, 1.122f, 1.26f, 1.498f, 1.682f, 2f, 2.245f, 2.52f };

        float NextLandingPitch()
        {
            _streak++;
            return StreakPitch[Mathf.Min(_streak - 1, StreakPitch.Length - 1)];
        }

        void MaybePraise()
        {
            if (Session == null || Session.Board.ButterflyCount < 4 || Session.IsComplete) return;
            string word = null; Color color = Theme.Sky;
            switch (_streak)
            {
                case 3: word = "Nice!"; color = Theme.Sky; break;
                case 5: word = "Great!"; color = Theme.Gold; break;
                case 8: word = "Amazing!"; color = Theme.Pink; break;
                case 12: word = "Unstoppable!"; color = Theme.Purple; break;
            }
            if (word == null) return;
            Ui.Praise(word, color);
            R.Audio.Play(Sfx.Praise, 1f, 0.7f);
            Haptics.Light();
        }

        GameRoot R => GameRoot.I;
        UIManager Ui => R.Ui;

        // ----------------------------------------------------------------- navigation

        public void ShowMenu() => Navigate(GoMenu);
        public void ShowLevels() => Navigate(GoLevels);

        /// <summary>Leaving a garden goes through the curtain; menu-to-menu changes stay instant.</summary>
        void Navigate(Action go)
        {
            if (Session != null && !Ui.Transition.Busy)
                Ui.Transition.Run("", () => { go(); Ui.Transition.RequestReveal(); });
            else go();
        }

        void GoMenu()
        {
            EndSession();
            FrameMenuCamera();
            Ui.HidePopups();
            Ui.ShowOnly(Ui.Menu);
            R.Audio.Duck(false);
            State = Mode.Menu;
        }

        void GoLevels()
        {
            EndSession();
            FrameMenuCamera();
            Ui.HidePopups();
            Ui.ShowOnly(Ui.Levels);
            R.Audio.Duck(false);
            State = Mode.Menu;
        }

        void EndSession()
        {
            StopAllCoroutines();
            R.Board.Clear();
            Session = null;
            _revealMove = -1;
            Ui.Hud.HideBanner();
            Ui.Hud.ShowRevealBar(false);
        }

        void FrameMenuCamera()
        {
            R.Feel.SetBase(new Vector3(0, 0, -10), 6f);
        }

        public void Pause()
        {
            if (Session == null || State == Mode.Complete) return;
            Ui.Pause.Show();
            R.Audio.Duck(true);
        }

        public void Resume()
        {
            Ui.Pause.Hide();
            R.Audio.Duck(false);
        }

        // ----------------------------------------------------------------- loading

        public void PlayLevel(int index)
        {
            if (!R.Progress.IsUnlocked(index)) { Ui.Toast("That garden is still locked."); return; }
            if (Ui.Transition.Busy) return;
            IsDaily = false;
            State = Mode.Loading;
            Ui.Transition.Run("Level " + index, () =>
            {
                EndSession();
                Ui.HidePopups();
                StartCoroutine(LoadAndStart(() => LoadDefinition(index)));
            });
        }

        public void PlayDaily()
        {
            if (Ui.Transition.Busy) return;
            if (R.DailyChallenge.CompletedToday) Ui.Toast("Today's garden is done. Play it again just for fun!");
            IsDaily = true;
            _dailyKey = R.DailyChallenge.TodayKey;
            State = Mode.Loading;
            Ui.Transition.Run("Daily Garden", () =>
            {
                EndSession();
                Ui.HidePopups();
                StartCoroutine(LoadAndStart(() => R.DailyChallenge.TodaysLevel()));
            });
        }

        /// <summary>Uses the saved copy of a level if one exists (exact restore), otherwise generates it from its seed.</summary>
        LevelDefinition LoadDefinition(int index)
        {
            var saved = R.Progress.SavedSeed(index);
            if (saved != null && saved.generatorVersion == LevelProvider.GeneratorVersion && !string.IsNullOrEmpty(saved.json))
            {
                try
                {
                    var def = JsonUtility.FromJson<LevelDefinition>(saved.json);
                    if (def != null && def.metrics != null && def.metrics.verified && def.index == index) return def;
                }
                catch (Exception) { /* fall through to regeneration */ }
            }
            if (saved != null && saved.generatorVersion == LevelProvider.GeneratorVersion && index > IntroLevels.Count)
                return R.Levels.Restore(index, saved.seed);
            return R.Levels.GetLevel(index);
        }

        IEnumerator LoadAndStart(Func<LevelDefinition> load)
        {
            Ui.HidePopups();
            State = Mode.Loading;
            LevelDefinition def = null;
            Exception error = null;
            // Generation runs off the main thread while the curtain covers the screen.
            var task = Application.platform == RuntimePlatform.WebGLPlayer ? null : Task.Run(() => load());
            if (task == null) { try { def = load(); } catch (Exception e) { error = e; } }
            else
            {
                while (!task.IsCompleted) yield return null;
                if (task.IsFaulted) error = task.Exception; else def = task.Result;
            }
            FrameStats.Mark("level loaded");
            if (error != null || def == null || !def.metrics.verified)
            {
                Debug.LogError("Level load failed: " + error);
                GoMenu();
                Ui.Transition.RequestReveal();
                Ui.Toast("Could not grow that garden. Please try again.");
                yield break;
            }
            Begin(def);
            Ui.Transition.RequestReveal();
        }

        void Begin(LevelDefinition def)
        {
            FrameStats.Mark("begin level " + def.index);
            Session = new GameSession(def, R.Config.freeUndosPerLevel);
            _deadEndWarned = false;
            _streak = 0;
            _lastInput = Time.unscaledTime;
            R.Audio.Duck(false);
            if (!IsDaily) R.Progress.RememberSeed(def, JsonUtility.ToJson(def));
            R.Board.Build(Session, R.Cosmetics.EquippedDef(CosmeticKind.Wings).styleIndex, R.Cosmetics.EquippedDef(CosmeticKind.Flower).styleIndex);
            FrameBoardCamera(def.width, def.height);
            Ui.ShowOnly(Ui.Hud);
            State = Mode.Playing;
            Ui.Hud.Refresh();
            if (def.isChallenge) Ui.Hud.ShowIntro(def.name, "Challenge garden - bonus gems!");
            MaybeShowTip(def);
            if (!IsDaily) Prefetch(def.index + 1);
        }

        void Prefetch(int index)
        {
            if (index <= IntroLevels.Count || R.Levels.IsCached(index) || Application.platform == RuntimePlatform.WebGLPlayer) return;
            var levels = R.Levels;
            Task.Run(() => levels.GetLevel(index));
        }

        void FrameBoardCamera(int w, int h)
        {
            float aspect = R.Cam.aspect;
            bool portrait = aspect < 0.8f;
            float usable = portrait ? 0.6f : 0.62f;
            float sizeW = (w + 0.9f) / (2f * aspect * (portrait ? 1f : 0.55f));
            float sizeH = (h + 0.9f) / (2f * usable);
            float size = Mathf.Max(4.2f, Mathf.Max(sizeW, sizeH));
            R.Feel.SetBase(new Vector3(0, -0.035f * size * 2f, -10), size);
        }

        void MaybeShowTip(LevelDefinition def)
        {
            if (!R.Save.Data.settings.tips || IsDaily) return;
            string key = def.isIntro ? "tip:intro" + def.index : string.IsNullOrEmpty(def.newMechanic) ? null : "tip:" + def.newMechanic;
            if (key != null && !string.IsNullOrEmpty(def.tip) && !R.Progress.TipSeen(key))
            {
                R.Progress.MarkTip(key);
                Ui.Tip.Present(def.isIntro ? def.name : "Something new!", def.tip, def.newMechanic, () => MaybeShowBoosterTip(def));
                return;
            }
            MaybeShowBoosterTip(def);
        }

        void MaybeShowBoosterTip(LevelDefinition def)
        {
            if (def.index >= 5 && !R.Progress.TipSeen("tip:boosters") && R.Save.Data.settings.tips)
            {
                R.Progress.MarkTip("tip:boosters");
                Ui.Tip.Present("Helpful boosters", "Stuck? Undo is free a few times per garden. Hints point to a safe butterfly. You start with a few boosters, and more can be earned with gems.", "booster");
            }
        }

        // ----------------------------------------------------------------- input

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) OnBack();

            if (Session == null || Ui.AnyPopupOpen) return;
            if (State != Mode.Playing && State != Mode.SelectStone && State != Mode.SelectAssist) return;
            IdleNudge();
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;
            _lastInput = Time.unscaledTime;
            Vector2 screen = pointer.position.ReadValue();
            if (PointerOverUi(screen)) return;
            Vector3 world = R.Cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10));
            HandleTap(world);
        }

        float _lastInput, _nextNudge;

        /// <summary>
        /// After 10 s without a tap, butterflies that can fly right now give a little hop every few
        /// seconds: it shows what is tappable without revealing which move is safe.
        /// </summary>
        void IdleNudge()
        {
            float now = Time.unscaledTime;
            if (State != Mode.Playing || now - _lastInput < 10f || now < _nextNudge) return;
            _nextNudge = now + 4f;
            var b = Session.Board;
            for (int i = 0; i < b.ButterflyCount; i++)
            {
                if (!Session.State.IsWaiting(i) || !Session.Preview(i).Legal) continue;
                var v = R.Board.ButterflyAt(i);
                if (v == null) continue;
                v.Squash(0.86f, 1.16f);
                v.FlapBurst();
            }
        }

        static readonly List<RaycastResult> Hits = new List<RaycastResult>();
        static bool PointerOverUi(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screen };
            Hits.Clear();
            es.RaycastAll(data, Hits);
            return Hits.Count > 0;
        }

        void OnBack()
        {
            if (Ui.Confirm.IsOpen) { Ui.Confirm.Hide(); return; }
            if (Ui.AnyPopupOpen) { Ui.HidePopups(); return; }
            if (State == Mode.SelectStone || State == Mode.SelectAssist) { CancelTargeting(); return; }
            if (Session != null) Pause();
            else if (Ui.Levels.IsOpen) ShowMenu();
        }

        public void HandleTap(Vector3 world)
        {
            R.Board.TapRipple(world);
            int cell = R.Board.CellAt(world);
            if (State == Mode.SelectStone)
            {
                if (cell >= 0 && Session.Board.Tiles[cell] == TileKind.Stone) ConfirmClearStone(cell);
                else Ui.Toast("Tap one of the stones.");
                return;
            }
            int b = ButterflyNear(world, cell);
            if (b < 0) return;
            if (State == Mode.SelectAssist) { RunAssistOn(b); return; }
            TapButterfly(b);
        }

        int ButterflyNear(Vector3 world, int cell)
        {
            var board = Session.Board;
            if (cell >= 0)
            {
                int b = board.ButterflyAt[cell];
                if (b >= 0 && Session.State.IsWaiting(b)) return b;
            }
            int best = -1;
            float bestD = 0.6f;
            for (int i = 0; i < board.ButterflyCount; i++)
            {
                if (!Session.State.IsWaiting(i)) continue;
                float d = Vector3.Distance(R.Board.CellWorld(board.BCell[i]), world);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Public for automated play-testing: attempts the move for butterfly <paramref name="b"/>.</summary>
        public bool TapButterfly(int b)
        {
            if (Session == null || State != Mode.Playing) return false;
            ClearHints();
            R.Audio.Play(Sfx.Tap, 1f + UnityEngine.Random.Range(-0.04f, 0.04f), 0.6f);
            var path = new List<int>();
            var m = Session.TryMove(b, path);
            StartCoroutine(m.Legal ? AnimateLegal(m, path) : AnimateBlocked(m, path));
            return m.Legal;
        }

        IEnumerator AnimateLegal(MoveResult m, List<int> path)
        {
            State = Mode.Animating;
            Ui.Hud.Refresh();
            FrameStats.Mark("move");
            yield return R.Board.AnimateMove(m, path, Session.State, NextLandingPitch());
            FrameStats.Mark("after move (solvability check)");
            MaybePraise();
            AfterMove();
            FrameStats.Mark("idle");
        }

        IEnumerator AnimateBlocked(MoveResult m, List<int> path)
        {
            State = Mode.Animating;
            _streak = 0;
            yield return R.Board.AnimateBlocked(m, path);
            State = Mode.Playing;
            if (m.Reason == BlockReason.Flower && !R.Progress.TipSeen("tip:wrongflower") && R.Save.Data.settings.tips)
            {
                R.Progress.MarkTip("tip:wrongflower");
                Ui.Toast("Other flowers block the way until they are full.");
            }
        }

        void AfterMove()
        {
            Ui.Hud.Refresh();
            if (Session.IsComplete) { StartCoroutine(CompleteRoutine()); return; }
            State = Mode.Playing;
            if (!_deadEndWarned && !Session.IsSolvableNow())
            {
                _deadEndWarned = true;
                Ui.Toast("This garden is tangled now. Undo a move or restart.", Theme.Pink, 3f);
                StartCoroutine(PulseUndo());
            }
        }

        IEnumerator PulseUndo()
        {
            yield return null;
        }

        // ----------------------------------------------------------------- completion

        IEnumerator CompleteRoutine()
        {
            State = Mode.Complete;
            R.Audio.Duck(true);
            yield return new WaitForSeconds(0.25f);
            FrameStats.Mark("praise perfect");
            if (!IsDaily && !Session.Outcome().UsedHelp) { Ui.Praise("Perfect!", Theme.Gold); R.Audio.Play(Sfx.Praise, 1.12f, 0.7f); }
            FrameStats.Mark("celebrate");
            yield return R.Board.Celebrate();
            FrameStats.Mark("complete rewards + screen");
            Vector3 center = R.Board.transform.position;
            if (IsDaily)
            {
                int gems = R.DailyChallenge.Complete(_dailyKey);
                R.Achievements.Evaluate();
                Ui.Complete.Present(3, gems, gems > 0 ? "A new daily garden blooms tomorrow." : "Already rewarded today - thanks for playing!", true, "");
                if (gems > 0) Ui.FlyGems(center, gems, Ui.Hud.Gems, null);
            }
            else
            {
                var res = R.Progress.Complete(Session.Outcome());
                string sub = res.stars == 3 ? "Perfect! No help needed." : res.stars == 2 ? "Lovely work!" : "Garden complete!";
                string breakdown = "";
                if (res.milestoneGems > 0) breakdown += "includes milestone bonus +" + res.milestoneGems;
                if (res.challengeGems > 0) breakdown += (breakdown.Length > 0 ? ", " : "includes ") + "challenge bonus +" + res.challengeGems;
                Ui.Complete.Present(res.stars, res.gemsAwarded, sub, false, breakdown);
                if (res.gemsAwarded > 0) Ui.FlyGems(center, res.gemsAwarded, Ui.Hud.Gems, null);
                Prefetch(Session.Level.index + 1);
            }
        }

        public void NextAfterComplete()
        {
            FrameStats.Mark("next garden pressed");
            Ui.Complete.Hide();
            if (IsDaily || Session == null) { ShowMenu(); return; }
            int next = Mathf.Min(Session.Level.index + 1, R.Progress.NextLevel);
            PlayLevel(next);
        }

        public void Replay()
        {
            if (Session == null) return;
            if (IsDaily) PlayDaily(); else PlayLevel(Session.Level.index);
        }

        // ----------------------------------------------------------------- restart & undo

        public void RequestRestart()
        {
            if (Session == null || State == Mode.Animating || State == Mode.Complete) return;
            if (Session.Moves == 0) { Restart(); return; }
            Ui.Confirm.Ask("Restart garden?", "All butterflies return to their starting spots. Restarting is always free.", 0, "Restart", Restart);
        }

        public void Restart()
        {
            if (Session == null) return;
            CancelTargeting();
            ClearHints();
            Session.Restart();
            _deadEndWarned = false;
            _streak = 0;
            R.Board.Build(Session, R.Cosmetics.EquippedDef(CosmeticKind.Wings).styleIndex, R.Cosmetics.EquippedDef(CosmeticKind.Flower).styleIndex);
            State = Mode.Playing;
            Ui.Hud.Refresh();
        }

        public void Undo()
        {
            if (Session == null || State != Mode.Playing) return;
            if (!Session.CanUndo) { Ui.Toast("Nothing to undo yet."); return; }
            if (Session.NextUndoFree) { DoUndo(); return; }
            int cost = R.Boosters.UndoCost;
            if (!R.Wallet.CanAfford(cost)) { Ui.Toast("Free undos used. You can always restart for free."); return; }
            Ui.Confirm.Ask("Extra undo?", "Your free undos for this garden are used up.", cost, "Undo", () =>
            {
                if (Session != null && Session.CanUndo && State == Mode.Playing && R.Boosters.PayUndo()) DoUndo();
            });
        }

        void DoUndo()
        {
            ClearHints();
            ulong before = Session.State.Remaining;
            if (!Session.Undo()) return;
            int b = Rules.TrailingZeros(Session.State.Remaining & ~before);
            _deadEndWarned = false;
            _streak = 0;
            StartCoroutine(UndoRoutine(b));
        }

        IEnumerator UndoRoutine(int b)
        {
            State = Mode.Animating;
            Ui.Hud.Refresh();
            yield return R.Board.AnimateUndo(b, Session.State);
            State = Mode.Playing;
            Ui.Hud.Refresh();
        }

        // ----------------------------------------------------------------- boosters

        /// <summary>Charges for a booster (inventory first; gems only after the player confirms), then applies it.</summary>
        void PayFor(BoosterType type, Action apply)
        {
            var plan = R.Boosters.PlannedPayment(type);
            if (plan == PayMethod.Inventory)
            {
                if (R.Boosters.Consume(type, false) == PayMethod.Inventory) AfterPay(apply);
                return;
            }
            int cost = R.Boosters.Cost(type);
            if (plan == PayMethod.Gems)
            {
                Ui.Confirm.Ask("Use " + BoosterNames.Name(type) + "?", BoosterNames.Description(type), cost, "Use", () =>
                {
                    if (Session == null) return;
                    if (R.Boosters.Consume(type, true) == PayMethod.Gems) AfterPay(apply);
                    else Ui.Toast("Not enough gems.");
                });
                return;
            }
            Ui.Toast(BoosterNames.Name(type) + " costs " + cost + " gems. Clear gardens to earn more!");
        }

        void AfterPay(Action apply)
        {
            apply();
            R.Achievements.Evaluate();
            Ui.Hud.Refresh();
        }

        bool ReadyForBooster()
        {
            if (Session == null) return false;
            if (State == Mode.SelectStone || State == Mode.SelectAssist) CancelTargeting();
            if (State != Mode.Playing) { Ui.Toast("Wait for the butterflies to settle."); return false; }
            return true;
        }

        public void UseHint()
        {
            if (!ReadyForBooster()) return;
            var h = Session.FindSafeMove();
            if (h.deadEnd) { Ui.Toast("No safe move from here. Undo or restart first - no charge.", Theme.Pink); return; }
            if (!h.available) return;
            PayFor(BoosterType.Hint, () =>
            {
                Session.HintsUsed++;
                R.Audio.Play(Sfx.Hint);
                R.Board.ShowHint(h.butterfly, h.flower, h.path, false);
            });
        }

        public void UseReveal()
        {
            if (!ReadyForBooster()) return;
            var h = Session.FindSafeMove();
            if (h.deadEnd) { Ui.Toast("No safe move from here. Undo or restart first - no charge.", Theme.Pink); return; }
            if (!h.available) return;
            PayFor(BoosterType.Reveal, () =>
            {
                Session.RevealsUsed++;
                R.Audio.Play(Sfx.Hint, 0.9f);
                R.Board.ShowHint(h.butterfly, h.flower, h.path, true);
                _revealMove = h.butterfly;
                Ui.Hud.ShowRevealBar(true);
            });
        }

        public void PlayRevealedMove()
        {
            int b = _revealMove;
            ClearHints();
            if (b >= 0 && Session != null && Session.State.IsWaiting(b)) TapButterfly(b);
        }

        public void ClearHints()
        {
            _revealMove = -1;
            R.Board.ClearHint();
            Ui.Hud.ShowRevealBar(false);
        }

        public void UseClearStone()
        {
            if (!ReadyForBooster()) return;
            if (!Session.HasStones) { Ui.Toast("No stones in this garden."); return; }
            ClearHints();
            State = Mode.SelectStone;
            R.Board.HighlightStones(true);
            Ui.Hud.ShowBanner("Tap a stone to clear it");
        }

        void ConfirmClearStone(int cell)
        {
            CancelTargeting();
            PayFor(BoosterType.ClearStone, () =>
            {
                if (Session.ClearStone(cell)) StartCoroutine(R.Board.AnimateStoneCleared(cell));
            });
        }

        public void UseAssist()
        {
            if (!ReadyForBooster()) return;
            if (!Session.IsSolvableNow()) { Ui.Toast("No safe route from here. Undo or restart first - no charge.", Theme.Pink); return; }
            ClearHints();
            State = Mode.SelectAssist;
            Ui.Hud.ShowBanner("Tap a butterfly to guide it home");
        }

        void RunAssistOn(int b)
        {
            var plan = Session.AssistPlan(b);
            if (plan == null)
            {
                Ui.Toast("That butterfly has no safe route yet. Try another one - no charge.");
                return;
            }
            CancelTargeting();
            PayFor(BoosterType.Assist, () =>
            {
                Session.AssistsUsed++;
                StartCoroutine(RunPlan(plan));
            });
        }

        IEnumerator RunPlan(List<int> plan)
        {
            State = Mode.Animating;
            foreach (int b in plan)
            {
                var path = new List<int>();
                var m = Session.TryMove(b, path);
                if (!m.Legal) break;   // cannot happen: the plan was verified, but never force an illegal move
                Ui.Hud.Refresh();
                yield return R.Board.AnimateMove(m, path, Session.State, NextLandingPitch());
            }
            AfterMove();
        }

        public void CancelTargeting()
        {
            if (State == Mode.SelectStone || State == Mode.SelectAssist) State = Mode.Playing;
            R.Board.HighlightStones(false);
            Ui.Hud.HideBanner();
        }
    }
}
