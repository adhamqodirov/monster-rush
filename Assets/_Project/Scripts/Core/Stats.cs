using System;
using System.Collections.Generic;

namespace MonsterRush.Core
{
    public enum StatKind
    {
        MaxHp,
        MoveSpeed,
        Armor,
        Magnet,
        Might,
        Haste,
        Regen,
        CritChance
    }

    public enum ModifierKind
    {
        /// <summary>Adds the value to the base.</summary>
        Flat,

        /// <summary>Adds the value to a shared percentage (0.1 = +10%); all percentages of a stat add up.</summary>
        PercentAdd,

        /// <summary>Multiplies the result (1.2 = ×1.2); multipliers multiply each other.</summary>
        Multiply
    }

    public readonly struct StatModifier
    {
        public StatModifier(string source, StatKind stat, ModifierKind kind, float value)
        {
            Source = source;
            Stat = stat;
            Kind = kind;
            Value = value;
        }

        public string Source { get; }
        public StatKind Stat { get; }
        public ModifierKind Kind { get; }
        public float Value { get; }
    }

    /// <summary>
    /// Stat container: <c>(base + flat) × (1 + Σ percent) × Π multipliers</c>.
    /// Modifiers are tagged with a source so a passive level-up can replace its own modifier.
    /// </summary>
    public sealed class StatSheet
    {
        private readonly float[] _base = new float[Enum.GetValues(typeof(StatKind)).Length];
        private readonly List<StatModifier> _modifiers = new List<StatModifier>();

        public StatSheet()
        {
            SetBase(StatKind.MaxHp, 100f);
            SetBase(StatKind.MoveSpeed, 4.2f);
            SetBase(StatKind.Armor, 0f);
            SetBase(StatKind.Magnet, 1.6f);
            SetBase(StatKind.Might, 0f);
            SetBase(StatKind.Haste, 0f);
            SetBase(StatKind.Regen, 0f);
            SetBase(StatKind.CritChance, 0.05f);
        }

        public void SetBase(StatKind stat, float value) => _base[(int)stat] = value;

        public void Add(StatModifier modifier) => _modifiers.Add(modifier);

        /// <summary>Removes every modifier from <paramref name="source"/> (no-op when there is none).</summary>
        public void RemoveSource(string source) => _modifiers.RemoveAll(m => m.Source == source);

        /// <summary>Replaces the modifiers of <paramref name="source"/> with a single new one.</summary>
        public void Set(StatModifier modifier)
        {
            RemoveSource(modifier.Source);
            Add(modifier);
        }

        public float Get(StatKind stat)
        {
            float flat = 0f, percent = 0f, multiplier = 1f;
            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier m = _modifiers[i];
                if (m.Stat != stat)
                {
                    continue;
                }

                switch (m.Kind)
                {
                    case ModifierKind.Flat: flat += m.Value; break;
                    case ModifierKind.PercentAdd: percent += m.Value; break;
                    default: multiplier *= m.Value; break;
                }
            }

            return (_base[(int)stat] + flat) * (1f + percent) * multiplier;
        }

        /// <summary>Cooldown scaling: 1 / (1 + haste), so +50% haste means cooldowns take two thirds as long.</summary>
        public float CooldownScale => 1f / (1f + Math.Max(-0.9f, Get(StatKind.Haste)));
    }
}
