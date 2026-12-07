using System;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>
    /// Uniform grid hashed into a fixed table: rebuilt every frame from enemy positions with zero allocations
    /// (linked lists through an int array). Used for separation, projectile hits, aura/axe hits and pickup magnets.
    /// Buckets may contain neighbours from hash collisions, so callers still do the exact distance test.
    /// </summary>
    public sealed class SpatialHash
    {
        private const int TableSize = 4096;
        private readonly int[] _heads = new int[TableSize];
        private readonly int[] _next;
        private readonly int[] _seen = new int[64];
        private readonly float _inverseCell;

        public SpatialHash(int capacity, float cellSize)
        {
            _next = new int[capacity];
            _inverseCell = 1f / cellSize;
            Clear();
        }

        public void Clear()
        {
            for (int i = 0; i < TableSize; i++)
            {
                _heads[i] = -1;
            }
        }

        public void Insert(int id, Vector2 position)
        {
            int key = Key(Mathf.FloorToInt(position.x * _inverseCell), Mathf.FloorToInt(position.y * _inverseCell));
            _next[id] = _heads[key];
            _heads[key] = id;
        }

        /// <summary>Writes candidate ids from every cell overlapping the circle into <paramref name="results"/>; returns the count.</summary>
        public int Query(Vector2 position, float radius, int[] results)
        {
            int minX = Mathf.FloorToInt((position.x - radius) * _inverseCell);
            int maxX = Mathf.FloorToInt((position.x + radius) * _inverseCell);
            int minY = Mathf.FloorToInt((position.y - radius) * _inverseCell);
            int maxY = Mathf.FloorToInt((position.y + radius) * _inverseCell);
            int count = 0;
            int seenCount = 0;
            for (int cy = minY; cy <= maxY; cy++)
            {
                for (int cx = minX; cx <= maxX; cx++)
                {
                    int key = Key(cx, cy);
                    bool duplicate = false;
                    for (int s = 0; s < seenCount; s++)
                    {
                        if (_seen[s] == key)
                        {
                            duplicate = true;
                            break;
                        }
                    }

                    if (duplicate)
                    {
                        continue;
                    }

                    if (seenCount < _seen.Length)
                    {
                        _seen[seenCount++] = key;
                    }

                    for (int id = _heads[key]; id >= 0; id = _next[id])
                    {
                        if (count >= results.Length)
                        {
                            return count;
                        }

                        results[count++] = id;
                    }
                }
            }

            return count;
        }

        private static int Key(int cx, int cy) => ((cx * 73856093) ^ (cy * 19349663)) & (TableSize - 1);
    }
}
