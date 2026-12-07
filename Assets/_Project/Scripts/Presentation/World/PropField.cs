using System.Collections.Generic;
using UnityEngine;

namespace MonsterRush.Presentation.World
{
    /// <summary>
    /// Endless meadow dressing: each chunk's trees, bushes, rocks and flowers are generated deterministically from its
    /// coordinates, cached while near, and drawn instanced. Nothing has a collider.
    /// </summary>
    public sealed class PropField
    {
        private const float ChunkSize = 12f;
        private const float ViewHalfWidth = 13f;
        private const float ViewBack = 13f;
        private const float ViewAhead = 27f;

        private struct Prop
        {
            public int Visual;
            public Vector2 Pos;
            public Matrix4x4 Matrix;
            public Color Tint;
            public float Scale;
        }

        private readonly VisualLibrary _library;
        private readonly Dictionary<long, Prop[]> _chunks = new Dictionary<long, Prop[]>();
        private readonly List<long> _stale = new List<long>();
        private readonly List<int>[] _byKind = new List<int>[7];
        private int _lastCx = int.MinValue, _lastCz = int.MinValue;

        public PropField(VisualLibrary library)
        {
            _library = library;
            for (int i = 0; i < _byKind.Length; i++)
            {
                _byKind[i] = new List<int>();
            }

            for (int i = 0; i < library.Props.Length; i++)
            {
                _byKind[(int)library.Props[i].Kind].Add(i);
            }
        }

        public void Draw(WorldRenderer renderer, Vector2 focus, bool low)
        {
            int x0 = Mathf.FloorToInt((focus.x - ViewHalfWidth) / ChunkSize), x1 = Mathf.FloorToInt((focus.x + ViewHalfWidth) / ChunkSize);
            int z0 = Mathf.FloorToInt((focus.y - ViewBack) / ChunkSize), z1 = Mathf.FloorToInt((focus.y + ViewAhead) / ChunkSize);
            Forget(focus);

            var flat = Matrix4x4.Scale(Vector3.one);
            for (int cz = z0; cz <= z1; cz++)
            {
                for (int cx = x0; cx <= x1; cx++)
                {
                    long key = Key(cx, cz);
                    if (!_chunks.TryGetValue(key, out Prop[] props))
                    {
                        props = Populate(cx, cz);
                        _chunks.Add(key, props);
                    }

                    for (int i = 0; i < props.Length; i++)
                    {
                        Prop p = props[i];
                        float dx = p.Pos.x - focus.x, dz = p.Pos.y - focus.y;
                        if (dx < -ViewHalfWidth || dx > ViewHalfWidth || dz < -ViewBack || dz > ViewAhead)
                        {
                            continue;
                        }

                        PropVisual visual = _library.Props[p.Visual];
                        if (low && (visual.Kind == PropKind.Grass || visual.Kind == PropKind.Pebble) && (i & 1) == 0)
                        {
                            continue;
                        }

                        renderer.Add(visual.Model, p.Matrix, p.Tint, Vector4.zero, !low && visual.CastShadows);
                        if (low && visual.ShadowRadius > 0f)
                        {
                            flat = Matrix4x4.TRS(new Vector3(p.Pos.x, 0.02f, p.Pos.y), Quaternion.identity, Vector3.one * (visual.ShadowRadius * 2f * p.Scale));
                            renderer.AddFx(_library.FlatQuad, _library.Shadow, flat, Color.white);
                        }
                    }
                }
            }
        }

        private static long Key(int x, int z) => ((long)x << 32) | (uint)z;

        private void Forget(Vector2 focus)
        {
            int cx = Mathf.FloorToInt(focus.x / ChunkSize), cz = Mathf.FloorToInt(focus.y / ChunkSize);
            if (cx == _lastCx && cz == _lastCz)
            {
                return;
            }

            _lastCx = cx;
            _lastCz = cz;
            _stale.Clear();
            foreach (KeyValuePair<long, Prop[]> pair in _chunks)
            {
                int px = (int)(pair.Key >> 32);
                int pz = (int)(pair.Key & 0xFFFFFFFF);
                if (Mathf.Abs(px - cx) > 3 || Mathf.Abs(pz - cz) > 4)
                {
                    _stale.Add(pair.Key);
                }
            }

            for (int i = 0; i < _stale.Count; i++)
            {
                _chunks.Remove(_stale[i]);
            }
        }

        private Prop[] Populate(int cx, int cz)
        {
            var list = new List<Prop>(64);
            var rng = new System.Random(cx * 73856093 ^ cz * 19349663 ^ 0x5EED);
            Scatter(list, rng, cx, cz, PropKind.Tree, rng.Next(1, 4), 0.8f, 1.15f, 6.5f);
            Scatter(list, rng, cx, cz, PropKind.Rock, rng.Next(0, 3), 0.6f, 1.2f, 3f);
            Scatter(list, rng, cx, cz, PropKind.Bush, rng.Next(1, 4), 0.7f, 1.2f, 3f);
            Scatter(list, rng, cx, cz, PropKind.Mushroom, rng.Next(0, 3), 0.8f, 1.3f, 1.5f);
            Scatter(list, rng, cx, cz, PropKind.Pebble, rng.Next(3, 7), 0.8f, 1.4f, 0f);

            // Grass and flowers grow in little clumps, which reads better than an even sprinkle.
            Clumps(list, rng, cx, cz, PropKind.Grass, rng.Next(5, 8), 5);
            Clumps(list, rng, cx, cz, PropKind.Flower, rng.Next(1, 4), 3);
            return list.ToArray();
        }

        private void Scatter(List<Prop> list, System.Random rng, int cx, int cz, PropKind kind, int count, float min, float max, float clear)
        {
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector2((cx + (float)rng.NextDouble()) * ChunkSize, (cz + (float)rng.NextDouble()) * ChunkSize);
                if (pos.sqrMagnitude >= clear * clear && !(kind == PropKind.Tree && InMenuSightLine(pos)))
                {
                    Add(list, rng, kind, pos, Mathf.Lerp(min, max, (float)rng.NextDouble()));
                }
            }
        }

        // The menu camera orbits behind the spawn point (up to about 15 units): no trees may stand between it and the hero.
        private static bool InMenuSightLine(Vector2 pos) =>
            pos.y < 2f && pos.sqrMagnitude < 18f * 18f && Mathf.Abs(pos.x) < 5f - pos.y * 0.9f;

        private void Clumps(List<Prop> list, System.Random rng, int cx, int cz, PropKind kind, int clumps, int perClump)
        {
            for (int c = 0; c < clumps; c++)
            {
                var centre = new Vector2((cx + (float)rng.NextDouble()) * ChunkSize, (cz + (float)rng.NextDouble()) * ChunkSize);
                List<int> options = _byKind[(int)kind];
                if (options.Count == 0)
                {
                    return;
                }

                int visual = options[rng.Next(options.Count)];
                for (int i = 0; i < perClump; i++)
                {
                    Vector2 pos = centre + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 1.8f;
                    Add(list, rng, kind, pos, Mathf.Lerp(0.7f, 1.25f, (float)rng.NextDouble()), visual);
                }
            }
        }

        private void Add(List<Prop> list, System.Random rng, PropKind kind, Vector2 pos, float scale, int visual = -1)
        {
            List<int> options = _byKind[(int)kind];
            if (options.Count == 0)
            {
                return;
            }

            float shade = 0.88f + (float)rng.NextDouble() * 0.24f;
            list.Add(new Prop
            {
                Visual = visual >= 0 ? visual : options[rng.Next(options.Count)],
                Pos = pos,
                Scale = scale,
                Matrix = Matrix4x4.TRS(new Vector3(pos.x, 0f, pos.y), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * scale),
                Tint = new Color(shade, shade, shade * 0.97f, 1f)
            });
        }
    }
}
