using System;
using System.Linq;

namespace Jitaku.Rules.Core
{
    public sealed class SpellSlots
    {
        public const int MaxSpellLevel = 9;

        private readonly int[] _maximum = new int[MaxSpellLevel + 1];
        private readonly int[] _current = new int[MaxSpellLevel + 1];

        public static SpellSlots None() => new SpellSlots();

        public static SpellSlots FromMaximums(params int[] slotsByLevelStartingAtOne)
        {
            var slots = new SpellSlots();
            for (var i = 0; i < slotsByLevelStartingAtOne.Length && i < MaxSpellLevel; i++)
            {
                slots.SetMaximum(i + 1, slotsByLevelStartingAtOne[i]);
            }

            // A freshly built character starts with every slot available.
            slots.RestoreAll();
            return slots;
        }

        public int Maximum(int level)
        {
            ValidateLevel(level);
            return _maximum[level];
        }

        public int Available(int level)
        {
            ValidateLevel(level);
            return _current[level];
        }

        public bool HasAny => _current.Any(c => c > 0);

        public int HighestAvailableLevel
        {
            get
            {
                for (var level = MaxSpellLevel; level >= 1; level--)
                {
                    if (_current[level] > 0)
                    {
                        return level;
                    }
                }

                return 0;
            }
        }

        public void SetMaximum(int level, int value)
        {
            ValidateLevel(level);
            _maximum[level] = Math.Max(0, value);
            _current[level] = Math.Min(_current[level], _maximum[level]);
        }

        /// <summary>
        /// Spends one slot of the requested level or higher, mirroring how a player
        /// upcasts when the exact level is exhausted. Returns the level actually spent,
        /// or 0 when nothing was available.
        /// </summary>
        public int Spend(int level)
        {
            ValidateLevel(level);

            for (var candidate = level; candidate <= MaxSpellLevel; candidate++)
            {
                if (_current[candidate] > 0)
                {
                    _current[candidate]--;
                    return candidate;
                }
            }

            return 0;
        }

        public bool SpendExactly(int level)
        {
            ValidateLevel(level);
            if (_current[level] <= 0)
            {
                return false;
            }

            _current[level]--;
            return true;
        }

        public void RestoreAll()
        {
            for (var level = 1; level <= MaxSpellLevel; level++)
            {
                _current[level] = _maximum[level];
            }
        }

        public int[] SnapshotCurrent() => (int[])_current.Clone();

        public int[] SnapshotMaximum() => (int[])_maximum.Clone();

        public void RestoreFromSnapshot(int[] maximums, int[] currents)
        {
            for (var level = 1; level <= MaxSpellLevel; level++)
            {
                _maximum[level] = maximums != null && level < maximums.Length ? maximums[level] : 0;
                _current[level] = currents != null && level < currents.Length ? currents[level] : 0;
            }
        }

        public SpellSlots Clone()
        {
            var clone = new SpellSlots();
            clone.RestoreFromSnapshot(SnapshotMaximum(), SnapshotCurrent());
            return clone;
        }

        private static void ValidateLevel(int level)
        {
            if (level < 1 || level > MaxSpellLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Spell level must be 1-9.");
            }
        }
    }
}
