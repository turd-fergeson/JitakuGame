using System;
using System.Collections.Generic;

namespace Jitaku.Rules.Core
{
    public enum Skill
    {
        Acrobatics,
        AnimalHandling,
        Arcana,
        Athletics,
        Deception,
        History,
        Insight,
        Intimidation,
        Investigation,
        Medicine,
        Nature,
        Perception,
        Performance,
        Persuasion,
        Religion,
        SleightOfHand,
        Stealth,
        Survival
    }

    public static class Skills
    {
        private static readonly Dictionary<Skill, Ability> GoverningAbility = new Dictionary<Skill, Ability>
        {
            { Skill.Athletics, Ability.Strength },

            { Skill.Acrobatics, Ability.Dexterity },
            { Skill.SleightOfHand, Ability.Dexterity },
            { Skill.Stealth, Ability.Dexterity },

            { Skill.Arcana, Ability.Intelligence },
            { Skill.History, Ability.Intelligence },
            { Skill.Investigation, Ability.Intelligence },
            { Skill.Nature, Ability.Intelligence },
            { Skill.Religion, Ability.Intelligence },

            { Skill.AnimalHandling, Ability.Wisdom },
            { Skill.Insight, Ability.Wisdom },
            { Skill.Medicine, Ability.Wisdom },
            { Skill.Perception, Ability.Wisdom },
            { Skill.Survival, Ability.Wisdom },

            { Skill.Deception, Ability.Charisma },
            { Skill.Intimidation, Ability.Charisma },
            { Skill.Performance, Ability.Charisma },
            { Skill.Persuasion, Ability.Charisma }
        };

        public static readonly Skill[] All = (Skill[])Enum.GetValues(typeof(Skill));

        public static Ability AbilityFor(Skill skill)
        {
            if (!GoverningAbility.TryGetValue(skill, out var ability))
            {
                throw new ArgumentOutOfRangeException(nameof(skill), skill, "Skill has no governing ability.");
            }

            return ability;
        }

        public static string DisplayName(Skill skill)
        {
            switch (skill)
            {
                case Skill.AnimalHandling: return "Animal Handling";
                case Skill.SleightOfHand: return "Sleight of Hand";
                default: return skill.ToString();
            }
        }
    }
}
