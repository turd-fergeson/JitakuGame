using System;
using System.Collections.Generic;

namespace Jitaku.Rules.Core
{
    /// <summary>
    /// Every d20 test in the game funnels through here so the arithmetic, the
    /// advantage handling, and the player-facing explanation stay in one place.
    /// This is the type the dialogue layer calls into for skill checks.
    /// </summary>
    public static class Checks
    {
        public const int PassiveBase = 10;
        public const int PassiveAdvantageBonus = 5;

        public static CheckOutcome SkillCheck(
            CharacterSheet sheet,
            Skill skill,
            int difficultyClass,
            IRandomSource rng,
            RollMode mode = RollMode.Normal,
            IEnumerable<ModifierComponent> extraModifiers = null)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));

            var ability = Skills.AbilityFor(skill);
            var modifiers = new ModifierBreakdown()
                .Add(ability.ShortName(), sheet.Abilities.Modifier(ability));

            var tier = sheet.SkillProficiency(skill);
            if (tier != ProficiencyTier.None)
            {
                var label = tier == ProficiencyTier.Expertise ? "Expertise" : "Proficiency";
                modifiers.Add(label, sheet.ProficiencyBonus * Proficiency.Multiplier(tier));
            }

            modifiers.AddRange(extraModifiers);

            return Resolve(CheckKind.SkillCheck, Skills.DisplayName(skill), difficultyClass, rng, mode, modifiers);
        }

        public static CheckOutcome AbilityCheck(
            CharacterSheet sheet,
            Ability ability,
            int difficultyClass,
            IRandomSource rng,
            RollMode mode = RollMode.Normal,
            IEnumerable<ModifierComponent> extraModifiers = null)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));

            var modifiers = new ModifierBreakdown()
                .Add(ability.ShortName(), sheet.Abilities.Modifier(ability))
                .AddRange(extraModifiers);

            return Resolve(CheckKind.AbilityCheck, $"{ability} check", difficultyClass, rng, mode, modifiers);
        }

        public static CheckOutcome SavingThrow(
            CharacterSheet sheet,
            Ability ability,
            int difficultyClass,
            IRandomSource rng,
            RollMode mode = RollMode.Normal,
            IEnumerable<ModifierComponent> extraModifiers = null)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));

            var modifiers = new ModifierBreakdown()
                .Add(ability.ShortName(), sheet.Abilities.Modifier(ability));

            if (sheet.IsProficientInSave(ability))
            {
                modifiers.Add("Proficiency", sheet.ProficiencyBonus);
            }

            modifiers.AddRange(extraModifiers);

            return Resolve(CheckKind.SavingThrow, $"{ability} save", difficultyClass, rng, mode, modifiers);
        }

        /// <summary>
        /// Passive score for a skill: 10 + modifier, adjusted by 5 for advantage or disadvantage.
        /// Drives world reactivity - dialogue and hotspots can compare against this without rolling.
        /// </summary>
        public static int PassiveScore(CharacterSheet sheet, Skill skill, RollMode mode = RollMode.Normal)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));

            var score = PassiveBase + sheet.SkillModifier(skill);

            switch (mode)
            {
                case RollMode.Advantage: return score + PassiveAdvantageBonus;
                case RollMode.Disadvantage: return score - PassiveAdvantageBonus;
                default: return score;
            }
        }

        public static bool PassiveBeats(CharacterSheet sheet, Skill skill, int difficultyClass, RollMode mode = RollMode.Normal)
            => PassiveScore(sheet, skill, mode) >= difficultyClass;

        /// <summary>
        /// Heroic Inspiration: reroll the d20 once and use the new roll.
        /// Consumes the inspiration flag; returns the original outcome untouched if none was held.
        /// </summary>
        public static CheckOutcome RerollWithInspiration(CharacterSheet sheet, CheckOutcome original, IRandomSource rng)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));
            if (original == null) throw new ArgumentNullException(nameof(original));

            if (!sheet.HasInspiration)
            {
                return original;
            }

            sheet.HasInspiration = false;

            return Resolve(
                original.Kind,
                original.Label,
                original.DifficultyClass,
                rng,
                original.Roll.Mode,
                original.Modifiers);
        }

        private static CheckOutcome Resolve(
            CheckKind kind,
            string label,
            int? difficultyClass,
            IRandomSource rng,
            RollMode mode,
            ModifierBreakdown modifiers)
        {
            var roll = Dice.RollD20(rng, mode);
            var total = roll.Natural + modifiers.Total;

            // A natural 20 is only an automatic success on attack rolls. For ability
            // checks and saving throws the SRD compares the total against the DC as
            // normal, so a nat 20 on a hard check can still fail.
            var success = difficultyClass.HasValue && total >= difficultyClass.Value;

            return new CheckOutcome(kind, label, roll, modifiers, difficultyClass, success);
        }
    }
}
