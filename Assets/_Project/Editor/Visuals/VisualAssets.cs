using System.IO;
using UnityEditor;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>Small helpers for the visual builder: generated materials, textures and meshes that keep their GUIDs on rebuild.</summary>
    internal static class VisualAssets
    {
        public const string Generated = "Assets/_Project/Generated";

        public static Material Material(string name, string shader)
        {
            string path = Generated + "/Materials/" + name + ".mat";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader)) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find(shader);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Mesh Mesh(string name, Mesh source)
        {
            string path = Generated + "/Meshes/" + name + ".asset";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                source.name = name;
                AssetDatabase.CreateAsset(source, path);
                return source;
            }

            mesh.Clear();
            mesh.indexFormat = source.indexFormat;
            mesh.vertices = source.vertices;
            mesh.normals = source.normals;
            mesh.uv = source.uv;
            mesh.colors32 = source.colors32;
            mesh.triangles = source.triangles;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Object.DestroyImmediate(source);
            return mesh;
        }

        public static Texture2D Texture(string name, int size, System.Func<float, float, Color> pixel, bool repeat, bool linear = false)
        {
            string path = Generated + "/Textures/" + name + ".png";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = pixel((x + 0.5f) / size, (y + 0.5f) / size);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = !linear;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Tileable value noise: <paramref name="period"/> lattice cells across the 0..1 range.</summary>
        public static float Noise(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            float H(int ix, int iy)
            {
                ix = ((ix % period) + period) % period;
                iy = ((iy % period) + period) % period;
                unchecked
                {
                    int h = ix * 374761393 + iy * 668265263 + seed * 982451653;
                    h = (h ^ (h >> 13)) * 1274126177;
                    return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
                }
            }

            return Mathf.Lerp(Mathf.Lerp(H(x0, y0), H(x0 + 1, y0), fx), Mathf.Lerp(H(x0, y0 + 1), H(x0 + 1, y0 + 1), fx), fy);
        }

        public static float Fbm(float u, float v, int period, int seed) =>
            Noise(u, v, period, seed) * 0.55f + Noise(u, v, period * 2, seed + 1) * 0.3f + Noise(u, v, period * 4, seed + 2) * 0.15f;
    }
}
