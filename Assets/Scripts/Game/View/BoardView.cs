using System;
using System.Collections;
using System.Collections.Generic;
using ButterflyGarden.Core;
using ButterflyGarden.Game.Art;
using UnityEngine;

namespace ButterflyGarden.Game
{
    /// <summary>Renders a <see cref="GameSession"/> and animates its moves. Holds no game rules.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        GameSession _session;
        Board _board;
        int _w, _h;
        Vector3 _origin;
        readonly List<ButterflyView> _butterflies = new List<ButterflyView>();
        readonly List<FlowerView> _flowers = new List<FlowerView>();
        readonly Dictionary<int, SpriteRenderer> _stones = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer[]> _vines = new Dictionary<int, SpriteRenderer[]>();
        readonly List<SpriteRenderer> _breezes = new List<SpriteRenderer>();
        readonly List<GameObject> _hintObjects = new List<GameObject>();
        int[] _landedAt;
        Transform _tiles, _pieces, _fx;
        public bool ReducedMotion;
        public event Action<Sfx, float> Sound;
        public FxPool Fx;
        public CameraFeel Feel;

        public int Width => _w;
        public int Height => _h;
        public ButterflyView ButterflyAt(int i) => i >= 0 && i < _butterflies.Count ? _butterflies[i] : null;
        public FlowerView FlowerAt(int i) => i >= 0 && i < _flowers.Count ? _flowers[i] : null;

        public void Clear()
        {
            StopAllCoroutines();
            Fx?.ClearAll();
            foreach (Transform c in transform) Destroy(c.gameObject);
            _butterflies.Clear(); _flowers.Clear(); _stones.Clear(); _vines.Clear(); _breezes.Clear(); _hintObjects.Clear();
            _session = null;
        }

        public void Build(GameSession session, int wingStyle, int flowerStyle)
        {
            Clear();
            _session = session;
            _board = session.Board;
            _w = _board.Width; _h = _board.Height;
            _origin = new Vector3(-(_w - 1) / 2f, -(_h - 1) / 2f, 0);
            _tiles = new GameObject("Tiles").transform; _tiles.SetParent(transform, false);
            _pieces = new GameObject("Pieces").transform; _pieces.SetParent(transform, false);
            _fx = new GameObject("Effects").transform; _fx.SetParent(transform, false);

            var shadow = SpriteUtil.Make("BoardShadow", _tiles, "ui_shadow", SortOrder.BoardShadow, new Color(0.05f, 0.2f, 0.05f, 0.55f));
            shadow.drawMode = SpriteDrawMode.Sliced;
            shadow.size = new Vector2(_w + 1.4f, _h + 1.4f);
            shadow.transform.localPosition = new Vector3(0.06f, -0.12f, 0);
            shadow.transform.localScale = Vector3.one;

            BuildTiles();

            for (int f = 0; f < _board.FlowerCount; f++)
            {
                var fv = FlowerView.Create(_pieces, f, _board.FColor[f], _board.FCap[f], flowerStyle);
                fv.transform.localPosition = CellLocal(_board.FCell[f]);
                fv.SetFill(0, false);
                _flowers.Add(fv);
            }
            _landedAt = new int[_board.ButterflyCount];
            for (int i = 0; i < _board.ButterflyCount; i++)
            {
                _landedAt[i] = -1;
                var bv = ButterflyView.Create(_pieces, i, _board.BColor[i], wingStyle, 0.92f);
                _butterflies.Add(bv);
            }
            SyncToState(session.State, false);
            StartCoroutine(IntroAnimation());
        }

        void BuildTiles()
        {
            var borderColor = Pal.Hex("#3f7d3c");
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    int cell = _board.Idx(x, y);
                    var pos = CellLocal(cell);
                    var kind = _board.Tiles[cell];
                    if (kind == TileKind.Void)
                    {
                        var hedge = SpriteUtil.Make("Hedge", _tiles, "tile_hedge", SortOrder.Hedge + (_h - y), null, 1.12f);
                        hedge.transform.localPosition = pos + new Vector3(0, 0.04f, 0);
                        continue;
                    }
                    var border = SpriteUtil.Make("Border", _tiles, "tile_border", SortOrder.TileBorder, borderColor, 1.16f);
                    border.transform.localPosition = pos;
                    bool alt = (x + y) % 2 == 0;
                    var grass = SpriteUtil.Make("Grass", _tiles, "tile_grass", SortOrder.Tile, alt ? Color.white : new Color(0.95f, 0.98f, 0.93f), 1.02f);
                    grass.transform.localPosition = pos;

                    if (kind == TileKind.Grass && _board.FlowerAt[cell] < 0 && _board.ButterflyAt[cell] < 0 && Pal.Hash(x * 3.1f, y * 7.7f) > 0.72f)
                    {
                        var deco = SpriteUtil.Make("Decor", _tiles, "bg_flower_small", SortOrder.TileDecor, Pal.Hash(x, y) > 0.5f ? Color.white : Pal.Hex("#ffd6e2"), 0.22f);
                        deco.transform.localPosition = pos + new Vector3(Pal.Hash(y, x) * 0.5f - 0.25f, Pal.Hash(x + 1, y) * 0.5f - 0.25f, 0);
                    }

                    if (kind == TileKind.Stone)
                    {
                        var st = SpriteUtil.Make("Stone", _tiles, "tile_stone", SortOrder.Obstacle, null, 0.95f);
                        st.transform.localPosition = pos;
                        _stones[cell] = st;
                    }
                    else if (kind == TileKind.Breeze)
                    {
                        var br = SpriteUtil.Make("Breeze", _tiles, "tile_breeze", SortOrder.Obstacle, null, 0.92f);
                        br.transform.localPosition = pos;
                        br.transform.localRotation = Quaternion.Euler(0, 0, -90f * _board.Param[cell]);
                        _breezes.Add(br);
                    }
                    else if (kind == TileKind.Vine)
                    {
                        var vine = SpriteUtil.Make("Vine", _tiles, "tile_vine", SortOrder.Obstacle, null, 0.96f);
                        vine.transform.localPosition = pos;
                        var bud = SpriteUtil.Make("Bud", _tiles, "vine_bud", SortOrder.Obstacle + 1, ArtLibrary.PuzzleColor(_board.Param[cell]), 0.42f);
                        bud.transform.localPosition = pos + new Vector3(0.18f, 0.18f, 0);
                        _vines[cell] = new[] { vine, bud };
                    }
                }
        }

        IEnumerator IntroAnimation()
        {
            if (ReducedMotion) yield break;
            foreach (var f in _flowers) f.transform.localScale = Vector3.zero;
            foreach (var b in _butterflies) b.transform.localScale = Vector3.zero;
            var all = new List<Transform>();
            foreach (var f in _flowers) all.Add(f.transform);
            foreach (var b in _butterflies) all.Add(b.transform);
            for (int i = 0; i < all.Count; i++)
            {
                var tr = all[i];
                float target = i < _flowers.Count ? 1f : _butterflies[i - _flowers.Count].BaseScale;
                StartCoroutine(Tween.Run(0.45f, t => { if (tr) tr.localScale = Vector3.one * target * t; }, Ease.OutBack));
                yield return new WaitForSeconds(0.035f);
            }
        }

        public Vector3 CellLocal(int cell) => _origin + new Vector3(_board.X(cell), _board.Y(cell), 0);
        public Vector3 CellWorld(int cell) => transform.TransformPoint(CellLocal(cell));

        public int CellAt(Vector3 world)
        {
            if (_board == null) return -1;
            var local = transform.InverseTransformPoint(world) - _origin;
            int x = Mathf.RoundToInt(local.x), y = Mathf.RoundToInt(local.y);
            if (!_board.InBounds(x, y)) return -1;
            return _board.Idx(x, y);
        }

        public Bounds LocalBounds => new Bounds(Vector3.zero, new Vector3(_w + 0.4f, _h + 0.4f, 0));

        int SortFor(int cell) => SortOrder.Butterfly + (_h - _board.Y(cell)) * 6;

        /// <summary>Snap every piece to the given state (used on build, undo and restart).</summary>
        public void SyncToState(PuzzleState state, bool animate)
        {
            foreach (var f in _flowers) f.SetFill(state.Fills[f.Index], animate);
            // Recompute perches from scratch to stay consistent with the logical state.
            foreach (var f in _flowers) foreach (var b in _butterflies) f.RemovePerched(b);
            var used = new int[_flowers.Count];
            for (int i = 0; i < _butterflies.Count; i++)
            {
                var b = _butterflies[i];
                if (state.IsWaiting(i))
                {
                    _landedAt[i] = -1;
                    b.Flying = false;
                    b.SetHeight(0);
                    b.transform.localPosition = CellLocal(_board.BCell[i]);
                    b.transform.localScale = Vector3.one * b.BaseScale;
                    b.SetHeading(ButterflyView.DirToHeading(_board.BDir[i]));
                    b.SetSortingBase(SortFor(_board.BCell[i]));
                    b.ShowArrow = true;
                    b.SetFlap(1.2f, 0.35f);
                }
                else
                {
                    int f = _landedAt[i];
                    if (f < 0 || used[f] >= state.Fills[f])
                    {
                        f = -1;
                        for (int k = 0; k < _flowers.Count; k++)
                            if (_board.FColor[k] == _board.BColor[i] && used[k] < state.Fills[k]) { f = k; break; }
                    }
                    if (f < 0) { b.gameObject.SetActive(false); continue; }
                    b.gameObject.SetActive(true);
                    _landedAt[i] = f;
                    PlacePerched(b, f, used[f]++);
                }
            }
        }

        void PlacePerched(ButterflyView b, int flower, int slot)
        {
            var fv = _flowers[flower];
            fv.AddPerched(b);
            b.Flying = false;
            b.SetHeight(0);
            b.transform.position = fv.PerchPosition(slot);
            b.transform.localScale = Vector3.one * b.BaseScale * (fv.Capacity == 1 ? 0.62f : 0.48f);
            b.SetHeading(fv.Capacity == 1 ? 0f : -30f + slot * 40f);
            b.SetSortingBase(SortOrder.Slots + 20 + slot * 6);
            b.ShowArrow = false;
            b.SetFlap(0.5f, 0.55f);
        }

        Vector3[] PathPoints(List<int> path)
        {
            var pts = new Vector3[path.Count];
            for (int i = 0; i < path.Count; i++) pts[i] = transform.TransformPoint(CellLocal(path[i]));
            return pts;
        }

        /// <summary>
        /// Takeoff (crouch then spring), flight with a sparkle trail, and a landing with impact:
        /// squash, flower bounce, burst, and on a bloom a shockwave, camera bump and stronger haptic.
        /// <paramref name="pitch"/> rises with the player's streak so successive landings climb a scale.
        /// </summary>
        public IEnumerator AnimateMove(MoveResult m, List<int> path, PuzzleState stateAfter, float pitch = 1f)
        {
            var b = _butterflies[m.Butterfly];
            var fv = _flowers[m.Flower];
            int slot = stateAfter.Fills[m.Flower] - 1;
            var pts = PathPoints(path);
            pts[pts.Length - 1] = fv.PerchPosition(slot);
            var color = ArtLibrary.PuzzleColor(b.Color);

            // Anticipation: a quick crouch before the jump.
            b.ShowArrow = false;
            if (!ReducedMotion)
            {
                b.Squash(1.28f, 0.72f);
                b.FlapBurst();
                yield return new WaitForSeconds(0.07f);
            }
            b.Squash(0.78f, 1.3f);
            b.Flying = true;
            b.SetSortingBase(SortOrder.Flying);
            b.SetFlap(9f, 0.8f);
            Fx?.Emit("ring", pts[0], Vector3.zero, new Color(1, 1, 1, 0.5f), 0.2f, 0.3f, 0.75f, 0f, 0f, 0f, SortOrder.Flying - 2);
            Sound?.Invoke(Sfx.Flutter, 1f + UnityEngine.Random.Range(-0.05f, 0.08f));

            float duration = ReducedMotion ? 0.2f : 0.28f + 0.11f * (pts.Length - 1);
            float startScale = b.transform.localScale.x;
            float endScale = b.BaseScale * (fv.Capacity == 1 ? 0.62f : 0.48f);
            Vector3 prev = pts[0];
            float trailClock = 0f;
            yield return Tween.Run(duration, t =>
            {
                var p = Tween.Spline(pts, t);
                b.transform.position = p;
                var d = p - prev;
                if (d.sqrMagnitude > 1e-6f)
                {
                    float target = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
                    b.SetHeading(Mathf.LerpAngle(b.Heading, target, 0.35f));
                }
                // Sparkle trail behind the wings.
                trailClock += Time.deltaTime;
                if (Fx != null && trailClock > (ReducedMotion ? 0.09f : 0.03f) && d.sqrMagnitude > 1e-6f)
                {
                    trailClock = 0f;
                    var back = -d.normalized;
                    var jitter = (Vector3)(UnityEngine.Random.insideUnitCircle * 0.08f);
                    Fx.Emit("sparkle", p + back * 0.18f + jitter, back * 0.4f + Vector3.up * 0.15f, Color.Lerp(color, Color.white, 0.55f), 0.16f, 0.45f, 0.02f, 0.5f, 2.5f, UnityEngine.Random.Range(-250f, 250f), SortOrder.Flying - 1);
                    if (UnityEngine.Random.value < 0.5f)
                        Fx.Emit("dot", p + back * 0.25f + jitter, back * 0.2f, new Color(color.r, color.g, color.b, 0.7f), 0.09f, 0.5f, 0.01f, -0.3f, 2f, 0f, SortOrder.Flying - 1);
                }
                prev = p;
                b.SetHeight(Mathf.Min(1f, Mathf.Min(t / 0.15f, (1f - t) / 0.2f)));
                b.transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, Mathf.Clamp01((t - 0.75f) / 0.25f));
            }, Ease.InOutSine);

            _landedAt[m.Butterfly] = m.Flower;
            PlacePerched(b, m.Flower, slot);
            bool bloomed = stateAfter.Fills[m.Flower] >= _board.FCap[m.Flower];
            fv.SetFill(stateAfter.Fills[m.Flower], true);

            // Impact.
            b.Squash(1.35f, 0.68f);
            fv.Bounce(bloomed ? 0.38f : 0.22f);
            Burst(fv.transform.position, color, bloomed ? 16 : 8);
            if (bloomed)
            {
                Fx?.Ring(fv.transform.position, new Color(1f, 0.97f, 0.8f, 0.9f), 0.3f, 2.2f, 0.55f);
                Fx?.Ring(fv.transform.position, Color.Lerp(color, Color.white, 0.4f), 0.2f, 1.5f, 0.45f);
                Feel?.Shake(0.2f);
                Feel?.Punch(0.012f);
                Haptics.Medium();
            }
            else Haptics.Light();
            Sound?.Invoke(bloomed ? Sfx.Bloom : Sfx.Land, pitch * (1f + slot * 0.04f));
            RefreshVines(stateAfter);
        }

        /// <summary>Soft ring where the player touched the garden.</summary>
        public void TapRipple(Vector3 world)
        {
            Fx?.Ring(world, new Color(1f, 1f, 1f, 0.55f), 0.12f, 0.75f, 0.32f);
        }

        public IEnumerator AnimateBlocked(MoveResult m, List<int> path)
        {
            var b = _butterflies[m.Butterfly];
            var pts = new List<Vector3>(PathPoints(path));
            Vector3 dir;
            if (pts.Count >= 2) dir = (pts[pts.Count - 1] - pts[pts.Count - 2]).normalized;
            else
            {
                int d = _board.BDir[m.Butterfly];
                dir = new Vector3(DirUtil.DX[d], DirUtil.DY[d], 0);
            }
            Vector3 bump = pts[pts.Count - 1] + dir * 0.3f;
            var forward = new List<Vector3>(pts) { bump };
            var route = forward.ToArray();
            b.Flying = true;
            b.SetSortingBase(SortOrder.Flying);
            b.SetFlap(8f, 0.7f);
            b.ShowArrow = false;
            Sound?.Invoke(Sfx.Whoosh, 1.1f);
            float dur = ReducedMotion ? 0.12f : 0.12f + 0.07f * (route.Length - 1);
            yield return Tween.Run(dur, t => { b.transform.position = Tween.Spline(route, t); b.SetHeight(Mathf.Min(1, t * 3)); }, Ease.InOutSine);

            Sound?.Invoke(Sfx.Blocked, 1f);
            ShowCross(bump + dir * 0.2f);
            var hitColor = new Color(1f, 0.35f, 0.4f);
            b.Flash(hitColor);
            b.Squash(1.3f, 0.75f);
            Feel?.Shake(0.12f);
            Haptics.Blocked();
            Fx?.Burst(bump + dir * 0.15f, new Color(0.85f, 0.85f, 0.9f), 5, 1.4f, 0.4f);
            if (m.Reason == BlockReason.Butterfly && m.BlockCell >= 0)
            {
                int other = _board.ButterflyAt[m.BlockCell];
                if (other >= 0)
                {
                    StartCoroutine(_butterflies[other].Pulse(0.2f, 0.3f));
                    _butterflies[other].Flash(hitColor);
                }
            }
            else if (m.Reason == BlockReason.Flower && m.BlockCell >= 0)
            {
                int f = _board.FlowerAt[m.BlockCell];
                if (f >= 0) StartCoroutine(Shake(_flowers[f].transform, 0.06f, 0.3f));
            }

            Array.Reverse(route);
            yield return Tween.Run(dur * 1.1f, t => { b.transform.position = Tween.Spline(route, t); b.SetHeight(Mathf.Min(1, (1 - t) * 3)); }, Ease.InOutSine);
            b.Flying = false;
            b.SetHeight(0);
            b.transform.localPosition = CellLocal(_board.BCell[m.Butterfly]);
            b.SetHeading(ButterflyView.DirToHeading(_board.BDir[m.Butterfly]));
            b.SetSortingBase(SortFor(_board.BCell[m.Butterfly]));
            b.ShowArrow = true;
            b.SetFlap(1.2f, 0.35f);
            yield return Shake(b.transform, 0.05f, 0.2f);
        }

        /// <summary>The undone butterfly flies back from its flower to where it started.</summary>
        public IEnumerator AnimateUndo(int butterfly, PuzzleState stateAfter)
        {
            var b = _butterflies[butterfly];
            int f = _landedAt[butterfly];
            Sound?.Invoke(Sfx.Undo, 1f);
            if (f >= 0)
            {
                _flowers[f].RemovePerched(b);
                _flowers[f].SetFill(stateAfter.Fills[f], false);
            }
            _landedAt[butterfly] = -1;
            Vector3 from = b.transform.position, to = CellWorld(_board.BCell[butterfly]);
            Vector3 mid = (from + to) / 2 + Vector3.up * 0.6f;
            var route = new[] { from, mid, to };
            b.Flying = true;
            b.SetSortingBase(SortOrder.Flying);
            b.SetFlap(9f, 0.8f);
            Haptics.Tick();
            float s0 = b.transform.localScale.x;
            float clock = 0f;
            var rewind = new Color(0.75f, 0.9f, 1f, 0.9f);
            yield return Tween.Run(ReducedMotion ? 0.15f : 0.35f, t =>
            {
                b.transform.position = Tween.Spline(route, t);
                b.transform.localScale = Vector3.one * Mathf.Lerp(s0, b.BaseScale, t);
                b.SetHeight(Mathf.Sin(t * Mathf.PI));
                clock += Time.deltaTime;
                if (Fx != null && clock > 0.04f)
                {
                    clock = 0f;
                    Fx.Emit("sparkle", b.transform.position, Vector3.zero, rewind, 0.14f, 0.35f, 0.02f, 0f, 0f, 180f, SortOrder.Flying - 1);
                }
            }, Ease.InOutSine);
            if (f >= 0) _flowers[f].Bounce(-0.12f);
            SyncToState(stateAfter, false);
            b.Squash(1.2f, 0.8f);
            RefreshVines(stateAfter);
        }

        public void RefreshVines(PuzzleState state)
        {
            foreach (var kv in _vines)
            {
                bool open = Rules.VineOpen(_board, state.Fills, _board.Param[kv.Key]);
                foreach (var sr in kv.Value)
                {
                    SpriteUtil.SetAlpha(sr, open ? 0.22f : 1f);
                }
                kv.Value[0].transform.localScale = Vector3.one * (open ? 0.7f : 0.96f);
            }
        }

        public IEnumerator AnimateStoneCleared(int cell)
        {
            if (!_stones.TryGetValue(cell, out var sr)) yield break;
            _stones.Remove(cell);
            Sound?.Invoke(Sfx.Whoosh, 0.8f);
            Burst(sr.transform.position, new Color(0.75f, 0.75f, 0.8f), 10);
            Fx?.Ring(sr.transform.position, new Color(0.9f, 0.85f, 0.7f, 0.8f), 0.3f, 1.4f, 0.4f);
            Feel?.Shake(0.25f);
            Haptics.Medium();
            var tr = sr.transform;
            yield return Tween.Run(0.35f, t => { tr.localScale = Vector3.one * 0.95f * (1 - t); SpriteUtil.SetAlpha(sr, 1 - t); }, Ease.InCubic);
            Destroy(sr.gameObject);
        }

        public IEnumerator Shake(Transform tr, float amount, float duration)
        {
            if (tr == null) yield break;
            Vector3 basePos = tr.localPosition;
            yield return Tween.Run(duration, t => { if (tr) tr.localPosition = basePos + new Vector3(Mathf.Sin(t * 40f) * amount * (1 - t), 0, 0); }, Ease.Linear);
            if (tr) tr.localPosition = basePos;
        }

        void ShowCross(Vector3 world)
        {
            var c = SpriteUtil.Make("Blocked", _fx, "cross", SortOrder.Effects, new Color(0.9f, 0.25f, 0.3f, 1f), 0.4f);
            c.transform.position = world;
            StartCoroutine(FadeAndDie(c, 0.6f, 0.4f));
        }

        IEnumerator FadeAndDie(SpriteRenderer sr, float duration, float startScale)
        {
            var tr = sr.transform;
            yield return Tween.Run(duration, t => { if (sr) { SpriteUtil.SetAlpha(sr, 1 - t); tr.localScale = Vector3.one * startScale * (1 + t * 0.4f); } }, Ease.Linear);
            if (sr) Destroy(sr.gameObject);
        }

        public void Burst(Vector3 world, Color color, int count)
        {
            Fx?.Burst(world, color, ReducedMotion ? Mathf.Min(count, 4) : count);
        }

        /// <summary>
        /// Win sequence: every flower bursts in a rising arpeggio, the butterflies lift off and dance
        /// around their flowers, confetti petals rain from the top of the screen.
        /// </summary>
        public IEnumerator Celebrate()
        {
            Sound?.Invoke(Sfx.Win, 1f);
            Feel?.Punch(0.045f);
            Feel?.Shake(0.3f);
            Haptics.Heavy();
            Confetti(ReducedMotion ? 20 : 70);
            foreach (var b in _butterflies)
            {
                b.Flying = true;
                b.SetFlap(7f, 0.8f);
                if (b.gameObject.activeSelf) StartCoroutine(Dance(b));
            }
            float[] notes = { 1f, 1.122f, 1.26f, 1.5f, 1.682f, 2f };
            for (int i = 0; i < _flowers.Count; i++)
            {
                var f = _flowers[i];
                var c = ArtLibrary.PuzzleColor(f.Color);
                Burst(f.transform.position, c, 12);
                Fx?.Ring(f.transform.position, Color.Lerp(c, Color.white, 0.5f), 0.3f, 1.8f, 0.5f);
                f.Bounce(0.35f);
                Sound?.Invoke(Sfx.Gem, notes[Mathf.Min(i, notes.Length - 1)] * 0.8f);
                yield return new WaitForSeconds(0.07f);
            }
            yield return new WaitForSeconds(0.55f);
        }

        IEnumerator Dance(ButterflyView b)
        {
            if (ReducedMotion) yield break;
            Vector3 center = b.transform.position;
            float phase = UnityEngine.Random.value * Mathf.PI * 2f;
            float dir = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            float r = 0.18f + UnityEngine.Random.value * 0.12f;
            yield return Tween.Run(1.1f, t =>
            {
                if (!b) return;
                float a = phase + dir * t * Mathf.PI * 2.2f;
                float lift = Mathf.Sin(t * Mathf.PI);
                b.transform.position = center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.7f + lift * 0.25f, 0) * lift;
                b.SetHeight(lift);
                b.SetHeading(Mathf.Atan2(Mathf.Cos(a) * dir, -Mathf.Sin(a) * dir) * Mathf.Rad2Deg - 90f);
            }, Ease.Linear);
            if (b) { b.transform.position = center; b.SetHeight(0f); }
        }

        void Confetti(int count)
        {
            if (Fx == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            float h = cam.orthographicSize, w = h * cam.aspect;
            Vector3 c = cam.transform.position;
            string[] sprites = { "petal", "petal", "sparkle", "dot" };
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector3(c.x + UnityEngine.Random.Range(-w, w), c.y + h + UnityEngine.Random.Range(0.1f, 1.2f), 0);
                var vel = new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(-3.5f, -1.2f), 0);
                var col = ArtLibrary.PuzzleColor(UnityEngine.Random.Range(0, 6));
                string s = sprites[i % sprites.Length];
                Fx.Emit(s, pos, vel, s == "sparkle" ? Color.white : col, s == "dot" ? 0.12f : 0.22f, 2.2f + UnityEngine.Random.value, 0.18f, 0.6f, 0.4f, UnityEngine.Random.Range(-300f, 300f), SortOrder.Effects + 5);
            }
        }

        IEnumerator Pulse(Transform tr, float amount)
        {
            yield return Tween.Run(0.4f, t => { if (tr) tr.localScale = Vector3.one * (1 + amount * Mathf.Sin(t * Mathf.PI)); }, Ease.Linear);
        }

        // -------------------------------------------------------------- hints

        public void ShowHint(int butterfly, int flower, List<int> path, bool fullPath)
        {
            ClearHint();
            var b = _butterflies[butterfly];
            var ring = SpriteUtil.Make("HintRing", _fx, "ring", SortOrder.Flying - 1, new Color(1f, 0.95f, 0.55f, 1f), 1.1f);
            ring.transform.position = b.transform.position;
            _hintObjects.Add(ring.gameObject);
            var glow = SpriteUtil.Make("HintGlow", _fx, "glow", SortOrder.HintRing, new Color(1f, 0.95f, 0.6f, 0.7f), 1.6f);
            glow.transform.position = b.transform.position;
            _hintObjects.Add(glow.gameObject);
            if (flower >= 0) _flowers[flower].Highlight(true);
            _hintFlower = flower;
            StartCoroutine(HintPulse(ring, glow));
            if (path != null && path.Count > 1)
            {
                var color = ArtLibrary.PuzzleColor(_board.BColor[butterfly]);
                var pts = PathPoints(path);
                int dots = fullPath ? (pts.Length - 1) * 3 : Mathf.Min(3, (pts.Length - 1) * 3);
                for (int i = 1; i <= dots; i++)
                {
                    float t = i / (float)((pts.Length - 1) * 3);
                    var d = SpriteUtil.Make("HintDot", _fx, "dot", SortOrder.Flying - 2, Color.Lerp(color, Color.white, 0.35f), 0.2f);
                    d.transform.position = Tween.Spline(pts, Mathf.Min(1f, t));
                    _hintObjects.Add(d.gameObject);
                    StartCoroutine(DotPulse(d, i * 0.06f));
                }
            }
        }

        int _hintFlower = -1;

        IEnumerator HintPulse(SpriteRenderer ring, SpriteRenderer glow)
        {
            while (ring)
            {
                float t = Time.time;
                ring.transform.localScale = Vector3.one * (1.0f + 0.12f * Mathf.Sin(t * 6f));
                SpriteUtil.SetAlpha(glow, 0.45f + 0.3f * Mathf.Sin(t * 6f));
                yield return null;
            }
        }

        IEnumerator DotPulse(SpriteRenderer d, float delay)
        {
            while (d)
            {
                float s = 0.16f + 0.06f * Mathf.Sin(Time.time * 6f - delay * 20f);
                d.transform.localScale = Vector3.one * s;
                yield return null;
            }
        }

        public void ClearHint()
        {
            foreach (var go in _hintObjects) if (go) Destroy(go);
            _hintObjects.Clear();
            if (_hintFlower >= 0 && _hintFlower < _flowers.Count) _flowers[_hintFlower].Highlight(false);
            _hintFlower = -1;
        }

        public void HighlightStones(bool on)
        {
            foreach (var kv in _stones)
            {
                kv.Value.color = on ? new Color(1f, 0.92f, 0.65f) : Color.white;
            }
        }
    }
}
