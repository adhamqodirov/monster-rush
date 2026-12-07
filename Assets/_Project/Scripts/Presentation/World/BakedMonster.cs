using UnityEngine;

namespace MonsterRush.Presentation.World
{
    /// <summary>
    /// One monster with its animation clips baked into mesh frames (made by the editor's visual builder). The crowd is drawn with
    /// GPU instancing from these frames, so 150 monsters cost no skinning and no Animator work on the CPU.
    /// Stored in binary: the frames are large.
    /// </summary>
    [PreferBinarySerialization]
    public sealed class BakedMonster : ScriptableObject
    {
        public Mesh[] Move;
        public Mesh[] Attack;
        public Mesh[] Death;

        /// <summary>Seconds one loop of each clip takes.</summary>
        public float MoveDuration = 1f;
        public float AttackDuration = 0.5f;
        public float DeathDuration = 0.6f;

        /// <summary>World height of the idle pose.</summary>
        public float Height = 1f;

        /// <summary>How high the model floats above the ground (flying monsters).</summary>
        public float Hover;

        public Color Tint = Color.white;

        /// <summary>Colour of the death puff.</summary>
        public Color Puff = Color.white;
    }
}
