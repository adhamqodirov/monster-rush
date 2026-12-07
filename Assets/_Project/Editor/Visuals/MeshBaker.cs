using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterRush.Editor
{
    /// <summary>Collects triangles from imported meshes (skinned or static) into a lean mesh: positions, normals, one UV set.</summary>
    internal sealed class MeshBaker
    {
        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Vector3> _n = new List<Vector3>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<int> _t = new List<int>();

        public int VertexCount => _v.Count;

        public void Add(Mesh source, int subMesh, Matrix4x4 matrix)
        {
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector2[] uv = source.uv;
            int[] triangles = source.GetTriangles(subMesh);
            var map = new Dictionary<int, int>();
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            bool mirrored = matrix.determinant < 0f;
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    int old = triangles[i + (mirrored && k > 0 ? 3 - k : k)];
                    if (!map.TryGetValue(old, out int index))
                    {
                        index = _v.Count;
                        map.Add(old, index);
                        _v.Add(matrix.MultiplyPoint3x4(vertices[old]));
                        _n.Add(normals.Length > old ? normalMatrix.MultiplyVector(normals[old]).normalized : Vector3.up);
                        _uv.Add(uv.Length > old ? uv[old] : Vector2.zero);
                    }

                    _t.Add(index);
                }
            }
        }

        public Bounds Bounds
        {
            get
            {
                var bounds = new Bounds(_v[0], Vector3.zero);
                foreach (Vector3 p in _v)
                {
                    bounds.Encapsulate(p);
                }

                return bounds;
            }
        }

        public void Transform(Matrix4x4 matrix)
        {
            for (int i = 0; i < _v.Count; i++)
            {
                _v[i] = matrix.MultiplyPoint3x4(_v[i]);
                _n[i] = matrix.MultiplyVector(_n[i]).normalized;
            }
        }

        /// <summary>Rounds off foliage lighting: normals point away from the crown's centre and upward instead of per leaf card.</summary>
        public void SoftenNormals(float amount)
        {
            Vector3 centre = Bounds.center;
            for (int i = 0; i < _n.Count; i++)
            {
                Vector3 round = ((_v[i] - centre).normalized + Vector3.up * 0.8f).normalized;
                _n[i] = Vector3.Slerp(_n[i], round, amount).normalized;
            }
        }

        public Mesh ToMesh()
        {
            var mesh = new Mesh { indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(_v);
            mesh.SetNormals(_n);
            mesh.SetUVs(0, _uv);
            mesh.SetTriangles(_t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
