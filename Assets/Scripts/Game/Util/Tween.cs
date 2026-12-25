using System;
using System.Collections;
using UnityEngine;

namespace ButterflyGarden.Game
{
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float OutCubic(float t) { t = 1 - t; return 1 - t * t * t; }
        public static float InCubic(float t) => t * t * t;
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1) / 2;
        public static float OutBack(float t) { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2); }
        public static float OutElastic(float t)
        {
            if (t <= 0) return 0; if (t >= 1) return 1;
            return Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
        }
    }

    public static class Tween
    {
        public static IEnumerator Run(float duration, Action<float> step, Func<float, float> ease = null, bool unscaled = false)
        {
            ease = ease ?? Ease.OutCubic;
            float t = 0;
            while (t < duration)
            {
                step(ease(Mathf.Clamp01(t / duration)));
                yield return null;
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            }
            step(ease(1f));
        }

        public static IEnumerator Delay(float seconds, Action then)
        {
            yield return new WaitForSeconds(seconds);
            then?.Invoke();
        }

        /// <summary>Catmull-Rom point on a polyline, t in [0,1] along its segments.</summary>
        public static Vector3 Spline(Vector3[] pts, float t)
        {
            if (pts.Length == 1) return pts[0];
            float f = t * (pts.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), pts.Length - 2);
            float u = f - i;
            Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Length - 1)];
            return 0.5f * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (-p0 + 3 * p1 - 3 * p2 + p3) * u * u * u);
        }
    }
}
