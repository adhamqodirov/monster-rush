using TMPro;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>
    /// Pooled visual effects: particles, expanding rings, lightning beams and floating damage numbers.
    /// Everything is preallocated; spawning an effect only reuses a slot.
    /// </summary>
    public sealed class FxSystem
    {
        private struct Particle
        {
            public bool Alive;
            public SpriteRenderer Sr;
            public Vector2 Pos, Vel;
            public float Life, Max, Size0, Size1, Drag, Gravity;
            public Color Color;
        }

        private struct Number
        {
            public bool Alive;
            public TextMeshPro Text;
            public Vector2 Pos;
            public float Life, Max, Scale;
        }

        private struct BeamFx
        {
            public bool Alive;
            public SpriteRenderer Sr;
            public float Life, Max;
        }

        private readonly Particle[] _particles = new Particle[320];
        private readonly Number[] _numbers = new Number[36];
        private readonly BeamFx[] _beams = new BeamFx[24];
        private int _particleCursor, _numberCursor, _beamCursor;

        public float Trauma { get; private set; }
        public float HitStopLeft { get; private set; }

        public FxSystem(Transform parent)
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                SpriteRenderer sr = NewSprite(parent, "Particle");
                sr.gameObject.SetActive(false);
                _particles[i].Sr = sr;
            }

            for (int i = 0; i < _beams.Length; i++)
            {
                SpriteRenderer sr = NewSprite(parent, "Beam");
                sr.sprite = GameSprites.Beam;
                sr.sortingOrder = 4000;
                sr.gameObject.SetActive(false);
                _beams[i].Sr = sr;
            }

            for (int i = 0; i < _numbers.Length; i++)
            {
                var go = new GameObject("Number");
                go.transform.SetParent(parent, false);
                var text = go.AddComponent<TextMeshPro>();
                if (Fonts.Main != null)
                {
                    text.font = Fonts.Main;
                }

                text.alignment = TextAlignmentOptions.Center;
                text.fontStyle = FontStyles.Bold;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.rectTransform.sizeDelta = new Vector2(6f, 2f);
                text.fontSize = 4f;
                text.GetComponent<MeshRenderer>().sortingOrder = 5000;
                go.SetActive(false);
                _numbers[i].Text = text;
            }
        }

        private static SpriteRenderer NewSprite(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = GameSprites.Material;
            return sr;
        }

        // ----- spawning -----

        public void Burst(Vector2 pos, int count, Color color, float speed, float life, float size, Sprite sprite = null, float gravity = 0f)
        {
            sprite = sprite ?? GameSprites.Puff;
            for (int i = 0; i < count; i++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                float v = speed * (0.35f + Random.value * 0.65f);
                Emit(sprite, pos, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * v, color, life * (0.6f + Random.value * 0.4f), size, 0f, 3f, gravity);
            }
        }

        /// <summary>Expanding ring (shockwave, aura pulse, boss slam telegraph).</summary>
        public void Ring(Vector2 pos, float radius, float duration, Color color, bool shrink = false)
        {
            float full = radius * 2f / 4f; // the ring sprite is 4 world units wide
            Emit(GameSprites.Ring, pos, Vector2.zero, color, duration, shrink ? full : 0.05f, shrink ? 0.05f : full, 0f, 0f, -50);
        }

        private void Emit(Sprite sprite, Vector2 pos, Vector2 vel, Color color, float life, float size0, float size1, float drag, float gravity, int order = 3000)
        {
            _particleCursor = (_particleCursor + 1) % _particles.Length;
            ref Particle p = ref _particles[_particleCursor];
            p.Alive = true;
            p.Pos = pos;
            p.Vel = vel;
            p.Life = p.Max = life;
            p.Size0 = size0;
            p.Size1 = size1;
            p.Drag = drag;
            p.Gravity = gravity;
            p.Color = color;
            p.Sr.sprite = sprite;
            p.Sr.sortingOrder = order == -50 ? 100 : order;
            p.Sr.color = color;
            p.Sr.transform.position = pos;
            p.Sr.transform.localScale = Vector3.one * size0;
            p.Sr.transform.rotation = Quaternion.identity;
            p.Sr.gameObject.SetActive(true);
        }

        /// <summary>Particle with an explicit target size (used for sparkles and trails).</summary>
        public void Spark(Vector2 pos, Color color, float size, float life)
        {
            Emit(GameSprites.Square, pos + Random.insideUnitCircle * 0.2f, new Vector2(0f, 1f), color, life, size, 0f, 2f, 0f);
        }

        public void Beam(Vector2 a, Vector2 b, float thickness, Color color, float life)
        {
            _beamCursor = (_beamCursor + 1) % _beams.Length;
            ref BeamFx beam = ref _beams[_beamCursor];
            Vector2 d = b - a;
            float length = d.magnitude;
            beam.Alive = true;
            beam.Life = beam.Max = life;
            Transform t = beam.Sr.transform;
            t.position = (a + b) * 0.5f;
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            t.localScale = new Vector3(length / 0.25f, thickness / 0.25f, 1f);
            beam.Sr.color = color;
            beam.Sr.gameObject.SetActive(true);
        }

        public void DamageNumber(Vector2 pos, int amount, bool crit, bool hero = false)
        {
            _numberCursor = (_numberCursor + 1) % _numbers.Length;
            ref Number n = ref _numbers[_numberCursor];
            n.Alive = true;
            n.Pos = pos + new Vector2(Random.Range(-0.25f, 0.25f), 0.5f);
            n.Life = n.Max = crit ? 0.9f : 0.65f;
            n.Scale = crit ? 1.5f : 1f;
            n.Text.color = hero ? new Color(1f, 0.35f, 0.35f) : crit ? new Color(1f, 0.85f, 0.2f) : Color.white;
            n.Text.SetText("{0}", amount);
            n.Text.transform.position = n.Pos;
            n.Text.transform.localScale = Vector3.one * n.Scale;
            n.Text.gameObject.SetActive(true);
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
                if (!p.Alive)
                {
                    continue;
                }

                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.Alive = false;
                    p.Sr.gameObject.SetActive(false);
                    continue;
                }

                float k = 1f - p.Life / p.Max;
                p.Vel *= Mathf.Max(0f, 1f - p.Drag * dt);
                p.Vel.y -= p.Gravity * dt;
                p.Pos += p.Vel * dt;
                Transform t = p.Sr.transform;
                t.position = p.Pos;
                t.localScale = Vector3.one * Mathf.Lerp(p.Size0, p.Size1, k);
                Color c = p.Color;
                c.a *= 1f - k * k;
                p.Sr.color = c;
            }

            for (int i = 0; i < _beams.Length; i++)
            {
                ref BeamFx b = ref _beams[i];
                if (!b.Alive)
                {
                    continue;
                }

                b.Life -= realDt;
                if (b.Life <= 0f)
                {
                    b.Alive = false;
                    b.Sr.gameObject.SetActive(false);
                    continue;
                }

                Color c = b.Sr.color;
                c.a = b.Life / b.Max;
                b.Sr.color = c;
            }

            for (int i = 0; i < _numbers.Length; i++)
            {
                ref Number n = ref _numbers[i];
                if (!n.Alive)
                {
                    continue;
                }

                n.Life -= realDt;
                if (n.Life <= 0f)
                {
                    n.Alive = false;
                    n.Text.gameObject.SetActive(false);
                    continue;
                }

                float k = 1f - n.Life / n.Max;
                n.Pos.y += realDt * (1.6f - k);
                Transform t = n.Text.transform;
                t.position = n.Pos;
                float pop = k < 0.2f ? Mathf.Lerp(0.6f, 1.15f, k / 0.2f) : Mathf.Lerp(1.15f, 1f, (k - 0.2f) / 0.8f);
                t.localScale = Vector3.one * n.Scale * pop;
                Color c = n.Text.color;
                c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                n.Text.color = c;
            }
        }
    }
}
