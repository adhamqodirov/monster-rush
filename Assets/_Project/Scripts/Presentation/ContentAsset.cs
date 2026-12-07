using MonsterRush.Core;
using UnityEngine;

namespace MonsterRush.Presentation
{
    /// <summary>
    /// The game's balance as a ScriptableObject so weapons, enemies, waves and the shop can be tuned in the Inspector without
    /// touching code. Created from <see cref="DefaultContent"/> by Tools/MonsterRush/Build Content Asset.
    /// </summary>
    [CreateAssetMenu(menuName = "MonsterRush/Game Content", fileName = "GameContent")]
    public sealed class ContentAsset : ScriptableObject
    {
        public ContentSet Content;

        private const string ResourcePath = "Content/GameContent";

        /// <summary>The tuned asset when present, the built-in defaults otherwise.</summary>
        public static ContentSet Load()
        {
            var asset = Resources.Load<ContentAsset>(ResourcePath);
            if (asset != null && asset.Content != null && asset.Content.Enemies != null && asset.Content.Enemies.Length > 0)
            {
                return asset.Content;
            }

            return DefaultContent.Create();
        }
    }
}
