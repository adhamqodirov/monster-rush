using System.Collections.Generic;
using System.IO;
using MonsterRush.Presentation.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterRush.Editor
{
    /// <summary>
    /// Builds every runtime 3D asset (materials, textures, meshes, hero prefabs, baked monsters, props) from the imported CC0
    /// packs and gathers them in Resources/Visuals/VisualLibrary. Safe to run again after changing the art.
    /// </summary>
    public static class VisualBuilder
    {
        private const string LibraryPath = "Assets/_Project/Resources/Visuals/VisualLibrary.asset";

        private static readonly Dictionary<string, string> NatureTextureByMaterial = new Dictionary<string, string>
        {
            { "Bark_NormalTree", "Bark_NormalTree" }, { "Leaves_NormalTree", "Leaves_NormalTree_C" },
            { "Leaves_TwistedTree", "Leaves_TwistedTree_C" }, { "Leaves_Pine", "Leaf_Pine_C" }, { "Leaves", "Leaves" },
            { "Grass", "Grass" }, { "Flowers", "Flowers" }, { "Mushrooms", "Mushrooms" }, { "Rocks", "Rocks_Diffuse" },
            { "PathRocks", "PathRocks_Diffuse" }
        };

        [MenuItem("Tools/MonsterRush/Build Visual Library")]
        public static void Build()
        {
            if (!File.Exists(Rendering3DSetup.HighPath))
            {
                Rendering3DSetup.Setup();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
            var library = AssetDatabase.LoadAssetAtPath<VisualLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<VisualLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.HighPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(Rendering3DSetup.HighPath);
            library.LowPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(Rendering3DSetup.LowPath);
            library.HighPost = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Rendering3DSetup.HighVolumePath);
            library.LowPost = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Rendering3DSetup.LowVolumePath);

            BuildEffects(library);
            library.Heroes = CharacterBuilder.BuildHeroes();
            library.Monsters = CharacterBuilder.BuildMonsters();
            Material monsters = Toon("Monsters", QuaterniusImporter.Monsters + "/Atlas_Monsters.png");
            monsters.SetFloat("_Rim", 0.45f);
            monsters.SetColor("_BaseColor", new Color(1.08f, 1.08f, 1.08f, 1f));
            library.MonsterMaterial = monsters;
            library.Props = BuildNature();
            BuildItems(library);

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[Visuals] Built " + LibraryPath);
        }

        private static Material Toon(string name, string texturePath)
        {
            Material material = VisualAssets.Material(name, "MonsterRush/Toon");
            material.SetTexture("_BaseMap", texturePath == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            return material;
        }

        private static Material Fx(string name, Texture2D texture, BlendMode destination, Color color, int queue = 3000)
        {
            Material material = VisualAssets.Material(name, "MonsterRush/Fx");
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)destination);
            material.SetColor("_BaseColor", color);
            material.renderQueue = queue;
            return material;
        }

        private static void BuildEffects(VisualLibrary library)
        {
            float Radius(float u, float v) => new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
            Color Alpha(float a) => new Color(1f, 1f, 1f, Mathf.Clamp01(a));

            Texture2D glow = VisualAssets.Texture("Glow", 128, (u, v) => Alpha(Mathf.Pow(Mathf.Clamp01(1f - Radius(u, v)), 2f)), false);
            Texture2D spark = VisualAssets.Texture("Spark", 128, (u, v) =>
            {
                float x = Mathf.Abs(u - 0.5f) * 2f, y = Mathf.Abs(v - 0.5f) * 2f;
                float cross = Mathf.Clamp01(1f - (x * 9f + y)) + Mathf.Clamp01(1f - (y * 9f + x));
                return Alpha(cross + Mathf.Pow(Mathf.Clamp01(1f - Radius(u, v) * 2.4f), 2f));
            }, false);
            Texture2D ring = VisualAssets.Texture("Ring", 256, (u, v) =>
            {
                float r = Radius(u, v);
                float edge = Mathf.Clamp01(1f - Mathf.Abs(r - 0.9f) / 0.07f);
                float inner = r < 0.9f ? Mathf.Pow(r / 0.9f, 6f) * 0.35f : 0f;
                float angle = Mathf.Atan2(v - 0.5f, u - 0.5f);
                float runes = r > 0.72f && r < 0.8f && Mathf.Repeat(angle * 12f / (Mathf.PI * 2f), 1f) < 0.45f ? 0.5f : 0f;
                return Alpha(edge + inner + runes);
            }, false);
            Texture2D blob = VisualAssets.Texture("Blob", 64, (u, v) => Alpha(Mathf.SmoothStep(0f, 1f, (1f - Radius(u, v)) * 1.7f)), false);
            Texture2D streak = VisualAssets.Texture("Streak", 64, (u, v) =>
            {
                float across = Mathf.Clamp01(1f - Mathf.Abs(v - 0.5f) * 2f);
                return Alpha(across * across + Mathf.Pow(across, 8f));
            }, false);

            library.Glow = Fx("FxGlow", glow, BlendMode.One, Color.white);
            library.Spark = Fx("FxSpark", spark, BlendMode.One, Color.white);
            library.Ring = Fx("FxRing", ring, BlendMode.One, Color.white);
            library.Streak = Fx("FxStreak", streak, BlendMode.One, Color.white);
            library.Shadow = Fx("FxShadow", blob, BlendMode.OneMinusSrcAlpha, new Color(0.02f, 0.03f, 0.01f, 0.5f), 2900);

            library.Quad = VisualAssets.Mesh("Quad", ProceduralMeshes.Quad());
            library.FlatQuad = VisualAssets.Mesh("FlatQuad", ProceduralMeshes.FlatQuad());
            library.Trail = VisualAssets.Mesh("Trail", ProceduralMeshes.Trail());
            library.GroundMesh = VisualAssets.Mesh("Ground", ProceduralMeshes.FlatQuad(110f));

            Texture2D noise = VisualAssets.Texture("GroundNoise", 512, (u, v) => new Color(
                Mathf.Clamp01((VisualAssets.Fbm(u, v, 6, 11) - 0.5f) * 1.5f + 0.5f),
                Mathf.Clamp01((VisualAssets.Fbm(u, v, 16, 23) - 0.5f) * 1.6f + 0.5f),
                Mathf.Clamp01((VisualAssets.Fbm(u, v, 4, 37) - 0.5f) * 1.3f + 0.5f), 1f), true, linear: true);
            Material ground = VisualAssets.Material("Ground", "MonsterRush/Ground");
            ground.SetTexture("_Noise", noise);
            ground.SetColor("_GrassA", new Color(0.22f, 0.41f, 0.12f));
            ground.SetColor("_GrassB", new Color(0.40f, 0.58f, 0.15f));
            ground.SetColor("_GrassC", new Color(0.58f, 0.62f, 0.17f));
            ground.SetColor("_Dirt", new Color(0.52f, 0.38f, 0.21f));
            library.GroundMaterial = ground;
        }

        // ----- nature -----

        private struct PropSpec
        {
            public string Name;
            public PropKind Kind;
            public float Size, ShadowRadius;
            public bool Shadows;
        }

        private static PropSpec P(string name, PropKind kind, float size, bool shadows = false, float shadowRadius = 0f) =>
            new PropSpec { Name = name, Kind = kind, Size = size, Shadows = shadows, ShadowRadius = shadowRadius };

        private static PropVisual[] BuildNature()
        {
            PropSpec[] specs =
            {
                P("CommonTree_1", PropKind.Tree, 4.4f, true, 1.3f), P("CommonTree_3", PropKind.Tree, 5.0f, true, 1.2f),
                P("CommonTree_5", PropKind.Tree, 4.0f, true, 1.2f), P("Pine_1", PropKind.Tree, 4.4f, true, 1.3f),
                P("Pine_2", PropKind.Tree, 4.8f, true, 1.4f),
                P("Bush_Common", PropKind.Bush, 0.9f, true, 0.6f), P("Bush_Common_Flowers", PropKind.Bush, 0.9f, true, 0.6f),
                P("Rock_Medium_1", PropKind.Rock, 0.85f, true, 0.7f), P("Rock_Medium_2", PropKind.Rock, 0.6f, true, 0.55f),
                P("Flower_3_Group", PropKind.Flower, 0.6f), P("Flower_4_Group", PropKind.Flower, 0.62f),
                P("Grass_Common_Short", PropKind.Grass, 0.46f), P("Grass_Wispy_Short", PropKind.Grass, 0.4f),
                P("Clover_1", PropKind.Grass, 0.3f), P("Plant_1", PropKind.Grass, 0.36f),
                P("Mushroom_Common", PropKind.Mushroom, 0.34f),
                P("Pebble_Round_1", PropKind.Pebble, 0.09f), P("Pebble_Round_3", PropKind.Pebble, 0.09f)
            };

            var result = new List<PropVisual>();
            foreach (PropSpec spec in specs)
            {
                result.Add(new PropVisual
                {
                    Name = spec.Name,
                    Kind = spec.Kind,
                    CastShadows = spec.Shadows,
                    ShadowRadius = spec.ShadowRadius,
                    Model = BuildNatureModel(spec)
                });
            }

            return result.ToArray();
        }

        private static Material NatureMaterial(string source, PropKind kind)
        {
            if (!NatureTextureByMaterial.TryGetValue(source, out string texture))
            {
                throw new System.InvalidOperationException("Unknown nature material " + source);
            }

            bool tree = kind == PropKind.Tree;
            bool foliage = source.StartsWith("Lea") || source == "Flowers" || source == "Grass";
            string name = "Nature_" + source + (tree ? "_Tree" : "_" + (foliage ? kind.ToString() : "Solid"));
            Material m = Toon(name, QuaterniusImporter.Nature + "/" + texture + ".png");
            bool cutout = source.StartsWith("Lea") || source == "Flowers";
            m.SetFloat("_Cutoff", cutout ? 0.4f : 0f);
            m.SetFloat("_Cull", foliage ? (float)CullMode.Off : (float)CullMode.Back);
            m.SetFloat("_Rim", foliage ? 0.1f : 0.2f);
            m.SetFloat("_Wind", foliage ? (tree ? 0.7f : 0.5f) : 0f);
            m.SetFloat("_Occluder", tree ? 1f : 0f);
            Color tint = source.StartsWith("Leaves_NormalTree") ? new Color(1.25f, 1.3f, 1.05f)
                : source == "Leaves_TwistedTree" ? new Color(1.15f, 1.2f, 1f)
                : source == "Bark_NormalTree" ? new Color(1.1f, 1.0f, 0.9f) : Color.white;
            m.SetColor("_BaseColor", tint);
            return m;
        }

        private static Model BuildNatureModel(PropSpec spec)
        {
            string path = QuaterniusImporter.Nature + "/" + spec.Name + ".fbx";
            var instance = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var bakers = new Dictionary<Material, MeshBaker>();
                var foliage = new HashSet<Material>();
                float top = 0f;
                foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>())
                {
                    Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        string source = renderer.sharedMaterials[s].name;
                        Material material = NatureMaterial(source, spec.Kind);
                        if (!bakers.TryGetValue(material, out MeshBaker baker))
                        {
                            bakers[material] = baker = new MeshBaker();
                        }

                        baker.Add(mesh, s, renderer.transform.localToWorldMatrix);
                        if (material.GetFloat("_Cull") == (float)CullMode.Off)
                        {
                            foliage.Add(material);
                        }
                    }

                    top = Mathf.Max(top, renderer.bounds.max.y);
                }

                float scale = spec.Size / Mathf.Max(0.01f, top);
                var parts = new List<MeshPart>();
                int index = 0;
                foreach (KeyValuePair<Material, MeshBaker> pair in bakers)
                {
                    pair.Value.Transform(Matrix4x4.Scale(Vector3.one * scale));
                    if (foliage.Contains(pair.Key))
                    {
                        pair.Value.SoftenNormals(0.75f);
                    }

                    parts.Add(new MeshPart { Mesh = VisualAssets.Mesh("Prop_" + spec.Name + "_" + index++, pair.Value.ToMesh()), Material = pair.Key });
                }

                return new Model { Parts = parts.ToArray() };
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        // ----- pickups and weapons -----

        private static void BuildItems(VisualLibrary library)
        {
            Material solid = Toon("Solid", null);
            solid.SetFloat("_Rim", 0.6f);

            Model Single(string name, Mesh mesh) => new Model { Parts = new[] { new MeshPart { Mesh = VisualAssets.Mesh(name, mesh), Material = solid } } };
            library.Gem = Single("Gem", ProceduralMeshes.Octahedron(0.13f, 0.2f, 0.13f));
            library.Bolt = Single("Bolt", ProceduralMeshes.Octahedron(0.11f, 0.11f, 0.3f));
            library.Arrow = Single("Arrow", ProceduralMeshes.Arrow());
            library.Orb = Single("Orb", ProceduralMeshes.Sphere(0.2f, 10, 7));
            library.Magnet = Single("Magnet", ProceduralMeshes.Magnet());

            library.Coin = PropModel("Coin", 0.36f, centred: true, new Color(1.9f, 1.35f, 0.4f));
            library.Chest = PropModel("Chest_Wood", 0.75f, centred: false, Color.white);
            library.Potion = PropModel("Potion_1", 0.55f, centred: false, new Color(1.6f, 0.5f, 0.55f));
            library.Axe = PropModel("Axe_Bronze", 0.8f, centred: true, new Color(1.5f, 1.35f, 1.1f));
        }

        private static Material PropMaterial(string model, string source, Color tint)
        {
            string texture = source.Contains("Metal") ? "T_Trim_Metal_BaseColor"
                : source.Contains("Furniture") ? "T_Trim_Furniture_BaseColor" : "T_Trim_Props_BaseColor";
            Material material = Toon("Item_" + model + "_" + texture, QuaterniusImporter.Props + "/" + texture + ".png");
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Rim", 0.55f);
            return material;
        }

        /// <summary>A prop from the Fantasy Props kit, scaled so that its largest side is <paramref name="size"/>.</summary>
        private static Model PropModel(string name, float size, bool centred, Color tint)
        {
            string path = QuaterniusImporter.Props + "/" + name + ".fbx";
            var instance = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var bakers = new Dictionary<Material, MeshBaker>();
                Bounds bounds = default;
                bool first = true;
                foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>())
                {
                    Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        Material material = PropMaterial(name, renderer.sharedMaterials[s].name, tint);
                        if (!bakers.TryGetValue(material, out MeshBaker baker))
                        {
                            bakers[material] = baker = new MeshBaker();
                        }

                        baker.Add(mesh, s, renderer.transform.localToWorldMatrix);
                    }

                    if (first)
                    {
                        bounds = renderer.bounds;
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }
                }

                float scale = size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                var pivot = new Vector3(bounds.center.x, centred ? bounds.center.y : bounds.min.y, bounds.center.z);
                var parts = new List<MeshPart>();
                int index = 0;
                foreach (KeyValuePair<Material, MeshBaker> pair in bakers)
                {
                    pair.Value.Transform(Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Translate(-pivot));
                    parts.Add(new MeshPart { Mesh = VisualAssets.Mesh("Item_" + name + "_" + index++, pair.Value.ToMesh()), Material = pair.Key });
                }

                return new Model { Parts = parts.ToArray() };
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
