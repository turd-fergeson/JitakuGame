using System;
using System.Collections.Generic;

namespace Jitaku.Rules.Core
{
    public interface IRandomSource
    {
        /// <summary>Uniform integer in [minInclusive, maxExclusive).</summary>
        int Next(int minInclusive, int maxExclusive);
    }

    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random _random;

        public SystemRandomSource() : this(Environment.TickCount) { }

        public SystemRandomSource(int seed)
        {
            Seed = seed;
            _random = new Random(seed);
        }

        public int Seed { get; }

        public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
    }

    /// <summary>
    /// Returns a predetermined sequence of die faces. Used by tests to pin down
    /// specific rolls, and by the debug console to force outcomes during playtests.
    /// Throws when exhausted so a test can never silently drift onto real randomness.
    /// </summary>
    public sealed class ScriptedRandomSource : IRandomSource
    {
        private readonly Queue<int> _faces;

        public ScriptedRandomSource(params int[] faces)
        {
            _faces = new Queue<int>(faces ?? Array.Empty<int>());
        }

        public int Remaining => _faces.Count;

        public int Next(int minInclusive, int maxExclusive)
        {
            if (_faces.Count == 0)
            {
                throw new InvalidOperationException(
                    "ScriptedRandomSource exhausted: the code under test rolled more dice than the test supplied.");
            }

            var face = _faces.Dequeue();
            if (face < minInclusive || face >= maxExclusive)
            {
                throw new InvalidOperationException(
                    $"Scripted face {face} is outside the requested range [{minInclusive}, {maxExclusive}).");
            }

            return face;
        }
    }
}
