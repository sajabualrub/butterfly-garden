using System.Collections;
using ButterflyGarden.Game.Art;
using UnityEngine;

namespace ButterflyGarden.Game
{
    /// <summary>A layered 2D butterfly: tinted wing bases, cosmetic pattern overlays and a body.</summary>
    public sealed class ButterflyView : MonoBehaviour
    {
        public int Index;
        public int Color;
        Transform _visual, _wingL, _wingR, _shadow, _arrow;
        SpriteRenderer[] _renderers;
        SpriteRenderer _arrowSr, _shadowSr;
        float _flapSpeed = 1.2f, _flapPhase, _flapAmount = 0.35f;
        float _height;          // 0 resting, 1 airborne
        float _baseScale = 1f;
        public bool Flying;
        public bool ShowArrow { set { if (_arrowSr) _arrowSr.enabled = value; } }
        int _baseOrder;

        // Game feel: squash/stretch spring, hit flash, occasional idle wing flicks.
        Vector2 _sq = Vector2.one, _sqVel;
        readonly System.Collections.Generic.List<SpriteRenderer> _wingBases = new System.Collections.Generic.List<SpriteRenderer>();
        UnityEngine.Color _tint, _flashColor = UnityEngine.Color.white;
        float _flash, _flapBoost, _nextFlick;
        public static bool ReducedMotion;

        /// <summary>Instant deformation that springs back (e.g. 1.25, 0.75 for a crouch).</summary>
        public void Squash(float sx, float sy) { _sq = new Vector2(sx, sy); _sqVel = Vector2.zero; }

        public void Flash(UnityEngine.Color c) { _flashColor = c; _flash = 1f; }

        public void FlapBurst() => _flapBoost = 1f;

        public static ButterflyView Create(Transform parent, int index, int color, int wingStyle, float scale)
        {
            var go = new GameObject("Butterfly" + index);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ButterflyView>();
            v.Build(index, color, wingStyle, scale);
            return v;
        }

        void Build(int index, int color, int wingStyle, float scale)
        {
            Index = index;
            Color = color;
            _baseScale = scale;
            _flapPhase = index * 1.37f;
            var tint = ArtLibrary.PuzzleColor(color);
            _tint = tint;
            _nextFlick = Time.time + 2f + (index * 0.731f % 1f) * 5f;

            _shadowSr = SpriteUtil.Make("Shadow", transform, "shadow", SortOrder.Butterfly - 1, new UnityEngine.Color(0.1f, 0.2f, 0.1f, 0.35f));
            _shadow = _shadowSr.transform;
            _shadow.localScale = new Vector3(0.75f, 0.5f, 1);

            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);

            _arrowSr = SpriteUtil.Make("Facing", _visual, "icon_next", SortOrder.Butterfly, UnityEngine.Color.Lerp(tint, UnityEngine.Color.white, 0.2f));
            _arrow = _arrowSr.transform;
            _arrow.localPosition = new Vector3(0, 0.46f, 0);
            _arrow.localRotation = Quaternion.Euler(0, 0, 90);
            _arrow.localScale = Vector3.one * 0.2f;

            _wingR = MakeWing("WingR", tint, wingStyle, 1);
            _wingL = MakeWing("WingL", tint, wingStyle, -1);
            var body = SpriteUtil.Make("Body", _visual, "butterfly_body", SortOrder.Butterfly + 3);
            body.transform.localScale = Vector3.one * 0.62f;
            body.transform.localPosition = new Vector3(0, -0.04f, 0);
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _baseOrder = SortOrder.Butterfly;
            transform.localScale = Vector3.one * scale;
        }

        Transform MakeWing(string name, UnityEngine.Color tint, int style, int side)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_visual, false);
            pivot.localPosition = new Vector3(0.025f * side, 0.02f, 0);
            pivot.localScale = new Vector3(0.52f * side, 0.52f, 1);
            _wingBases.Add(SpriteUtil.Make("Base", pivot, "wing_base_" + style, SortOrder.Butterfly + 1, tint));
            SpriteUtil.Make("Pattern", pivot, "wing_pattern_" + style, SortOrder.Butterfly + 2);
            return pivot;
        }

        public void SetSortingBase(int order)
        {
            int delta = order - _baseOrder;
            if (delta == 0) return;
            foreach (var r in _renderers) r.sortingOrder += delta;
            _baseOrder = order;
        }

        public void SetHeading(float degrees) => _visual.localRotation = Quaternion.Euler(0, 0, degrees);
        public float Heading => _visual.localEulerAngles.z;
        public static float DirToHeading(int dir) => -90f * dir;

        public void SetAlpha(float a)
        {
            foreach (var r in _renderers)
            {
                var c = r.color;
                c.a = r == _shadowSr ? 0.35f * a : (r == _arrowSr ? 0.9f * a : a);
                r.color = c;
            }
        }

        public void SetFlap(float speed, float amount) { _flapSpeed = speed; _flapAmount = amount; }

        void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            // Idle life: every few seconds a resting butterfly gives a quick flutter and hop.
            if (!Flying && t > _nextFlick)
            {
                _nextFlick = t + 3f + Random.value * 5f;
                if (!ReducedMotion) { _flapBoost = 1f; Squash(0.92f, 1.08f); }
            }
            _flapBoost = Mathf.MoveTowards(_flapBoost, 0f, dt * 1.6f);

            // Squash/stretch spring; flying butterflies stretch along their heading.
            Vector2 target = Flying && !ReducedMotion ? new Vector2(0.9f, 1.1f) : Vector2.one;
            // Fixed small sub-steps keep the spring stable even after a long frame (a lag spike).
            float remaining = Mathf.Min(dt, 0.1f);
            while (remaining > 0f)
            {
                float h = Mathf.Min(remaining, 1f / 120f);
                _sqVel += ((target - _sq) * 260f - _sqVel * 17f) * h;
                _sq += _sqVel * h;
                remaining -= h;
            }

            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - dt * 3.5f);
                var c = UnityEngine.Color.Lerp(_tint, _flashColor, _flash);
                foreach (var w in _wingBases) { c.a = w.color.a; w.color = c; }
            }

            _flapPhase += dt * (_flapSpeed + _flapBoost * 9f) * Mathf.PI * 2f;
            // Resting butterflies pause between slow flaps.
            float raw = Mathf.Cos(_flapPhase);
            float open = Flying || _flapBoost > 0.05f ? Mathf.Abs(raw) : Mathf.Pow(Mathf.Abs(raw), 0.35f);
            float sx = Mathf.Lerp(1f - _flapAmount, 1f, open);
            _wingR.localScale = new Vector3(0.52f * sx, 0.52f, 1);
            _wingL.localScale = new Vector3(-0.52f * sx, 0.52f, 1);

            float bob = Flying ? 0.03f * Mathf.Sin(t * 14f) : 0.012f * Mathf.Sin(t * 2f + Index);
            _visual.localPosition = new Vector3(0, bob + _height * 0.18f, 0);
            float lift = 1f + _height * 0.18f;
            _visual.localScale = new Vector3(lift * _sq.x, lift * _sq.y, 1f);
            _shadow.localPosition = new Vector3(0.05f + _height * 0.12f, -0.12f - _height * 0.1f, 0);
            _shadow.localScale = new Vector3(0.75f, 0.5f, 1) * (1f - _height * 0.25f);
            if (_arrowSr != null) _arrow.localPosition = new Vector3(0, 0.46f + 0.03f * Mathf.Sin(t * 3f + Index), 0);
        }

        public void SetHeight(float h) => _height = Mathf.Clamp01(h);

        public IEnumerator Pulse(float amount = 0.15f, float duration = 0.25f)
        {
            Vector3 b = Vector3.one * transform.localScale.x;
            yield return Tween.Run(duration, t => transform.localScale = b * (1f + amount * Mathf.Sin(t * Mathf.PI)), Ease.Linear);
            transform.localScale = b;
        }

        public float BaseScale => _baseScale;
    }
}
