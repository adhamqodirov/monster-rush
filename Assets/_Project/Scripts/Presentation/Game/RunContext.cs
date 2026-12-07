using System;
using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Infrastructure;
using MonsterRush.Presentation.World;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>Everything the gameplay systems share for one run. Passed explicitly (no singletons).</summary>
    public sealed class RunContext
    {
        public RunSession Session;
        public ContentSet Content;
        public IRandom Rng;
        public Stage Stage;
        public VisualLibrary Library;
        public Camera Camera;
        public CameraRig Rig;
        public Vector2 HeroPos;
        public float Time;

        public FxSystem Fx;
        public EnemySystem Enemies;
        public ProjectileSystem Projectiles;
        public PickupSystem Pickups;

        /// <summary>Plays a sound (+ optional haptic) through the app services.</summary>
        public Action<SoundId, HapticStrength?, float, float> Feedback;

        /// <summary>A weapon fired toward a direction (cosmetic: the hero plays an attack animation).</summary>
        public Action<Vector2> WeaponFired;

        public const float HeroRadius = 0.32f;

        /// <summary>A point just outside the visible ground, <paramref name="margin"/> beyond the screen edge along an angle.</summary>
        public Vector2 EdgePoint(float angle, float margin)
        {
            float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
            float toSide = Mathf.Abs(x) > 0.001f ? (Rig.HalfWidth + margin) / Mathf.Abs(x) : float.MaxValue;
            float reach = y >= 0f ? Rig.Up * 0.95f : Rig.Down;
            float toEnd = Mathf.Abs(y) > 0.001f ? (reach + margin) / Mathf.Abs(y) : float.MaxValue;
            return HeroPos + new Vector2(x, y) * Mathf.Min(toSide, toEnd);
        }

        /// <summary>True when a ground point is roughly on screen.</summary>
        public bool IsVisible(Vector2 p, float margin)
        {
            float dx = p.x - HeroPos.x, dy = p.y - HeroPos.y;
            return Mathf.Abs(dx) < Rig.HalfWidth + margin && dy < Rig.Up + margin && dy > -Rig.Down - margin;
        }

        public void Sound(SoundId id, float volume = 1f, float pitch = 1f) => Feedback?.Invoke(id, null, volume, pitch);

        public void Haptic(SoundId id, HapticStrength strength, float volume = 1f, float pitch = 1f) => Feedback?.Invoke(id, strength, volume, pitch);

        /// <summary>Damage with Might and crit applied from the hero's stats.</summary>
        public DamageResult RollDamage(float baseDamage) =>
            DamageFormula.Outgoing(baseDamage, Session.Stats.Get(StatKind.Might), Session.Stats.Get(StatKind.CritChance), Rng);

        /// <summary>Rotation that turns a model facing +Z toward a ground direction.</summary>
        public static Quaternion Face(Vector2 direction) =>
            Quaternion.Euler(0f, Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg, 0f);
    }
}
