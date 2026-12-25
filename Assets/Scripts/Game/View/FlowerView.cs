using System.Collections;
using System.Collections.Generic;
using ButterflyGarden.Game.Art;
using UnityEngine;

namespace ButterflyGarden.Game
{
    /// <summary>A flower with capacity slots. When full it blooms open, glows, and can be flown over.</summary>
    public sealed class FlowerView : MonoBehaviour
    {
        public int Index, Color, Capacity;
        SpriteRenderer _petals, _center, _glow, _leaves;
        readonly List<SpriteRenderer> _slots = new List<SpriteRenderer>();
        readonly List<ButterflyView> _perched = new List<ButterflyView>();
        int _fill;
        bool _full;
        float _seed;
        UnityEngine.Color _tint;

        public static FlowerView Create(Transform parent, int index, int color, int capacity, int style)
        {
            var go = new GameObject("Flower" + index);
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<FlowerView>();
            f.Build(index, color, capacity, style);
            return f;
        }

        void Build(int index, int color, int capacity, int style)
        {
            Index = index; Color = color; Capacity = capacity;
            _seed = index * 2.3f;
            _tint = ArtLibrary.PuzzleColor(color);
            _leaves = SpriteUtil.Make("Leaves", transform, "flower_leaves", SortOrder.FlowerLeaves, null, 0.98f);
            _leaves.transform.localRotation = Quaternion.Euler(0, 0, index * 47f % 360f);
            _glow = SpriteUtil.Make("Glow", transform, "glow", SortOrder.FlowerGlow, new UnityEngine.Color(1f, 0.97f, 0.8f, 0f), 1.7f);
            _petals = SpriteUtil.Make("Petals", transform, "flower_petals_" + style, SortOrder.Petals2, _tint, 0.8f);
            _center = SpriteUtil.Make("Center", transform, "flower_center", SortOrder.FlowerCenter, null, 0.26f);

            float spacing = 0.2f;
            float start = -(capacity - 1) * spacing / 2f;
            for (int i = 0; i < capacity; i++)
            {
                var s = SpriteUtil.Make("Slot" + i, transform, "slot_empty", SortOrder.Slots, UnityEngine.Color.white, 0.2f);
                s.transform.localPosition = new Vector3(start + i * spacing, -0.4f, 0);
                _slots.Add(s);
            }
        }

        public int Fill => _fill;
        public bool IsFull => _fill >= Capacity;

        public Vector3 PerchPosition(int slot)
        {
            if (Capacity == 1) return transform.position + new Vector3(0, 0.06f, 0);
            float a = (slot / (float)Capacity) * Mathf.PI * 2f + 0.6f;
            return transform.position + new Vector3(Mathf.Cos(a) * 0.17f, 0.06f + Mathf.Sin(a) * 0.13f, 0);
        }

        public void SetFill(int fill, bool animate)
        {
            fill = Mathf.Clamp(fill, 0, Capacity);
            bool wasFull = IsFull;
            _fill = fill;
            for (int i = 0; i < _slots.Count; i++)
            {
                bool on = i < fill;
                _slots[i].sprite = ArtLibrary.Get(on ? "slot_full" : "slot_empty");
                _slots[i].color = on ? _tint : UnityEngine.Color.white;
            }
            _full = IsFull;
            if (animate && _full && !wasFull) StartCoroutine(BloomAnim());
            if (!animate) ApplyBloomInstant();
        }

        void ApplyBloomInstant()
        {
            _petalBase = _full ? 0.9f : 0.8f;
            _petals.color = _full ? UnityEngine.Color.Lerp(_tint, UnityEngine.Color.white, 0.18f) : _tint;
        }

        IEnumerator BloomAnim()
        {
            float start = _petalBase;
            yield return Tween.Run(0.5f, t =>
            {
                _petalBase = Mathf.LerpUnclamped(start, 0.9f, t);
                _petals.color = UnityEngine.Color.Lerp(_tint, UnityEngine.Color.Lerp(_tint, UnityEngine.Color.white, 0.18f), t);
            }, Ease.OutBack);
        }

        float _petalBase = 0.8f, _bounce, _bounceVel;

        /// <summary>Springy squash of the whole bloom (a butterfly landing on it).</summary>
        public void Bounce(float amount) { _bounceVel -= amount * 14f; }

        public void AddPerched(ButterflyView b) { if (!_perched.Contains(b)) _perched.Add(b); }
        public void RemovePerched(ButterflyView b) => _perched.Remove(b);
        public int PerchedCount => _perched.Count;

        public void Highlight(bool on)
        {
            _highlight = on;
        }
        bool _highlight;

        void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;
            // Fixed small sub-steps keep the spring stable even after a long frame (a lag spike).
            float remaining = Mathf.Min(dt, 0.1f);
            while (remaining > 0f)
            {
                float h = Mathf.Min(remaining, 1f / 120f);
                _bounceVel += (-_bounce * 320f - _bounceVel * 13f) * h;
                _bounce += _bounceVel * h;
                remaining -= h;
            }
            _bounce = Mathf.Clamp(_bounce, -0.5f, 0.6f);
            _petals.transform.localScale = Vector3.one * (_petalBase * (1f + _bounce));
            _leaves.transform.localScale = Vector3.one * (0.98f * (1f - _bounce * 0.4f));
            _petals.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.8f + _seed) * 4f + _bounce * 40f);
            float targetGlow = _highlight ? 0.75f + 0.25f * Mathf.Sin(t * 6f) : (_full ? 0.45f + 0.15f * Mathf.Sin(t * 2f + _seed) : 0f);
            var g = _glow.color;
            g.a = Mathf.MoveTowards(g.a, targetGlow, Time.deltaTime * 2.5f);
            _glow.color = g;
            _center.transform.localScale = Vector3.one * ((0.26f + (_full ? 0.015f * Mathf.Sin(t * 3f + _seed) : 0f)) * (1f + _bounce * 1.4f));
        }
    }
}
