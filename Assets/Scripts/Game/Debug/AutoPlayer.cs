using System.Collections;
using System.Text;
using ButterflyGarden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ButterflyGarden.Game
{
    /// <summary>
    /// Play-testing driver used in the editor. It plays the real running game through the same
    /// tap path as a player (world position → cell → move), presses real UI buttons, exercises
    /// every booster and the confirm dialogs, and logs what happened. Add it to any GameObject
    /// in play mode; it removes itself when done.
    /// </summary>
    public sealed class AutoPlayer : MonoBehaviour
    {
        public int Levels = 12;
        public bool ExerciseBoosters = true;
        public readonly StringBuilder Log = new StringBuilder();
        public bool Done { get; private set; }
        public int Failures { get; private set; }
        public static AutoPlayer Last;

        GameRoot R => GameRoot.I;

        void Start() { Last = this; StartCoroutine(Run()); }

        void Fail(string msg) { Failures++; Log.AppendLine("FAIL: " + msg); Debug.LogError("[AutoPlayer] " + msg); }

        IEnumerator WaitPlaying(float timeout = 20f)
        {
            float t = 0;
            while (t < timeout)
            {
                if (R.Ui.Tip.IsOpen) Press("Canvas/SafeArea/Popups/Tip/CardHolder/PanelShadow/Panel/Content/Button");
                if (R.Ui.DailyReward.IsOpen) R.Ui.DailyReward.Hide();
                if (R.Game.Session != null && R.Game.State == GameController.Mode.Playing && !R.Ui.AnyPopupOpen) yield break;
                t += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                yield return null;
            }
            Fail("Timed out waiting for Playing (state " + R.Game.State + ")");
        }

        IEnumerator WaitSettled()
        {
            float t = 0;
            while (R.Game.State == GameController.Mode.Animating && t < 15f) { t += Mathf.Min(Time.unscaledDeltaTime, 0.1f); yield return null; }
            yield return null;
        }

        static void Press(string path)
        {
            var go = GameObject.Find(path);
            if (go != null) go.GetComponent<Button>().onClick.Invoke();
        }

        void ConfirmYes()
        {
            if (!R.Ui.Confirm.IsOpen) { Fail("Expected a confirm dialog"); return; }
            Press("Canvas/SafeArea/Popups/Confirm/CardHolder/PanelShadow/Panel/Content/Button");
        }

        void TapButterfly(int b)
        {
            var s = R.Game.Session;
            R.Game.HandleTap(R.Board.CellWorld(s.Board.BCell[b]) + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.2f, 0.2f), 0));
        }

        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            R.Ui.HidePopups();
            int start = R.Progress.NextLevel;
            R.Game.PlayLevel(start);
            for (int n = 0; n < Levels; n++)
            {
                yield return WaitPlaying();
                var s = R.Game.Session;
                if (s == null) { Fail("No session"); break; }
                int level = s.Level.index;
                int gemsBefore = R.Wallet.Gems;
                float t0 = Time.realtimeSinceStartup;
                int blockedTried = 0, guard = 0;
                bool usedBooster = false;

                while (!s.IsComplete && guard++ < 200)
                {
                    yield return WaitPlaying();
                    // Occasionally tap a blocked butterfly and check nothing changes.
                    if (blockedTried < 2)
                    {
                        for (int i = 0; i < s.Board.ButterflyCount; i++)
                        {
                            if (!s.State.IsWaiting(i) || s.Preview(i).Legal) continue;
                            var before = s.State.Clone();
                            int movesBefore = s.Moves;
                            TapButterfly(i);
                            if (!s.State.SameAs(before) || s.Moves != movesBefore) Fail("Blocked move changed state on level " + level);
                            blockedTried++;
                            yield return WaitSettled();
                            break;
                        }
                    }

                    if (ExerciseBoosters && !usedBooster && n % 4 == 1 && s.Moves >= 1)
                    {
                        usedBooster = true;
                        yield return ExerciseUndo(s, level);
                        continue;
                    }
                    if (ExerciseBoosters && !usedBooster && n % 4 == 2)
                    {
                        usedBooster = true;
                        yield return ExerciseHintAndReveal(s, level);
                        continue;
                    }
                    if (ExerciseBoosters && !usedBooster && n % 4 == 3)
                    {
                        usedBooster = true;
                        yield return ExerciseAssistAndStone(s, level);
                        continue;
                    }

                    var h = s.FindSafeMove();
                    if (!h.available) { Fail("No safe move on level " + level + " at move " + s.Moves); break; }
                    TapButterfly(h.butterfly);
                    yield return WaitSettled();
                }

                float waited = 0;
                while (!R.Ui.Complete.IsOpen && waited < 10f) { waited += Mathf.Min(Time.unscaledDeltaTime, 0.1f); yield return null; }
                if (!R.Ui.Complete.IsOpen) { Fail("Completion screen did not appear on level " + level); break; }
                yield return new WaitForSecondsRealtime(1.2f);
                int gained = R.Wallet.Gems - gemsBefore;
                Log.AppendLine($"Level {level} '{s.Level.name}' {s.Level.width}x{s.Level.height} butterflies={s.Board.ButterflyCount} moves={s.Moves} undos={s.UndosUsed} hints={s.HintsUsed} reveals={s.RevealsUsed} assists={s.AssistsUsed} stones={s.StonesCleared} stars={R.Progress.Stars(level)} gems+={gained} time={Time.realtimeSinceStartup - t0:0.0}s");
                if (R.Progress.NextLevel <= level) Fail("Next level not unlocked after " + level);
                Press("Canvas/SafeArea/Popups/Complete/CardHolder/PanelShadow/Panel/Content/Button");
            }
            Log.AppendLine("Gems at end: " + R.Wallet.Gems + ", failures: " + Failures);
            Debug.Log("[AutoPlayer]\n" + Log);
            Done = true;
        }

        IEnumerator ExerciseUndo(GameSession s, int level)
        {
            // Free undo restores state exactly.
            var before = s.State.Clone();
            var h = s.FindSafeMove();
            TapButterfly(h.butterfly);
            yield return WaitSettled();
            if (s.IsComplete) yield break;
            int free = s.FreeUndosLeft;
            R.Game.Undo();
            yield return WaitSettled();
            if (!s.State.SameAs(before)) Fail("Undo did not restore state on level " + level);
            if (s.FreeUndosLeft != free - 1) Fail("Free undo count wrong on level " + level);
            Log.AppendLine("  undo ok on level " + level);
        }

        IEnumerator ExerciseHintAndReveal(GameSession s, int level)
        {
            int hints = R.Boosters.Count(BoosterType.Hint);
            int gems = R.Wallet.Gems;
            R.Game.UseHint();
            yield return null;
            if (hints > 0)
            {
                if (R.Boosters.Count(BoosterType.Hint) != hints - 1) Fail("Hint did not consume inventory");
                // Balance may rise (first-booster award) but must never drop.
                if (R.Wallet.Gems < gems) Fail("Hint charged gems while inventory was available");
            }
            else if (R.Ui.Confirm.IsOpen) { ConfirmYes(); yield return null; if (R.Wallet.Gems > gems - R.Boosters.Cost(BoosterType.Hint) + 5) Fail("Hint gem charge wrong"); }

            int reveals = R.Boosters.Count(BoosterType.Reveal);
            gems = R.Wallet.Gems;
            R.Game.UseReveal();
            yield return null;
            if (reveals == 0 && R.Ui.Confirm.IsOpen) ConfirmYes();
            yield return null;
            int remaining = s.RemainingButterflies;
            R.Game.PlayRevealedMove();
            yield return WaitSettled();
            if (s.RemainingButterflies != remaining - 1) Fail("Revealed move did not play on level " + level);
            if (!s.IsSolvableNow()) Fail("Revealed move led to a dead end on level " + level);
            Log.AppendLine("  hint + reveal ok on level " + level);
        }

        IEnumerator ExerciseAssistAndStone(GameSession s, int level)
        {
            if (s.HasStones && (R.Boosters.Count(BoosterType.ClearStone) > 0 || R.Wallet.CanAfford(R.Boosters.Cost(BoosterType.ClearStone))))
            {
                int cell = -1;
                for (int c = 0; c < s.Board.Tiles.Length; c++) if (s.Board.Tiles[c] == TileKind.Stone) { cell = c; break; }
                R.Game.UseClearStone();
                yield return null;
                R.Game.HandleTap(R.Board.CellWorld(cell));
                yield return null;
                if (R.Ui.Confirm.IsOpen) ConfirmYes();
                yield return new WaitForSecondsRealtime(0.5f);
                if (s.Board.Tiles[cell] != TileKind.Grass) Fail("Stone not cleared on level " + level);
                if (!s.IsSolvableNow()) Fail("Clearing a stone broke solvability on level " + level);
                Log.AppendLine("  clear stone ok on level " + level);
            }
            // Assist the butterfly with the longest prerequisite chain.
            int target = -1;
            for (int i = 0; i < s.Board.ButterflyCount; i++)
                if (s.State.IsWaiting(i) && !s.Preview(i).Legal && s.AssistPlan(i) != null) { target = i; break; }
            if (target < 0)
                for (int i = 0; i < s.Board.ButterflyCount; i++) if (s.State.IsWaiting(i)) { target = i; break; }
            int assists = R.Boosters.Count(BoosterType.Assist);
            int gemsBefore = R.Wallet.Gems;
            bool affordable = assists > 0 || R.Wallet.CanAfford(R.Boosters.Cost(BoosterType.Assist));
            var stateBefore = s.State.Clone();
            R.Game.UseAssist();
            yield return null;
            TapButterfly(target);
            yield return null;
            if (assists == 0 && affordable && R.Ui.Confirm.IsOpen) ConfirmYes();
            yield return null;
            yield return WaitSettled();
            if (!affordable)
            {
                // The player cannot pay: nothing may change and nothing may be charged.
                if (R.Ui.Confirm.IsOpen) Fail("Confirm shown although the assist is unaffordable");
                if (!s.State.SameAs(stateBefore) || R.Wallet.Gems != gemsBefore) Fail("Unaffordable assist changed the game on level " + level);
                Log.AppendLine("  assist correctly refused (not enough gems) on level " + level);
                yield break;
            }
            if (s.State.IsWaiting(target)) Fail("Assist did not bring butterfly home on level " + level);
            if (assists == 0 && R.Wallet.Gems > gemsBefore - R.Boosters.Cost(BoosterType.Assist) + 5) Fail("Assist gem charge wrong on level " + level);
            Log.AppendLine("  assist ok on level " + level + (assists == 0 ? " (paid with gems)" : " (inventory)"));
        }
    }
}
