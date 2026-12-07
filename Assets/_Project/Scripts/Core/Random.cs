using System;

namespace MonsterRush.Core
{
    /// <summary>Random source used by all game rules so tests and the server can be deterministic.</summary>
    public interface IRandom
    {
        /// <summary>Uniform in [0, 1).</summary>
        float NextFloat();

        /// <summary>Uniform integer in [0, maxExclusive).</summary>
        int NextInt(int maxExclusive);
    }

    /// <summary>Small allocation-free xorshift generator (deterministic for a given seed).</summary>
    public sealed class XorShiftRandom : IRandom
    {
        private uint _state;

        public XorShiftRandom(int seed)
        {
            _state = (uint)seed * 2654435761u + 0x9E3779B9u;
            if (_state == 0)
            {
                _state = 0xA341316Cu;
            }
        }

        public float NextFloat() => (Next() >> 8) * (1f / (1 << 24));

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            }

            return (int)(Next() % (uint)maxExclusive);
        }

        private uint Next()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }
    }
}
