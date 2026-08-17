using System;
using System.Collections.Generic;
using Jitaku.Rules.Core;

namespace Jitaku.Rules.Combat
{
    public enum SpellResolution
    {
        SavingThrow,
        AttackRoll,
        Healing,
        Utility
    }

    public sealed class SpellDefinition
    {
        public SpellDefinition(string name, int level, SpellResolution resolution)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Spell needs a name.", nameof(name));
            if (level < 0 || level > SpellSlots.MaxSpellLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Spell level must be 0 (cantrip) to 9.");
            }

            Name = name;
            Level = level;
            Resolution = resolution;
        }

        public string Name { get; }

        /// <summary>Level 0 means a cantrip, which never consumes a slot.</summary>
        public int Level { get; }

        public SpellResolution Resolution { get; }
        public Ability SaveAbility { get; set; } = Ability.Dexterity;
        public Ability CastingAbility { get; set; } = Ability.Wisdom;
        public DiceExpression Effect { get; set; }
        public int RangeFeet { get; set; } = 60;
        public bool HalfDamageOnSuccessfulSave { get; set; }
        public bool AddCastingModifierToEffect { get; set; }
        public bool IsCantrip => Level == 0;

        public SpellDefinition WithEffect(string diceExpression)
        {
            Effect = DiceExpression.Parse(diceExpression);
            return this;
        }

        /// <summary>Spell save DC: 8 + proficiency bonus + casting ability modifier.</summary>
        public int SaveDifficultyClass(CharacterSheet caster) =>
            8 + caster.ProficiencyBonus + caster.Abilities.Modifier(CastingAbility);

        public override string ToString() => IsCantrip ? $"{Name} (cantrip)" : $"{Name} (level {Level})";
    }

    public sealed class SpellCastResult
    {
        public SpellCastResult(string spellName, bool cast, string failureReason = null)
        {
            SpellName = spellName;
            Cast = cast;
            FailureReason = failureReason;
            Outcomes = new List<CheckOutcome>();
            Effects = new List<string>();
        }

        public string SpellName { get; }
        public bool Cast { get; }
        public string FailureReason { get; }
        public int SlotLevelSpent { get; set; }
        public List<CheckOutcome> Outcomes { get; }
        public List<string> Effects { get; }
        public int TotalDamage { get; set; }
        public int TotalHealing { get; set; }

        public string Explain()
        {
            if (!Cast)
            {
                return $"{SpellName} not cast: {FailureReason}";
            }

            var detail = Effects.Count > 0 ? string.Join("; ", Effects) : "no effect";
            return $"{SpellName}: {detail}";
        }

        public override string ToString() => Explain();
    }

    /// <summary>A deliberately small starter set for the vertical slice.</summary>
    public static class SliceSpells
    {
        public static SpellDefinition SacredFlame() => new SpellDefinition("Sacred Flame", 0, SpellResolution.SavingThrow)
        {
            SaveAbility = Ability.Dexterity,
            CastingAbility = Ability.Wisdom
        }.WithEffect("1d8");

        public static SpellDefinition GuidingBolt() => new SpellDefinition("Guiding Bolt", 1, SpellResolution.AttackRoll)
        {
            CastingAbility = Ability.Wisdom,
            RangeFeet = 120
        }.WithEffect("4d6");

        public static SpellDefinition CureWounds() => new SpellDefinition("Cure Wounds", 1, SpellResolution.Healing)
        {
            CastingAbility = Ability.Wisdom,
            RangeFeet = 5,
            AddCastingModifierToEffect = true
        }.WithEffect("2d8");
    }
}
