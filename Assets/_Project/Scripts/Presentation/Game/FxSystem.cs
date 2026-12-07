using MonsterRush.Presentation.World;
using TMPro;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>
    /// Pooled visual effects: glowing particles and ground rings (instanced), lightning (line renderers) and floating damage
    /// numbers (screen-space text placed over world positions). Everything is preallocated.
    /// </summary>
    public sealed class FxSystem
    {
        private const int BeamPoints = 9;

        private struct Particle
        {
            public Vector3 Pos, Vel;
            public float Life, Max, Size0, Size1, Drag, Gravity;
            public Color Color;
            public bool Spark;
        }

        private struct RingFx
        {
            public Vector3 Pos;
            public float Life, Max, Size0, Size1;
            public Color Color;
        }

        private struct Number
        {
            public TextMeshProUGUI Text;
            public Vector3 Pos;
            public float Life, Max, Scale;
        }

        private struct BeamFx
        {
            public LineRenderer Line;
            public float Life, Max, Width;
            public Color Color;
        }

        private readonly VisualLibrary _library;
        private readonly Camera _camera;
        private readonly Particle[] _particles = new Particle[360];
        private readonly RingFx[] _rings = new RingFx[32];
        private readonly Number[] _numbers = new Number[40];
        private readonly BeamFx[] _beams = new BeamFx[24];
        private readonly Vector3[] _points = new Vector3[BeamPoints];
        private int _particleCursor, _ringCursor, _numberCursor, _beamCursor;

        public float Trauma { get; private set; }
        public float HitStopLeft { get; private set; }

        public FxSystem(VisualLibrary library, Camera camera, Transform world, RectTransform numberLayer)
        {
            _library = library;
            _camera = camera;
            for (int i = 0; i < _beams.Length; i++)
            {
                var line = new GameObject("Beam").AddComponent<LineRenderer>();
                line.transform.SetParent(world, false);
                line.sharedMaterial = library.Streak;
                line.positionCount = BeamPoints;
                line.useWorldSpace = true;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.numCapVertices = 2;
                line.enabled = false;
                _beams[i].Line = line;
            }

            for (int i = 0; i < _numbers.Length; i++)
            {
                TextMeshProUGUI text = UI.Ui.Text("Number", numberLayer, "", 48f, Color.white, TextAlignmentOptions.Center, bold: true);
                text.rectTransform.sizeDelta = new Vector2(240f, 80f);
                text.outlineWidth = 0.25f;
                text.outlineColor = new Color32(30, 12, 8, 255);
                text.gameObject.SetActive(false);
                _numbers[i].Text = text;
            }
        }

        private static Color Hdr(Color c, float intensity)
        {
            Color l = c.linear;
            return new Color(l.r * intensity, l.g * intensity, l.b * intensity, c.a);
        }

        // ----- spawning -----

        public void Burst(Vector2 pos, int count, Color color, float speed, float life, float size, bool spark = false)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) + 0.3f;
                float v = speed * (0.3f + Random.value * 0.55f);
                Emit(Stage.ToWorld(pos, 0.6f), dir * v, Hdr(color, 2.2f), life * (0.6f + Random.value * 0.4f), size * (spark ? 1.4f : 1.1f), 0.05f, 3f, 5f, spark);
            }
        }

        /// <summary>A small rising twinkle (trails, gem sparkle).</summary>
        public void Spark(Vector2 pos, Color color, float size, float life)
        {
            Vector2 jitter = Random.insideUnitCircle * 0.2f;
            Emit(Stage.ToWorld(pos + jitter, 0.75f), new Vector3(0f, 0.8f, 0f), Hdr(color, 2.5f), life, size * 1.6f, 0f, 2f, 0f, true);
        }

        private void Emit(Vector3 pos, Vector3 vel, Color color, float life, float size0, float size1, float drag, float gravity, bool spark)
        {
            _particleCursor = (_particleCursor + 1) % _particles.Length;
            _particles[_particleCursor] = new Particle
            {
                Pos = pos, Vel = vel, Color = color, Life = life, Max = life, Size0 = size0, Size1 = size1,
                Drag = drag, Gravity = gravity, Spark = spark
            };
        }

        /// <summary>Expanding ground ring (shockwave, aura pulse); <paramref name="shrink"/> for boss slam telegraphs.</summary>
        public void Ring(Vector2 pos, float radius, float duration, Color color, bool shrink = false)
        {
            _ringCursor = (_ringCursor + 1) % _rings.Length;
            float full = radius * 2.1f;
            _rings[_ringCursor] = new RingFx
            {
                Pos = Stage.ToWorld(pos, 0.08f), Color = Hdr(color, 2f), Life = duration, Max = duration,
                Size0 = shrink ? full : 0.2f, Size1 = shrink ? 0.2f : full
            };
        }

        /// <summary>A jagged, glowing lightning bolt between two points.</summary>
        public void Beam(Vector3 a, Vector3 b, float thickness, Color color, float life)
        {
            _beamCursor = (_beamCursor + 1) % _beams.Length;
            ref BeamFx beam = ref _beams[_beamCursor];
            beam.Life = beam.Max = life;
            beam.Width = thickness;
            beam.Color = color;
            float jitter = Mathf.Min(0.45f, (b - a).magnitude * 0.12f);
            for (int i = 0; i < BeamPoints; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)(BeamPoints - 1));
                if (i > 0 && i < BeamPoints - 1)
                {
                    p += Random.insideUnitSphere * jitter;
                }

                _points[i] = p;
            }

            beam.Line.SetPositions(_points);
            beam.Line.widthMultiplier = thickness;
            beam.Line.startColor = beam.Line.endColor = color;
            beam.Line.enabled = true;
        }

        public void DamageNumber(Vector2 pos, int amount, bool crit, bool hero = false)
        {
            _numberCursor = (_numberCursor + 1) % _numbers.Length;
            ref Number n = ref _numbers[_numberCursor];
            n.Pos = Stage.ToWorld(pos + new Vector2(Random.Range(-0.25f, 0.25f), 0f), 1.3f);
            n.Life = n.Max = crit ? 0.9f : 0.65f;
            n.Scale = crit ? 1.55f : 1f;
            n.Text.color = hero ? new Color(1f, 0.35f, 0.3f) : crit ? new Color(1f, 0.85f, 0.15f) : Color.white;
            n.Text.SetText("{0}", amount);
            n.Text.gameObject.SetActive(true);
            Place(n);
        }

        private void Place(in Number n)
        {
            Vector3 view = _camera.WorldToViewportPoint(n.Pos);
            RectTransform rect = n.Text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(view.x, view.y);
            rect.anchoredPosition = Vector2.zero;
        }

        public void AddTrauma(float amount) => Trauma = Mathf.Min(1f, Trauma + amount);

        public void HitStop(float seconds) => HitStopLeft = Mathf.Max(HitStopLeft, seconds);

        // ----- per frame -----

        public void Update(float realDt, float dt)
        {
            Trauma = Mathf.Max(0f, Trauma - realDt * 1.8f);
            HitStopLeft = Mathf.Max(0f, HitStopLeft - realDt);

            for (int i = 0; i < _particles.Length; i++)
            {
                ref Particle p = ref _particles[i];
                if (p.Life <= 0f)
                {
                    continue;
                }

                p.Life -= dt;
                p.Vel *= Mathf.Max(0f, 1f - p.Drag * dt);
                p.Vel.y -= p.Gravity * dt;
                p.Pos += p.Vel * dt;
                p.Pos.y = Mathf.Max(0.05f, p.Pos.y);
            }

            for (int i = 0; i < _rings.Length; i++)
            {
                _rings[i].Life -= dt;
            }

            for (int i = 0; i < _beams.Length; i++)
            {
                ref BeamFx b = ref _beams[i];
                if (b.Life <= 0f)
                {
                    continue;
                }

                b.Life -= realDt;
                if (b.Life <= 0f)
                {
                    b.Line.enabled = false;
                    continue;
                }

                float k = b.Life / b.Max;
                b.Line.widthMultiplier = b.Width * k;
            }

            for (int i = 0; i < _numbers.Length; i++)
            {
                ref Number n = ref _numbers[i];
                if (n.Life <= 0f)
                {
                    continue;
                }

                n.Life -= realDt;
                if (n.Life <= 0f)
                {
                    n.Text.gameObject.SetActive(false);
                    continue;
                }

                float k = 1f - n.Life / n.Max;
                n.Pos.y += realDt * (1.8f - k);
                float pop = k < 0.2f ? Mathf.Lerp(0.6f, 1.2f, k / 0.2f) : Mathf.Lerp(1.2f, 1f, (k - 0.2f) / 0.8f);
                n.Text.rectTransform.localScale = Vector3.one * (n.Scale * pop);
                n.Text.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                Place(n);
            }
        }

        public void Draw(WorldRenderer renderer)
        {
            Quaternion face = _camera.transform.rotation;
            for (int i = 0; i < _particles.Length; i++)
            {
                ref Particle p = ref _particles[i];
                if (p.Life <= 0f)
                {
                    continue;
                }

                float k = 1f - p.Life / p.Max;
                Color c = p.Color;
                c.a *= 1f - k * k;
                float size = Mathf.Lerp(p.Size0, p.Size1, k);
                renderer.AddFx(_library.Quad, p.Spark ? _library.Spark : _library.Glow, Matrix4x4.TRS(p.Pos, face, Vector3.one * size), c);
            }

            for (int i = 0; i < _rings.Length; i++)
            {
                ref RingFx r = ref _rings[i];
                if (r.Life <= 0f)
                {
                    continue;
                }

                float k = 1f - r.Life / r.Max;
                Color c = r.Color;
                c.a *= 1f - k * k * k;
                renderer.AddFx(_library.FlatQuad, _library.Ring, Matrix4x4.TRS(r.Pos, Quaternion.identity, Vector3.one * Mathf.Lerp(r.Size0, r.Size1, k)), c);
            }
        }
    }
}
