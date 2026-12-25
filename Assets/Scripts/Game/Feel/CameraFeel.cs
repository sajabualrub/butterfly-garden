using UnityEngine;

namespace ButterflyGarden.Game
{
    /// <summary>
    /// Trauma-based camera shake and zoom punch layered on top of the framing the controller sets.
    /// </summary>
    public sealed class CameraFeel : MonoBehaviour
    {
        Camera _cam;
        Vector3 _basePos;
        float _baseSize = 6f;
        float _trauma, _punch, _punchVel;
        public bool Reduced;

        public void Init(Camera cam)
        {
            _cam = cam;
            _basePos = cam.transform.position;
            _baseSize = cam.orthographicSize;
        }

        public void SetBase(Vector3 pos, float size)
        {
            _basePos = pos;
            _baseSize = size;
            Apply(Vector3.zero, 0f, 0f);
        }

        public float BaseSize => _baseSize;

        /// <summary>Adds shake. 0.2 = small bump, 0.5 = strong.</summary>
        public void Shake(float amount)
        {
            if (Reduced) return;
            _trauma = Mathf.Min(1f, _trauma + amount);
        }

        /// <summary>Brief zoom-in (fraction of the view size) that springs back.</summary>
        public void Punch(float amount)
        {
            if (Reduced) return;
            _punchVel += amount * 18f;
        }

        void LateUpdate()
        {
            if (_cam == null) return;
            float dt = Time.unscaledDeltaTime;
            _trauma = Mathf.Max(0f, _trauma - dt * 1.8f);
            // Critically damped spring returning the punch to zero, sub-stepped so a long frame can't blow it up.
            float remaining = Mathf.Min(dt, 0.1f);
            while (remaining > 0f)
            {
                float h = Mathf.Min(remaining, 1f / 120f);
                _punchVel += (-_punch * 220f - _punchVel * 24f) * h;
                _punch += _punchVel * h;
                remaining -= h;
            }

            float s = _trauma * _trauma;
            float t = Time.unscaledTime * 28f;
            float mag = _baseSize * 0.035f * s;
            var offset = new Vector3((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * mag, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * mag, 0f);
            float rot = (Mathf.PerlinNoise(t * 0.7f, 5.1f) - 0.5f) * 2f * 1.4f * s;
            Apply(offset, rot, _punch);
        }

        void Apply(Vector3 offset, float rot, float punch)
        {
            _cam.transform.position = _basePos + offset;
            _cam.transform.rotation = Quaternion.Euler(0, 0, rot);
            _cam.orthographicSize = _baseSize * (1f - Mathf.Clamp(punch, -0.2f, 0.2f));
        }
    }
}
