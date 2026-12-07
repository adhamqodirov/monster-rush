using System.Collections.Generic;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>The few shapes no pack provides: effect quads, the ground, gems, projectiles and the magnet.</summary>
    internal static class ProceduralMeshes
    {
        private sealed class Builder
        {
            private readonly List<Vector3> _v = new List<Vector3>();
            private readonly List<int> _t = new List<int>();

            public void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = _v.Count;
                _v.Add(a);
                _v.Add(b);
                _v.Add(c);
                _t.Add(i);
                _t.Add(i + 1);
                _t.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            /// <summary>Flat-shaded mesh (every triangle has its own vertices).</summary>
            public Mesh Build()
            {
                var mesh = new Mesh();
                mesh.SetVertices(_v);
                mesh.SetTriangles(_t, 0);
                mesh.uv = new Vector2[_v.Count];
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Mesh FourCorners(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32[] colors, Vector2[] uv)
        {
            var mesh = new Mesh
            {
                vertices = new[] { a, b, c, d },
                uv = uv,
                colors32 = colors,
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static readonly Color32 White = new Color32(255, 255, 255, 255);
        private static readonly Color32 Clear = new Color32(255, 255, 255, 0);

        private static Vector2[] Uv => new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };

        /// <summary>Unit quad in XY (billboards).</summary>
        public static Mesh Quad() => FourCorners(new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f),
            new[] { White, White, White, White }, Uv);

        /// <summary>Unit quad lying on the ground (XZ).</summary>
        public static Mesh FlatQuad(float size = 1f)
        {
            float h = size * 0.5f;
            return FourCorners(new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h), new[] { White, White, White, White }, Uv);
        }

        /// <summary>Ground strip along Z, opaque at the head (+Z) and clear at the tail; V runs across the strip.</summary>
        public static Mesh Trail() => FourCorners(new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f),
            new[] { Clear, White, White, Clear }, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });

        public static Mesh Octahedron(float rx, float ry, float rz)
        {
            var b = new Builder();
            Vector3 u = Vector3.up * ry, d = Vector3.down * ry, r = Vector3.right * rx, l = Vector3.left * rx, f = Vector3.forward * rz, k = Vector3.back * rz;
            b.Triangle(u, f, r);
            b.Triangle(u, r, k);
            b.Triangle(u, k, l);
            b.Triangle(u, l, f);
            b.Triangle(d, r, f);
            b.Triangle(d, k, r);
            b.Triangle(d, l, k);
            b.Triangle(d, f, l);
            return b.Build();
        }

        /// <summary>An arrow pointing along +Z: shaft, head and two fletchings.</summary>
        public static Mesh Arrow()
        {
            var b = new Builder();
            void Box(Vector3 c, Vector3 h)
            {
                Vector3 P(int x, int y, int z) => c + new Vector3(h.x * x, h.y * y, h.z * z);
                b.Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
                b.Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1));
                b.Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
                b.Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1));
                b.Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1));
                b.Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            }

            Box(Vector3.zero, new Vector3(0.025f, 0.025f, 0.36f));
            var tip = new Vector3(0f, 0f, 0.56f);
            Vector3 top = new Vector3(0, 0.05f, 0.32f), bottom = new Vector3(0, -0.05f, 0.32f), left = new Vector3(-0.11f, 0, 0.32f), right = new Vector3(0.11f, 0, 0.32f);
            b.Triangle(tip, right, top);
            b.Triangle(tip, top, left);
            b.Triangle(tip, left, bottom);
            b.Triangle(tip, bottom, right);
            b.Quad(left, top, right, bottom);
            Box(new Vector3(0f, 0f, -0.3f), new Vector3(0.09f, 0.006f, 0.07f));
            Box(new Vector3(0f, 0f, -0.3f), new Vector3(0.006f, 0.09f, 0.07f));
            return b.Build();
        }

        public static Mesh Sphere(float radius, int slices, int stacks)
        {
            var b = new Builder();
            Vector3 P(int i, int j)
            {
                float theta = Mathf.PI * j / stacks, phi = Mathf.PI * 2f * i / slices;
                return new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi)) * radius;
            }

            for (int j = 0; j < stacks; j++)
            {
                for (int i = 0; i < slices; i++)
                {
                    b.Triangle(P(i, j), P(i + 1, j), P(i + 1, j + 1));
                    b.Triangle(P(i, j), P(i + 1, j + 1), P(i, j + 1));
                }
            }

            return b.Build();
        }

        /// <summary>A horseshoe magnet standing upright (open side down).</summary>
        public static Mesh Magnet()
        {
            const float outer = 0.28f, inner = 0.13f, depth = 0.07f;
            var outline = new List<(Vector2 Out, Vector2 In)>
            {
                (new Vector2(outer, -0.2f), new Vector2(inner, -0.2f))
            };
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.PI * i / 10f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                outline.Add((dir * outer, dir * inner));
            }

            outline.Add((new Vector2(-outer, -0.2f), new Vector2(-inner, -0.2f)));

            var b = new Builder();
            Vector3 V(Vector2 p, float z) => new Vector3(p.x, p.y, z);
            for (int i = 0; i + 1 < outline.Count; i++)
            {
                var (o0, i0) = outline[i];
                var (o1, i1) = outline[i + 1];
                b.Quad(V(o0, -depth), V(i0, -depth), V(i1, -depth), V(o1, -depth));
                b.Quad(V(o0, depth), V(o1, depth), V(i1, depth), V(i0, depth));
                b.Quad(V(o0, -depth), V(o1, -depth), V(o1, depth), V(o0, depth));
                b.Quad(V(i0, -depth), V(i0, depth), V(i1, depth), V(i1, -depth));
            }

            var (a0, a1) = outline[0];
            var (c0, c1) = outline[outline.Count - 1];
            b.Quad(V(a0, -depth), V(a0, depth), V(a1, depth), V(a1, -depth));
            b.Quad(V(c1, -depth), V(c1, depth), V(c0, depth), V(c0, -depth));
            return b.Build();
        }
    }
}
