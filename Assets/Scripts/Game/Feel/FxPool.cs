using System.Collections.Generic;
using ButterflyGarden.Game.Art;
using UnityEngine;

namespace ButterflyGarden.Game
{
    /// <summary>
    /// Pooled sprite particles updated in one loop: no per-particle GameObjects or coroutines are
    /// created during play, which keeps effects cheap on low-end phones.
    /// </summary>
    public sealed class FxPool : MonoBehaviour
    {
        const int Capacity = 280;

        struct Particle
        {
            public SpriteRenderer Sr;
            public Vector3 Pos, Vel;
            public Color Color;
            public float Age, Life, Size0, Size1, Gravity, Drag, Spin, Rot;
            public bool Active;
        }

        readonly Particle[] _p = new Particle[Capacity];
        readonly Stack<int> _free = new Stack<int>();
        readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        int _created;
        public bool Reduced;

        Sprite SpriteFor(string name)
        {
            if (!_sprites.TryGetValue(name, out var s)) _sprites[name] = s = ArtLibrary.Get(name);
            return s;
        }

        /// <summary>Creates every pooled renderer and loads the effect sprites up front, so the first
        /// big effect (win confetti) never stalls a frame.</summary>
        public void Prewarm()
        {
            foreach (var n in new[] { "sparkle", "petal", "dot", "ring", "glow" }) SpriteFor(n);
            while (_created < Capacity)
            {
                int i = _created++;
                var go = new GameObject("Fx");
                go.transform.SetParent(transform, false);
                _p[i].Sr = go.AddComponent<SpriteRenderer>();
                _p[i].Sr.enabled = false;
                _free.Push(i);
            }
        }

        int Take()
        {
            if (_free.Count > 0) return _free.Pop();
            if (_created < Capacity)
            {
                int i = _created++;
                var go = new GameObject("Fx");
                go.transform.SetParent(transform, false);
                _p[i].Sr = go.AddComponent<SpriteRenderer>();
                return i;
            }
            // Pool full: recycle the oldest-looking particle.
            int best = 0; float bestT = -1;
            for (int i = 0; i < Capacity; i++)
            {
                float t = _p[i].Life > 0 ? _p[i].Age / _p[i].Life : 1;
                if (t > bestT) { bestT = t; best = i; }
            }
            return best;
        }

        public void Emit(string sprite, Vector3 pos, Vector3 vel, Color color, float size, float life,
            float endSize = -1f, float gravity = 0f, float drag = 1.5f, float spin = 0f, int order = SortOrder.Effects)
        {
            int i = Take();
            ref var p = ref _p[i];
            p.Pos = pos; p.Vel = vel; p.Color = color;
            p.Age = 0; p.Life = Mathf.Max(0.05f, life);
            p.Size0 = size; p.Size1 = endSize < 0 ? size * 0.3f : endSize;
            p.Gravity = gravity; p.Drag = drag; p.Spin = spin; p.Rot = Random.Range(0f, 360f);
            p.Active = true;
            p.Sr.sprite = SpriteFor(sprite);
            p.Sr.sortingOrder = order;
            p.Sr.enabled = true;
            Apply(ref p, 0f);
        }

        /// <summary>Radial burst of petals and sparkles.</summary>
        public void Burst(Vector3 pos, Color color, int count, float speed = 2.2f, float life = 0.65f)
        {
            if (Reduced) count = Mathf.Min(count, 5);
            for (int k = 0; k < count; k++)
            {
                float a = (k / (float)count) * Mathf.PI * 2f + Random.value * 0.6f;
                float sp = speed * (0.6f + Random.value * 0.6f);
                var v = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * sp;
                if (k % 2 == 0) Emit("sparkle", pos, v, Color.white, 0.2f, life * 0.8f, 0.02f, 0f, 3.5f, Random.Range(-200f, 200f));
                else Emit("petal", pos, v + Vector3.up * 0.6f, color, 0.17f, life, 0.08f, 2.4f, 2.2f, Random.Range(-400f, 400f));
            }
        }

        /// <summary>Expanding ring (tap ripple or bloom shockwave).</summary>
        public void Ring(Vector3 pos, Color color, float from, float to, float life, int order = SortOrder.Effects)
        {
            Emit("ring", pos, Vector3.zero, color, from, life, to, 0f, 0f, 0f, order);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _created; i++)
            {
                ref var p = ref _p[i];
                if (!p.Active) continue;
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    p.Active = false;
                    p.Sr.enabled = false;
                    _free.Push(i);
                    continue;
                }
                p.Vel += Vector3.down * (p.Gravity * dt);
                p.Vel *= Mathf.Max(0f, 1f - p.Drag * dt);
                p.Pos += p.Vel * dt;
                p.Rot += p.Spin * dt;
                Apply(ref p, p.Age / p.Life);
            }
        }

        static void Apply(ref Particle p, float t)
        {
            var tr = p.Sr.transform;
            tr.position = p.Pos;
            tr.rotation = Quaternion.Euler(0, 0, p.Rot);
            tr.localScale = Vector3.one * Mathf.Lerp(p.Size0, p.Size1, t);
            var c = p.Color;
            c.a *= (1f - t * t) * Mathf.Clamp01(p.Age / 0.04f + 0.3f);
            p.Sr.color = c;
        }

        public void ClearAll()
        {
            for (int i = 0; i < _created; i++)
            {
                if (!_p[i].Active) continue;
                _p[i].Active = false;
                _p[i].Sr.enabled = false;
                _free.Push(i);
            }
        }
    }
}
