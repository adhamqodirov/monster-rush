using UnityEngine;

namespace MonsterRush.Presentation.World
{
    /// <summary>
    /// The angled top-down camera of a run: smooth follow with a little look-ahead, screen shake, a nudge toward a new boss,
    /// and the visible ground area (so enemies spawn just off screen on any aspect ratio).
    /// </summary>
    public sealed class CameraRig
    {
        public const float FieldOfView = 32f;
        public const float Pitch = 52f;

        /// <summary>World units visible across the screen at the hero.</summary>
        private const float VisibleWidth = 10f;

        private readonly Camera _camera;
        private Vector2 _follow;
        private Vector2 _lookAhead;
        private Vector2 _nudgeTarget;
        private float _nudge;

        public CameraRig(Camera camera, Vector2 start)
        {
            _camera = camera;
            _follow = start;
        }

        /// <summary>Half width of the visible ground around the hero, and how far it reaches up and down the screen.</summary>
        public float HalfWidth { get; private set; } = 6f;
        public float Up { get; private set; } = 13f;
        public float Down { get; private set; } = 9f;

        /// <summary>Briefly glances toward a point (boss entrance).</summary>
        public void Nudge(Vector2 target)
        {
            _nudgeTarget = target;
            _nudge = 1.8f;
        }

        public void Update(Vector2 hero, Vector2 input, float trauma, float realDt)
        {
            _lookAhead = Vector2.Lerp(_lookAhead, input * 1.3f, 1f - Mathf.Exp(-2.5f * realDt));
            _follow = Vector2.Lerp(_follow, hero, 1f - Mathf.Exp(-9f * realDt));
            Vector2 focus = _follow + _lookAhead;

            if (_nudge > 0f)
            {
                _nudge = Mathf.Max(0f, _nudge - realDt);
                float k = Mathf.Sin(Mathf.Clamp01(_nudge / 1.8f) * Mathf.PI);
                focus += Vector2.ClampMagnitude(_nudgeTarget - focus, 5f) * k;
            }

            if (trauma > 0f)
            {
                float power = trauma * trauma * 0.55f;
                float t = Time.unscaledTime * 38f;
                focus += new Vector2(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * power;
            }

            float tan = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            float distance = Mathf.Clamp(VisibleWidth * 0.5f / (tan * Mathf.Max(0.25f, _camera.aspect)), 24f, 46f);
            Quaternion rotation = Quaternion.Euler(Pitch, 0f, 0f);
            // Look slightly ahead of the hero so the hero sits a touch below the middle, clear of the bottom bar's thumb zone.
            var target = new Vector3(focus.x, 0.8f, focus.y + 0.7f);
            _camera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);

            float height = distance * Mathf.Sin(Pitch * Mathf.Deg2Rad);
            float centre = height / Mathf.Tan(Pitch * Mathf.Deg2Rad);
            Up = height / Mathf.Tan((Pitch - FieldOfView * 0.5f) * Mathf.Deg2Rad) - centre;
            Down = centre - height / Mathf.Tan((Pitch + FieldOfView * 0.5f) * Mathf.Deg2Rad);
            HalfWidth = distance * tan * _camera.aspect * 1.12f;
        }
    }
}
