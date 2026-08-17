using System;

namespace Jitaku.Rules.Core
{
    public enum ProficiencyTier
    {
        None,
        Proficient,
        Expertise
    }

    public static class Proficiency
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 20;

        /// <summary>
        /// SRD proficiency bonus progression: +2 at levels 1-4, rising by 1 every 4 levels to +6 at level 20.
        /// </summary>
        public static int BonusForLevel(int level)
        {
            if (level < MinLevel || level > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Character level must be 1-20.");
            }

            return 2 + (level - 1) / 4;
        }

        public static int Multiplier(ProficiencyTier tier)
        {
            switch (tier)
            {
                case ProficiencyTier.None: return 0;
                case ProficiencyTier.Proficient: return 1;
                case ProficiencyTier.Expertise: return 2;
                default: throw new ArgumentOutOfRangeException(nameof(tier), tier, null);
            }
        }
    }
}
