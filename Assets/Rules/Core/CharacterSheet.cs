using System;
using System.Collections.Generic;

namespace Jitaku.Rules.Core
{
    public sealed class CharacterSheet
    {
        private readonly Dictionary<Skill, ProficiencyTier> _skillProficiencies = new Dictionary<Skill, ProficiencyTier>();
        private readonly HashSet<Ability> _savingThrowProficiencies = new HashSet<Ability>();

        public CharacterSheet(string name, int level, AbilityScores abilities)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));

            Id = Guid.NewGuid();
            Name = name;
            Level = level;
            Abilities = abilities ?? throw new ArgumentNullException(nameof(abilities));
            Conditions = new ConditionSet();
            SpellSlots = SpellSlots.None();

            // Validates the level and fails fast on out-of-range data from content files.
            _ = Proficiency.BonusForLevel(level);
        }

        public Guid Id { get; set; }
        public string Name { get; set; }
        public string ClassName { get; set; } = string.Empty;
        public int Level { get; set; }
        public AbilityScores Abilities { get; }
        public ConditionSet Conditions { get; }
        public SpellSlots SpellSlots { get; private set; }

        public int MaxHitPoints { get; set; }
        public int CurrentHitPoints { get; set; }
        public int TemporaryHitPoints { get; set; }
        public int ArmorClass { get; set; } = 10;
        public int SpeedFeet { get; set; } = 30;
        public bool HasInspiration { get; set; }

        public int ProficiencyBonus => Proficiency.BonusForLevel(Level);
        public int InitiativeModifier => Abilities.Modifier(Ability.Dexterity);
        public bool IsAlive => CurrentHitPoints > 0;
        public bool IsUnconscious => Conditions.Has(Condition.Unconscious);

        public void SetSpellSlots(SpellSlots slots) => SpellSlots = slots ?? SpellSlots.None();

        public CharacterSheet WithSkill(Skill skill, ProficiencyTier tier = ProficiencyTier.Proficient)
        {
            _skillProficiencies[skill] = tier;
            return this;
        }

        public CharacterSheet WithSavingThrow(Ability ability)
        {
            _savingThrowProficiencies.Add(ability);
            return this;
        }

        public ProficiencyTier SkillProficiency(Skill skill) =>
            _skillProficiencies.TryGetValue(skill, out var tier) ? tier : ProficiencyTier.None;

        public bool IsProficientInSave(Ability ability) => _savingThrowProficiencies.Contains(ability);

        public IReadOnlyDictionary<Skill, ProficiencyTier> SkillProficiencies => _skillProficiencies;
        public IEnumerable<Ability> SavingThrowProficiencies => _savingThrowProficiencies;

        public int SkillModifier(Skill skill)
        {
            var ability = Skills.AbilityFor(skill);
            var tier = SkillProficiency(skill);
            return Abilities.Modifier(ability) + ProficiencyBonus * Proficiency.Multiplier(tier);
        }

        public int SavingThrowModifier(Ability ability)
        {
            var bonus = IsProficientInSave(ability) ? ProficiencyBonus : 0;
            return Abilities.Modifier(ability) + bonus;
        }

        /// <summary>
        /// Applies damage through temporary hit points first, then real hit points.
        /// Returns the amount actually deducted from current hit points.
        /// </summary>
        public int TakeDamage(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            var absorbed = Math.Min(TemporaryHitPoints, amount);
            TemporaryHitPoints -= absorbed;
            var remaining = amount - absorbed;

            var before = CurrentHitPoints;
            CurrentHitPoints = Math.Max(0, CurrentHitPoints - remaining);

            if (CurrentHitPoints == 0)
            {
                Conditions.Add(Condition.Unconscious);
                Conditions.Add(Condition.Incapacitated);
            }

            return before - CurrentHitPoints;
        }

        public int Heal(int amount)
        {
            if (amount <= 0 || MaxHitPoints <= 0)
            {
                return 0;
            }

            var before = CurrentHitPoints;
            CurrentHitPoints = Math.Min(MaxHitPoints, CurrentHitPoints + amount);

            if (CurrentHitPoints > 0)
            {
                Conditions.Remove(Condition.Unconscious);
                Conditions.Remove(Condition.Incapacitated);
            }

            return CurrentHitPoints - before;
        }

        public void LongRest()
        {
            CurrentHitPoints = MaxHitPoints;
            TemporaryHitPoints = 0;
            SpellSlots.RestoreAll();
            Conditions.Remove(Condition.Unconscious);
            Conditions.Remove(Condition.Incapacitated);
            Conditions.Remove(Condition.Prone);
        }

        public CharacterSheet Clone()
        {
            var clone = new CharacterSheet(Name, Level, Abilities.Clone())
            {
                Id = Id,
                ClassName = ClassName,
                MaxHitPoints = MaxHitPoints,
                CurrentHitPoints = CurrentHitPoints,
                TemporaryHitPoints = TemporaryHitPoints,
                ArmorClass = ArmorClass,
                SpeedFeet = SpeedFeet,
                HasInspiration = HasInspiration
            };

            foreach (var pair in _skillProficiencies)
            {
                clone.WithSkill(pair.Key, pair.Value);
            }

            foreach (var ability in _savingThrowProficiencies)
            {
                clone.WithSavingThrow(ability);
            }

            foreach (var condition in Conditions)
            {
                clone.Conditions.Add(condition);
            }

            clone.SetSpellSlots(SpellSlots.Clone());
            return clone;
        }

        public override string ToString() => $"{Name} (level {Level} {ClassName})".Trim();
    }
}
