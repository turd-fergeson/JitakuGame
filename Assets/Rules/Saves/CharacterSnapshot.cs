using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Jitaku.Rules.Core;

namespace Jitaku.Rules.Saves
{
    public sealed class SkillProficiencyEntry
    {
        public string Skill { get; set; }
        public string Tier { get; set; }
    }

    /// <summary>
    /// Plain data mirror of a CharacterSheet. Deliberately primitives only, so the same
    /// type serves two jobs: the payload handed to and from a combat arena scene, and
    /// the character portion of a save file. No engine types, no object references.
    /// </summary>
    public sealed class CharacterSnapshot
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string ClassName { get; set; }
        public int Level { get; set; }

        public int Strength { get; set; }
        public int Dexterity { get; set; }
        public int Constitution { get; set; }
        public int Intelligence { get; set; }
        public int Wisdom { get; set; }
        public int Charisma { get; set; }

        public int MaxHitPoints { get; set; }
        public int CurrentHitPoints { get; set; }
        public int TemporaryHitPoints { get; set; }
        public int ArmorClass { get; set; }
        public int SpeedFeet { get; set; }
        public bool HasInspiration { get; set; }

        public List<SkillProficiencyEntry> SkillProficiencies { get; set; } = new List<SkillProficiencyEntry>();
        public List<string> SavingThrowProficiencies { get; set; } = new List<string>();
        public List<string> Conditions { get; set; } = new List<string>();
        public int[] SpellSlotMaximums { get; set; } = new int[SpellSlots.MaxSpellLevel + 1];
        public int[] SpellSlotCurrent { get; set; } = new int[SpellSlots.MaxSpellLevel + 1];

        public static CharacterSnapshot FromSheet(CharacterSheet sheet)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));

            return new CharacterSnapshot
            {
                Id = sheet.Id.ToString(),
                Name = sheet.Name,
                ClassName = sheet.ClassName,
                Level = sheet.Level,
                Strength = sheet.Abilities.Score(Ability.Strength),
                Dexterity = sheet.Abilities.Score(Ability.Dexterity),
                Constitution = sheet.Abilities.Score(Ability.Constitution),
                Intelligence = sheet.Abilities.Score(Ability.Intelligence),
                Wisdom = sheet.Abilities.Score(Ability.Wisdom),
                Charisma = sheet.Abilities.Score(Ability.Charisma),
                MaxHitPoints = sheet.MaxHitPoints,
                CurrentHitPoints = sheet.CurrentHitPoints,
                TemporaryHitPoints = sheet.TemporaryHitPoints,
                ArmorClass = sheet.ArmorClass,
                SpeedFeet = sheet.SpeedFeet,
                HasInspiration = sheet.HasInspiration,
                SkillProficiencies = sheet.SkillProficiencies
                    .OrderBy(p => p.Key.ToString())
                    .Select(p => new SkillProficiencyEntry { Skill = p.Key.ToString(), Tier = p.Value.ToString() })
                    .ToList(),
                SavingThrowProficiencies = sheet.SavingThrowProficiencies
                    .Select(a => a.ToString())
                    .OrderBy(a => a)
                    .ToList(),
                Conditions = sheet.Conditions
                    .Select(c => c.ToString())
                    .OrderBy(c => c)
                    .ToList(),
                SpellSlotMaximums = sheet.SpellSlots.SnapshotMaximum(),
                SpellSlotCurrent = sheet.SpellSlots.SnapshotCurrent()
            };
        }

        public CharacterSheet ToSheet()
        {
            var abilities = new AbilityScores(Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma);
            var sheet = new CharacterSheet(Name, Level, abilities)
            {
                ClassName = ClassName ?? string.Empty,
                MaxHitPoints = MaxHitPoints,
                CurrentHitPoints = CurrentHitPoints,
                TemporaryHitPoints = TemporaryHitPoints,
                ArmorClass = ArmorClass,
                SpeedFeet = SpeedFeet,
                HasInspiration = HasInspiration
            };

            if (Guid.TryParse(Id, out var parsedId))
            {
                sheet.Id = parsedId;
            }

            foreach (var entry in SkillProficiencies ?? new List<SkillProficiencyEntry>())
            {
                if (Enum.TryParse(entry.Skill, out Skill skill) && Enum.TryParse(entry.Tier, out ProficiencyTier tier))
                {
                    sheet.WithSkill(skill, tier);
                }
            }

            foreach (var save in SavingThrowProficiencies ?? new List<string>())
            {
                if (Enum.TryParse(save, out Ability ability))
                {
                    sheet.WithSavingThrow(ability);
                }
            }

            foreach (var condition in Conditions ?? new List<string>())
            {
                if (Enum.TryParse(condition, out Condition parsed))
                {
                    sheet.Conditions.Add(parsed);
                }
            }

            var slots = SpellSlots.None();
            slots.RestoreFromSnapshot(SpellSlotMaximums, SpellSlotCurrent);
            sheet.SetSpellSlots(slots);

            return sheet;
        }

        /// <summary>
        /// Deterministic text form, used to compare snapshots in round-trip tests and to
        /// spot unintended state drift across a combat transition.
        /// </summary>
        public string ToCanonicalString()
        {
            var skills = string.Join(",", (SkillProficiencies ?? new List<SkillProficiencyEntry>())
                .OrderBy(s => s.Skill)
                .Select(s => $"{s.Skill}:{s.Tier}"));

            var saves = string.Join(",", (SavingThrowProficiencies ?? new List<string>()).OrderBy(s => s));
            var conditions = string.Join(",", (Conditions ?? new List<string>()).OrderBy(c => c));
            var maxSlots = string.Join(",", (SpellSlotMaximums ?? Array.Empty<int>()).Select(i => i.ToString(CultureInfo.InvariantCulture)));
            var curSlots = string.Join(",", (SpellSlotCurrent ?? Array.Empty<int>()).Select(i => i.ToString(CultureInfo.InvariantCulture)));

            return string.Join("|",
                Id, Name, ClassName, Level.ToString(CultureInfo.InvariantCulture),
                $"{Strength},{Dexterity},{Constitution},{Intelligence},{Wisdom},{Charisma}",
                $"{CurrentHitPoints}/{MaxHitPoints}+{TemporaryHitPoints}",
                $"ac{ArmorClass}", $"spd{SpeedFeet}", $"insp{HasInspiration}",
                skills, saves, conditions, maxSlots, curSlots);
        }

        public override string ToString() => $"{Name} ({CurrentHitPoints}/{MaxHitPoints} hp)";
    }
}
