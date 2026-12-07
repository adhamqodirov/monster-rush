using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterRush.Presentation.World
{
    /// <summary>
    /// Immediate-mode instanced drawing: each frame the systems add (mesh, material) instances, then <see cref="Submit"/> issues
    /// one instanced draw per batch of up to 100. Buckets and arrays are reused, so a steady frame allocates nothing.
    /// </summary>
    public sealed class WorldRenderer
    {
        private const int PerDraw = 100;

        private static readonly int TintId = Shader.PropertyToID("_InstTint");
        private static readonly int FlashId = Shader.PropertyToID("_InstFlash");

        private sealed class Bucket
        {
            public Mesh Mesh;
            public int SubMesh;
            public Material Material;
            public bool CastShadows;
            public Matrix4x4[] Matrices = new Matrix4x4[16];
            public Vector4[] Tints = new Vector4[16];
            public Vector4[] Flashes = new Vector4[16];
            public int Count;
        }

        private readonly struct Key : IEquatable<Key>
        {
            private readonly int _mesh, _material, _extra;

            public Key(Mesh mesh, int subMesh, Material material, bool shadows)
            {
                _mesh = mesh.GetInstanceID();
                _material = material.GetInstanceID();
                _extra = subMesh * 2 + (shadows ? 1 : 0);
            }

            public bool Equals(Key other) => _mesh == other._mesh && _material == other._material && _extra == other._extra;

            public override int GetHashCode() => (_mesh * 397 ^ _material) * 397 ^ _extra;
        }

        private readonly Dictionary<Key, Bucket> _buckets = new Dictionary<Key, Bucket>(256);
        private readonly List<Bucket> _order = new List<Bucket>(256);
        private readonly Vector4[] _tintScratch = new Vector4[PerDraw];
        private readonly Vector4[] _flashScratch = new Vector4[PerDraw];
        private MaterialPropertyBlock _block;

        /// <summary>Instances queued for the last frame (debug overlay).</summary>
        public int Instances { get; private set; }

        public void Clear()
        {
            for (int i = 0; i < _order.Count; i++)
            {
                _order[i].Count = 0;
            }

            Instances = 0;
        }

        public void Add(Mesh mesh, int subMesh, Material material, in Matrix4x4 matrix, Color tint, Vector4 flash, bool castShadows = false)
        {
            var key = new Key(mesh, subMesh, material, castShadows);
            if (!_buckets.TryGetValue(key, out Bucket b))
            {
                b = new Bucket { Mesh = mesh, SubMesh = subMesh, Material = material, CastShadows = castShadows };
                _buckets.Add(key, b);
                _order.Add(b);
            }

            if (b.Count == b.Matrices.Length)
            {
                int size = b.Count * 2;
                Array.Resize(ref b.Matrices, size);
                Array.Resize(ref b.Tints, size);
                Array.Resize(ref b.Flashes, size);
            }

            b.Matrices[b.Count] = matrix;
            b.Tints[b.Count] = tint.linear;
            b.Flashes[b.Count] = flash;
            b.Count++;
            Instances++;
        }

        public void Add(Model model, in Matrix4x4 matrix, Color tint, Vector4 flash, bool castShadows = false)
        {
            MeshPart[] parts = model.Parts;
            for (int i = 0; i < parts.Length; i++)
            {
                Add(parts[i].Mesh, parts[i].SubMesh, parts[i].Material, matrix, tint, flash, castShadows);
            }
        }

        /// <summary>An effect quad; <paramref name="color"/> is already linear and may be above 1 so it blooms.</summary>
        public void AddFx(Mesh mesh, Material material, in Matrix4x4 matrix, Color color)
        {
            Add(mesh, 0, material, matrix, Color.white, Vector4.zero);
            Bucket b = _buckets[new Key(mesh, 0, material, false)];
            b.Tints[b.Count - 1] = new Vector4(color.r, color.g, color.b, color.a);
        }

        public void Submit()
        {
            if (_block == null)
            {
                _block = new MaterialPropertyBlock();
            }

            for (int i = 0; i < _order.Count; i++)
            {
                Bucket b = _order[i];
                for (int start = 0; start < b.Count; start += PerDraw)
                {
                    int count = Mathf.Min(PerDraw, b.Count - start);
                    Array.Copy(b.Tints, start, _tintScratch, 0, count);
                    Array.Copy(b.Flashes, start, _flashScratch, 0, count);
                    _block.SetVectorArray(TintId, _tintScratch);
                    _block.SetVectorArray(FlashId, _flashScratch);
                    var parameters = new RenderParams(b.Material)
                    {
                        matProps = _block,
                        shadowCastingMode = b.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = true
                    };
                    Graphics.RenderMeshInstanced(parameters, b.Mesh, b.SubMesh, b.Matrices, count, start);
                }
            }
        }
    }
}
