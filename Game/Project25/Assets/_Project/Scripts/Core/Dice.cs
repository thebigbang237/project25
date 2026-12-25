using System;

namespace Game.Core
{
    /// <summary>Source of die results. Online play supplies server-generated values instead.</summary>
    public interface IRandomSource
    {
        int RollDie(int sides);
    }

    /// <summary>
    /// Small deterministic generator (xorshift64*, seeded through splitmix64). Identical output on every
    /// platform and runtime, which System.Random does not guarantee. Not for server-side dice: use a
    /// cryptographic source there.
    /// </summary>
    public sealed class SeededRandom : IRandomSource
    {
        private ulong _state;

        public SeededRandom(ulong seed)
        {
            ulong z = seed + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z = z ^ (z >> 31);
            _state = z == 0 ? 0x2545F4914F6CDD1DUL : z;
        }

        private ulong Next()
        {
            _state ^= _state >> 12;
            _state ^= _state << 25;
            _state ^= _state >> 27;
            return _state * 0x2545F4914F6CDD1DUL;
        }

        public int RollDie(int sides)
        {
            if (sides < 1) throw new ArgumentOutOfRangeException("sides");
            ulong range = (ulong)sides;
            // Rejection sampling keeps every face exactly equally likely.
            ulong limit = ulong.MaxValue - (ulong.MaxValue % range);
            ulong value;
            do { value = Next(); } while (value >= limit);
            return (int)(value % range) + 1;
        }
    }

    /// <summary>Plays back a fixed list of results. For tests and replays.</summary>
    public sealed class ScriptedDice : IRandomSource
    {
        private readonly int[] _values;
        private int _next;

        public ScriptedDice(params int[] values)
        {
            _values = values ?? new int[0];
        }

        public int Remaining { get { return _values.Length - _next; } }

        public int RollDie(int sides)
        {
            if (_next >= _values.Length) throw new InvalidOperationException("Scripted dice exhausted.");
            return _values[_next++];
        }
    }
}

namespace Game.Core
{
    /// <summary>
    /// Plays a fixed opening sequence, then continues with another source.
    /// For tutorials (guaranteed first rolls) and repeatable play tests.
    /// </summary>
    public sealed class ScriptedThenRandomDice : IRandomSource
    {
        private readonly int[] _script;
        private readonly IRandomSource _fallback;
        private int _next;

        public ScriptedThenRandomDice(int[] script, IRandomSource fallback)
        {
            _script = script ?? new int[0];
            _fallback = fallback;
        }

        /// <summary>Scripted results not yet used.</summary>
        public int Remaining { get { return _script.Length - _next; } }

        public int RollDie(int sides)
        {
            if (_next < _script.Length) return _script[_next++];
            return _fallback.RollDie(sides);
        }
    }
}
