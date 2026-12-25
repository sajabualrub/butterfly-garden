using System.Collections.Generic;
using ButterflyGarden.Game.Art;
using UnityEngine;

namespace ButterflyGarden.Game
{
    /// <summary>
    /// Layered illustrated garden that always fills the camera view: sky, hills, a picket fence with
    /// trees behind it, the lawn, and a flower bed in front. Layers drift at different speeds and
    /// respond to tilting the phone for depth; petals and a few distant butterflies keep it alive.
    /// </summary>
    public sealed class BackgroundView : MonoBehaviour
    {
        Camera _cam;
        SpriteRenderer _sky, _sun, _hillsFar, _hillsMid, _fence, _meadow, _flowerBed, _grass;
        readonly List<SpriteRenderer> _clouds = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _trees = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _bushes = new List<SpriteRenderer>();
        readonly List<Petal> _petals = new List<Petal>();
        readonly List<SkyButterfly> _skyButterflies = new List<SkyButterfly>();
        float _w, _h;
        public bool ReducedMotion;

        sealed class Petal { public SpriteRenderer Sr; public Vector2 Pos, Vel; public float Spin, Phase; }
        sealed class SkyButterfly { public ButterflyView View; public float Speed, Height, Phase, Dir; }

        public void Init(Camera cam)
        {
            _cam = cam;
            var t = transform;
            _sky = SpriteUtil.Make("Sky", t, "bg_sky", SortOrder.Sky);
            _sun = SpriteUtil.Make("Sun", t, "bg_sun", SortOrder.Sun);
            for (int i = 0; i < 3; i++) _clouds.Add(SpriteUtil.Make("Cloud" + i, t, "bg_cloud", SortOrder.Clouds));
            _hillsFar = SpriteUtil.Make("HillsFar", t, "bg_hills_far", SortOrder.HillsFar);
            _hillsMid = SpriteUtil.Make("HillsMid", t, "bg_hills_mid", SortOrder.HillsMid);
            for (int i = 0; i < 3; i++) _trees.Add(SpriteUtil.Make("Tree" + i, t, "bg_tree", SortOrder.Trees));
            _fence = SpriteUtil.Make("Fence", t, "bg_fence", SortOrder.Fence);
            _meadow = SpriteUtil.Make("Meadow", t, "bg_meadow", SortOrder.Meadow);
            for (int i = 0; i < 2; i++) _bushes.Add(SpriteUtil.Make("Bush" + i, t, "bg_bush", SortOrder.Bushes));
            _flowerBed = SpriteUtil.Make("FlowerBed", t, "bg_flowerbed", SortOrder.FlowerBed);
            _grass = SpriteUtil.Make("GrassFront", t, "bg_grass_front", SortOrder.GrassFront);

            var rng = new ButterflyGarden.Core.Rng(99);
            Color[] petalColors = { Pal.Hex("#ffd1dc"), Pal.Hex("#fff3b0"), Color.white, Pal.Hex("#e3d4ff") };
            for (int i = 0; i < 10; i++)
            {
                var sr = SpriteUtil.Make("Petal" + i, t, "petal", SortOrder.Petals, petalColors[i % petalColors.Length], 0.12f + rng.NextFloat() * 0.06f);
                _petals.Add(new Petal { Sr = sr, Pos = new Vector2(rng.NextFloat(), rng.NextFloat()), Vel = new Vector2(0.015f + rng.NextFloat() * 0.02f, -0.01f - rng.NextFloat() * 0.015f), Spin = 30f + rng.NextFloat() * 60f, Phase = rng.NextFloat() * 6f });
            }

            // A couple of small butterflies drifting across the sky, far behind the garden.
            for (int i = 0; i < 2; i++)
            {
                var v = ButterflyView.Create(t, 100 + i, i == 0 ? 2 : 3, i, 0.32f);
                v.SetSortingBase(SortOrder.SkyButterflies - 4);
                v.Flying = true;
                v.ShowArrow = false;
                v.SetFlap(5f + i, 0.75f);
                _skyButterflies.Add(new SkyButterfly { View = v, Speed = 0.035f + i * 0.015f, Height = 0.36f - i * 0.08f, Phase = i * 0.55f, Dir = i == 0 ? 1f : -1f });
            }
        }

        static void Fit(SpriteRenderer sr, float width, float height)
        {
            var b = sr.sprite.bounds.size;
            sr.transform.localScale = new Vector3(width / b.x, height / b.y, 1);
        }

        static void FitWidth(SpriteRenderer sr, float width)
        {
            float s = width / sr.sprite.bounds.size.x;
            sr.transform.localScale = new Vector3(s, s, 1);
        }

        void LateUpdate()
        {
            if (_cam == null) return;
            float h = _cam.orthographicSize * 2f, w = h * _cam.aspect;
            Vector3 c = _cam.transform.position;
            transform.position = new Vector3(c.x, c.y, 0);
            _w = w; _h = h;
            float time = ReducedMotion ? 0f : Time.time;
            float bottom = -h / 2, top = h / 2;
            // Horizon height: where the fence stands. Kept low enough to show plenty of sky on phones.
            float horizon = bottom + h * 0.36f;

            Fit(_sky, w * 1.05f, h * 1.05f);
            _sky.transform.localPosition = Vector3.zero;

            FitWidth(_sun, Mathf.Min(w, h) * 0.24f);
            _sun.transform.localPosition = new Vector3(-w * 0.3f, top - h * 0.36f, 0);
            _sun.transform.localRotation = Quaternion.Euler(0, 0, time * 4f);

            for (int i = 0; i < _clouds.Count; i++)
            {
                var cl = _clouds[i];
                FitWidth(cl, w * (0.32f + 0.08f * (i % 2)));
                float span = w * 1.6f;
                float x = Mathf.Repeat(i * span / _clouds.Count + time * (0.06f + 0.025f * i), span) - span / 2;
                cl.transform.localPosition = new Vector3(x, top - h * (0.12f + 0.09f * i), 0);
            }

            float sway = Mathf.Sin(time * 0.15f);
            FitWidth(_hillsFar, w * 1.5f);
            _hillsFar.transform.localPosition = new Vector3(sway * 0.02f * w, horizon + h * 0.02f, 0);
            FitWidth(_hillsMid, w * 1.4f);
            _hillsMid.transform.localPosition = new Vector3(sway * 0.04f * w, horizon - h * 0.07f, 0);

            for (int i = 0; i < _trees.Count; i++)
            {
                var tr = _trees[i];
                float s = w * (i == 2 ? 0.26f : 0.4f);
                FitWidth(tr, s);
                float x = i == 0 ? -w * 0.42f : i == 1 ? w * 0.4f : w * 0.12f;
                tr.transform.localPosition = new Vector3(x + sway * 0.05f * w, horizon - h * 0.01f + (i == 2 ? h * 0.02f : 0f), 0);
                tr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 0.7f + i) * 0.8f);
            }

            FitWidth(_fence, w * 1.3f);
            _fence.transform.localPosition = new Vector3(sway * 0.05f * w, horizon - h * 0.045f, 0);

            // Lawn from the bottom up to just above the fence base.
            Fit(_meadow, w * 1.3f, (horizon - bottom + h * 0.01f) / 0.8f);
            _meadow.transform.localPosition = new Vector3(sway * 0.06f * w, bottom - h * 0.01f, 0);

            for (int i = 0; i < _bushes.Count; i++)
            {
                FitWidth(_bushes[i], w * 0.48f);
                float side = i == 0 ? -1 : 1;
                _bushes[i].transform.localPosition = new Vector3(side * w * 0.44f, horizon - h * 0.09f, 0);
            }

            FitWidth(_flowerBed, w * 1.15f);
            _flowerBed.transform.localPosition = new Vector3(Mathf.Sin(time * 0.6f) * 0.006f * w, bottom + h * 0.02f, 0);

            FitWidth(_grass, w * 1.2f);
            _grass.transform.localPosition = new Vector3(Mathf.Sin(time * 0.9f) * 0.01f * w, bottom - h * 0.012f, 0);
            _grass.transform.localScale = new Vector3(_grass.transform.localScale.x, _grass.transform.localScale.y * 0.7f, 1);

            // Tilting the phone shifts the layers by depth: a small window-into-the-garden effect.
            ReadTilt();
            ApplyTilt(_hillsFar, 0.015f); ApplyTilt(_hillsMid, 0.025f); ApplyTilt(_fence, 0.035f); ApplyTilt(_meadow, 0.04f);
            ApplyTilt(_flowerBed, 0.07f); ApplyTilt(_grass, 0.08f); ApplyTilt(_sun, 0.008f);
            foreach (var tr in _trees) ApplyTilt(tr, 0.03f);
            foreach (var bu in _bushes) ApplyTilt(bu, 0.05f);

            float dt = ReducedMotion ? 0 : Time.deltaTime;
            foreach (var p in _petals)
            {
                p.Pos += p.Vel * dt;
                p.Pos.x = Mathf.Repeat(p.Pos.x, 1f);
                p.Pos.y = Mathf.Repeat(p.Pos.y, 1f);
                float wob = Mathf.Sin(Time.time * 1.3f + p.Phase) * 0.02f;
                p.Sr.transform.localPosition = new Vector3((p.Pos.x - 0.5f + wob) * w * 1.1f, (p.Pos.y - 0.5f) * h * 1.1f, 0);
                p.Sr.transform.localRotation = Quaternion.Euler(0, 0, Time.time * p.Spin + p.Phase * 50f);
            }

            foreach (var b in _skyButterflies)
            {
                b.Phase = Mathf.Repeat(b.Phase + dt * b.Speed, 1f);
                float x = (b.Phase * 1.4f - 0.7f) * w * b.Dir;
                float y = top - h * b.Height + Mathf.Sin(Time.time * 1.7f + b.Speed * 50f) * h * 0.02f;
                b.View.transform.localPosition = new Vector3(x, y, 0);
                b.View.SetHeading(b.Dir > 0 ? -70f + Mathf.Sin(Time.time * 2f) * 15f : 70f + Mathf.Sin(Time.time * 2f) * 15f);
            }
        }

        Vector2 _tilt, _tiltBase;
        bool _tiltInit;

        void ReadTilt()
        {
            var acc = UnityEngine.InputSystem.Accelerometer.current;
            if (acc == null || ReducedMotion) { _tilt = Vector2.Lerp(_tilt, Vector2.zero, Time.deltaTime * 4f); return; }
            if (!acc.enabled) UnityEngine.InputSystem.InputSystem.EnableDevice(acc);
            Vector3 a = acc.acceleration.ReadValue();
            var cur = new Vector2(a.x, a.y);
            if (!_tiltInit) { _tiltBase = cur; _tiltInit = true; }
            // The neutral angle slowly follows however the player is holding the phone.
            _tiltBase = Vector2.Lerp(_tiltBase, cur, Time.deltaTime * 0.4f);
            var target = Vector2.ClampMagnitude(cur - _tiltBase, 0.35f);
            _tilt = Vector2.Lerp(_tilt, target, Time.deltaTime * 6f);
        }

        void ApplyTilt(SpriteRenderer sr, float depth)
        {
            if (sr == null) return;
            sr.transform.localPosition += new Vector3(-_tilt.x * depth * _w, -_tilt.y * depth * 0.5f * _h, 0);
        }
    }
}
