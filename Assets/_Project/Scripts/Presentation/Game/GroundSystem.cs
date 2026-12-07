using System.Collections.Generic;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>
    /// Infinite-feeling ground: one tiled sprite that snaps to the tile grid under the camera, plus props (graves, trees, rocks)
    /// scattered deterministically per chunk and created/released as chunks enter and leave the hero's neighbourhood.
    /// </summary>
    public sealed class GroundSystem
    {
        private const float ChunkSize = 14f;
        private const float TileWorldSize = 2f;

        private readonly SpriteRenderer _ground;
        private readonly SpritePool _props;
        private readonly Dictionary<long, List<SpriteRenderer>> _chunks = new Dictionary<long, List<SpriteRenderer>>();
        private readonly List<long> _stale = new List<long>();
        private int _lastCx = int.MinValue, _lastCy = int.MinValue;

        public GroundSystem(Transform parent)
        {
            var go = new GameObject("Ground");
            go.transform.SetParent(parent, false);
            _ground = go.AddComponent<SpriteRenderer>();
            _ground.sharedMaterial = GameSprites.Material;
            _ground.sprite = GameSprites.Ground;
            _ground.drawMode = SpriteDrawMode.Tiled;
            _ground.size = new Vector2(56f, 64f);
            _ground.sortingOrder = -30000;
            _props = new SpritePool(parent, "Prop", 90);
        }

        public void Update(Vector2 focus)
        {
            _ground.transform.position = new Vector3(
                Mathf.Round(focus.x / TileWorldSize) * TileWorldSize,
                Mathf.Round(focus.y / TileWorldSize) * TileWorldSize, 0f);

            int cx = Mathf.FloorToInt(focus.x / ChunkSize);
            int cy = Mathf.FloorToInt(focus.y / ChunkSize);
            if (cx == _lastCx && cy == _lastCy)
            {
                return;
            }

            _lastCx = cx;
            _lastCy = cy;
            for (int y = cy - 1; y <= cy + 1; y++)
            {
                for (int x = cx - 1; x <= cx + 1; x++)
                {
                    long key = Key(x, y);
                    if (!_chunks.ContainsKey(key))
                    {
                        _chunks[key] = Populate(x, y);
                    }
                }
            }

            _stale.Clear();
            foreach (KeyValuePair<long, List<SpriteRenderer>> pair in _chunks)
            {
                int px = (int)(pair.Key >> 32);
                int py = (int)(pair.Key & 0xFFFFFFFF);
                if (Mathf.Abs(px - cx) > 1 || Mathf.Abs(py - cy) > 1)
                {
                    _stale.Add(pair.Key);
                }
            }

            foreach (long key in _stale)
            {
                foreach (SpriteRenderer sr in _chunks[key])
                {
                    _props.Release(sr);
                }

                _chunks.Remove(key);
            }
        }

        private static long Key(int x, int y) => ((long)x << 32) | (uint)y;

        private List<SpriteRenderer> Populate(int cx, int cy)
        {
            var list = new List<SpriteRenderer>(10);
            var rng = new System.Random(cx * 73856093 ^ cy * 19349663 ^ 0x5EED);
            int count = 7 + rng.Next(6);
            for (int i = 0; i < count; i++)
            {
                float x = (cx + (float)rng.NextDouble()) * ChunkSize;
                float y = (cy + (float)rng.NextDouble()) * ChunkSize;
                if (x * x + y * y < 9f)
                {
                    continue; // keep the spawn point clear
                }

                double r = rng.NextDouble();
                Sprite sprite = r < 0.4 ? GameSprites.Tuft : r < 0.6 ? GameSprites.Rock : r < 0.72 ? GameSprites.Bones : r < 0.87 ? GameSprites.Tombstone : GameSprites.DeadTree;
                float scale = sprite == GameSprites.Tuft ? 1f : sprite == GameSprites.DeadTree ? 2.2f : 1.5f;
                SpriteRenderer sr = _props.Get(sprite, -Mathf.RoundToInt(y * 10f));
                sr.transform.position = new Vector3(x, y, 0f);
                sr.transform.localScale = Vector3.one * scale;
                sr.flipX = rng.NextDouble() < 0.5;
                list.Add(sr);
            }

            return list;
        }
    }
}
