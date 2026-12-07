using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterRush.Presentation.UI
{
    /// <summary>
    /// Minimal tween engine: one Update loop drives all tweens (no per-tween coroutines or allocations per frame).
    /// Tweens bound to an owner stop silently once the owner is destroyed.
    /// </summary>
    public sealed class TweenRunner : MonoBehaviour
    {
        private static TweenRunner _instance;

        private readonly List<Tween> _active = new List<Tween>(64);
        private readonly List<Tween> _pending = new List<Tween>(16);

        private static TweenRunner Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("[TweenRunner]");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<TweenRunner>();
                }

                return _instance;
            }
        }

        public static Tween Run(
            float duration,
            Action<float> onUpdate,
            Func<float, float> ease = null,
            Action onComplete = null,
            UnityEngine.Object owner = null,
            float delay = 0f)
        {
            var tween = new Tween
            {
                Duration = Mathf.Max(0f, duration),
                Delay = Mathf.Max(0f, delay),
                OnUpdate = onUpdate,
                OnComplete = onComplete,
                Easing = ease ?? Ease.Linear,
                Owner = owner,
                HasOwner = owner != null
            };
            Instance._pending.Add(tween);
            return tween;
        }

        public static Tween Delay(float seconds, Action action, UnityEngine.Object owner = null) =>
            Run(seconds, null, null, action, owner);

        private void Update()
        {
            if (_pending.Count > 0)
            {
                _active.AddRange(_pending);
                _pending.Clear();
            }

            float dt = Time.unscaledDeltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Tween tween = _active[i];
                if (!tween.IsAlive || (tween.HasOwner && tween.Owner == null))
                {
                    _active.RemoveAt(i);
                    continue;
                }

                if (tween.Delay > 0f)
                {
                    tween.Delay -= dt;
                    continue;
                }

                tween.Elapsed += dt;
                float t = tween.Duration <= 0f ? 1f : Mathf.Clamp01(tween.Elapsed / tween.Duration);
                try
                {
                    tween.OnUpdate?.Invoke(tween.Easing(t));
                    if (t >= 1f)
                    {
                        tween.IsAlive = false;
                        _active.RemoveAt(i);
                        tween.OnComplete?.Invoke();
                    }
                }
                catch (Exception exception)
                {
                    tween.IsAlive = false;
                    _active.Remove(tween);
                    Debug.LogException(exception);
                }
            }
        }
    }
}
