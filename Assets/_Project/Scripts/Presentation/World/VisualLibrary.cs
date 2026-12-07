using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace MonsterRush.Presentation.World
{
    public enum PropKind
    {
        Tree,
        Bush,
        Rock,
        Flower,
        Grass,
        Pebble,
        Mushroom
    }

    [Serializable]
    public sealed class MeshPart
    {
        public Mesh Mesh;
        public int SubMesh;
        public Material Material;
    }

    [Serializable]
    public sealed class Model
    {
        public MeshPart[] Parts;
    }

    [Serializable]
    public sealed class PropVisual
    {
        public string Name;
        public PropKind Kind;
        public Model Model;
        public bool CastShadows;

        /// <summary>Radius of the soft blob drawn under it when real-time shadows are off.</summary>
        public float ShadowRadius;
    }

    [Serializable]
    public sealed class HeroVisual
    {
        public string Id;
        public GameObject Prefab;
    }

    /// <summary>
    /// Every 3D asset the game uses, referenced in one place (built by Tools/MonsterRush/Build Visual Library, loaded from
    /// Resources). Gameplay code never knows which model it is drawing: swapping the art means rebuilding this asset.
    /// </summary>
    public sealed class VisualLibrary : ScriptableObject
    {
        public const string ResourcePath = "Visuals/VisualLibrary";

        [Header("Rendering")]
        public RenderPipelineAsset HighPipeline;
        public RenderPipelineAsset LowPipeline;
        public VolumeProfile HighPost;
        public VolumeProfile LowPost;

        [Header("Characters")]
        public HeroVisual[] Heroes;

        /// <summary>Indexed like the enemy definitions in the content.</summary>
        public BakedMonster[] Monsters;
        public Material MonsterMaterial;

        [Header("World")]
        public PropVisual[] Props;
        public Material GroundMaterial;
        public Mesh GroundMesh;

        [Header("Effects")]
        public Mesh Quad;
        public Mesh FlatQuad;

        /// <summary>Flat strip along +Z whose vertex alpha fades toward the tail.</summary>
        public Mesh Trail;
        public Material Glow;
        public Material Spark;
        public Material Ring;
        public Material Shadow;
        public Material Streak;

        [Header("Pickups and weapons")]
        public Model Gem;
        public Model Coin;
        public Model Chest;
        public Model Potion;
        public Model Magnet;
        public Model Bolt;
        public Model Arrow;
        public Model Orb;
        public Model Axe;

        public static VisualLibrary Load() => Resources.Load<VisualLibrary>(ResourcePath);

        public GameObject HeroPrefab(string id)
        {
            foreach (HeroVisual hero in Heroes)
            {
                if (hero.Id == id)
                {
                    return hero.Prefab;
                }
            }

            return Heroes[0].Prefab;
        }
    }
}
