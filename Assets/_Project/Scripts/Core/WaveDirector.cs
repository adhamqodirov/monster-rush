using System;

namespace MonsterRush.Core
{
    public readonly struct WaveState
    {
        public WaveState(float spawnPerSec, float hpMult, float damageMult, bool swarm)
        {
            SpawnPerSec = spawnPerSec;
            HpMult = hpMult;
            DamageMult = damageMult;
            Swarm = swarm;
        }

        public float SpawnPerSec { get; }
        public float HpMult { get; }
        public float DamageMult { get; }
        public bool Swarm { get; }
    }

    /// <summary>
    /// Data-driven spawn director: interpolates rate and strength between timeline entries, picks enemy types by weight
    /// and runs swarm events. Pure math (no engine), so it is unit-tested and deterministic with a seeded <see cref="IRandom"/>.
    /// </summary>
    public sealed class WaveDirector
    {
        private readonly ContentSet _content;
        private float _carry;

        public WaveDirector(ContentSet content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public WaveState Evaluate(float t)
        {
            WaveEntry[] waves = _content.Waves;
            int i = 0;
            while (i + 1 < waves.Length && waves[i + 1].StartSec <= t)
            {
                i++;
            }

            WaveEntry a = waves[i];
            WaveEntry b = i + 1 < waves.Length ? waves[i + 1] : a;
            float span = b.StartSec - a.StartSec;
            float k = span > 0f ? Math.Min(1f, Math.Max(0f, (t - a.StartSec) / span)) : 0f;
            bool swarm = IsSwarm(t);
            float rate = Lerp(a.SpawnPerSec, b.SpawnPerSec, k) * (swarm ? _content.SwarmRateMultiplier : 1f);
            return new WaveState(rate, Lerp(a.HpMult, b.HpMult, k), Lerp(a.DamageMult, b.DamageMult, k), swarm);
        }

        public bool IsSwarm(float t)
        {
            if (t < _content.SwarmFirstSec)
            {
                return false;
            }

            float into = (t - _content.SwarmFirstSec) % _content.SwarmIntervalSec;
            return into < _content.SwarmDurationSec;
        }

        /// <summary>How many enemies to spawn this frame. Fractions carry over so low rates still spawn; respects the alive cap.</summary>
        public int SpawnCount(float t, float dt, int alive)
        {
            if (alive >= _content.MaxAliveEnemies)
            {
                _carry = 0f;
                return 0;
            }

            _carry += Evaluate(t).SpawnPerSec * dt;
            int count = (int)_carry;
            _carry -= count;
            return Math.Min(count, _content.MaxAliveEnemies - alive);
        }

        /// <summary>Index into <see cref="ContentSet.Enemies"/> for the next spawn at time <paramref name="t"/>.</summary>
        public int PickEnemy(float t, IRandom rng)
        {
            if (IsSwarm(t))
            {
                return _content.SwarmEnemyIndex;
            }

            WaveEntry[] waves = _content.Waves;
            int i = 0;
            while (i + 1 < waves.Length && waves[i + 1].StartSec <= t)
            {
                i++;
            }

            float[] weights = waves[i].Weights;
            float total = 0f;
            for (int w = 0; w < weights.Length; w++)
            {
                total += weights[w];
            }

            float roll = rng.NextFloat() * total;
            for (int w = 0; w < weights.Length; w++)
            {
                roll -= weights[w];
                if (roll < 0f && weights[w] > 0f)
                {
                    return w;
                }
            }

            return 0;
        }

        /// <summary>Index of the boss that should spawn between <paramref name="previousT"/> and <paramref name="t"/>, or -1.</summary>
        public int BossDue(float previousT, float t)
        {
            for (int i = 0; i < _content.BossTimes.Length; i++)
            {
                if (previousT < _content.BossTimes[i] && t >= _content.BossTimes[i])
                {
                    return i;
                }
            }

            return -1;
        }

        private static float Lerp(float a, float b, float k) => a + (b - a) * k;
    }
}
