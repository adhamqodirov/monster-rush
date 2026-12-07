using System;

namespace MonsterRush.Presentation.UI
{
    /// <summary>A running tween. Created through <see cref="TweenRunner"/>.</summary>
    public sealed class Tween
    {
        internal float Duration;
        internal float Delay;
        internal float Elapsed;
        internal Action<float> OnUpdate;
        internal Action OnComplete;
        internal Func<float, float> Easing;
        internal UnityEngine.Object Owner;
        internal bool HasOwner;

        public bool IsAlive { get; internal set; } = true;

        /// <summary>Stops the tween without calling its completion callback.</summary>
        public void Kill() => IsAlive = false;
    }
}
