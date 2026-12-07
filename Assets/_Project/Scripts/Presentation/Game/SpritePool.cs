using System.Collections.Generic;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>Recycles SpriteRenderer objects so spawning enemies, projectiles and effects never allocates in play.</summary>
    public sealed class SpritePool
    {
        private readonly Stack<SpriteRenderer> _free = new Stack<SpriteRenderer>();
        private readonly Transform _parent;
        private readonly string _name;

        public SpritePool(Transform parent, string name, int prewarm)
        {
            _parent = parent;
            _name = name;
            for (int i = 0; i < prewarm; i++)
            {
                SpriteRenderer sr = Create();
                sr.gameObject.SetActive(false);
                _free.Push(sr);
            }
        }

        public SpriteRenderer Get(Sprite sprite, int sortingOrder = 0)
        {
            SpriteRenderer sr = _free.Count > 0 ? _free.Pop() : Create();
            sr.gameObject.SetActive(true);
            sr.sprite = sprite;
            sr.color = Color.white;
            sr.flipX = false;
            sr.sortingOrder = sortingOrder;
            Transform t = sr.transform;
            t.localScale = Vector3.one;
            t.rotation = Quaternion.identity;
            return sr;
        }

        public void Release(SpriteRenderer sr)
        {
            if (sr == null)
            {
                return;
            }

            sr.gameObject.SetActive(false);
            _free.Push(sr);
        }

        private SpriteRenderer Create()
        {
            var go = new GameObject(_name);
            go.transform.SetParent(_parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = GameSprites.Material;
            return sr;
        }
    }
}
