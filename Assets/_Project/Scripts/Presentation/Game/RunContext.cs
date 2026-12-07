using System;
using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Infrastructure;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>Everything the gameplay systems share for one run. Passed explicitly (no singletons).</summary>
    public sealed class RunContext
    {
        public RunSession Session;
        public ContentSet Content;
        public IRandom Rng;
        public Transform World;
        public Camera Camera;
        public float CamHalfWidth;
        public float CamHalfHeight;
        public Vector2 HeroPos;
        public float Time;

        public FxSystem Fx;
        public EnemySystem Enemies;
        public ProjectileSystem Projectiles;
        public PickupSystem Pickups;

        /// <summary>Plays a sound (+ optional haptic) through the app services.</summary>
        public Action<SoundId, HapticStrength?, float, float> Feedback;

        public const float HeroRadius = 0.32f;

        public float SpawnRadius => Mathf.Sqrt(CamHalfWidth * CamHalfWidth + CamHalfHeight * CamHalfHeight) + 1.5f;

        public void Sound(SoundId id, float volume = 1f, float pitch = 1f) => Feedback?.Invoke(id, null, volume, pitch);

        public void Haptic(SoundId id, HapticStrength strength, float volume = 1f, float pitch = 1f) => Feedback?.Invoke(id, strength, volume, pitch);

        /// <summary>Damage with Might and crit applied from the hero's stats.</summary>
        public DamageResult RollDamage(float baseDamage) =>
            DamageFormula.Outgoing(baseDamage, Session.Stats.Get(StatKind.Might), Session.Stats.Get(StatKind.CritChance), Rng);
    }
}
