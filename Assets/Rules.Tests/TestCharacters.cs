using Jitaku.Rules.Combat;
using Jitaku.Rules.Core;

namespace Jitaku.Rules.Tests
{
    internal static class TestCharacters
    {
        /// <summary>
        /// The slice protagonist: a level 3 cleric. WIS 16, CHA 13, proficiency +2,
        /// so Persuasion is +3 and Insight (expertise) is +7 for a passive of 17.
        /// </summary>
        public static CharacterSheet Cleric(int level = 3)
        {
            var sheet = new CharacterSheet("Vex", level, new AbilityScores(10, 12, 14, 11, 16, 13))
            {
                ClassName = "Cleric",
                MaxHitPoints = 24,
                CurrentHitPoints = 24,
                ArmorClass = 16,
                SpeedFeet = 30
            };

            sheet.WithSkill(Skill.Persuasion)
                .WithSkill(Skill.Insight, ProficiencyTier.Expertise)
                .WithSavingThrow(Ability.Wisdom);

            sheet.SetSpellSlots(SpellSlots.FromMaximums(4, 2));
            return sheet;
        }

        public static CharacterSheet Thug(string name = "Dockhand", int hitPoints = 11, int armorClass = 10)
        {
            return new CharacterSheet(name, 1, new AbilityScores(14, 10, 12, 8, 10, 9))
            {
                ClassName = "Thug",
                MaxHitPoints = hitPoints,
                CurrentHitPoints = hitPoints,
                ArmorClass = armorClass,
                SpeedFeet = 30
            };
        }

        /// <summary>A club with the ability modifier excluded so tests can assert exact damage.</summary>
        public static WeaponProfile PlainClub(string damage = "1d6") =>
            new WeaponProfile("Club", Ability.Strength, damage) { AddAbilityModifierToDamage = false };

        public static WeaponProfile PlainBow(string damage = "1d6") =>
            new WeaponProfile("Shortbow", Ability.Dexterity, damage, reachFeet: 80, isRanged: true)
            {
                AddAbilityModifierToDamage = false
            };

        public static Combatant Party(CharacterSheet sheet, int x, int y, WeaponProfile weapon = null) =>
            new Combatant(sheet, Team.Party, new GridPosition(x, y)) { Weapon = weapon };

        public static Combatant Enemy(CharacterSheet sheet, int x, int y, WeaponProfile weapon = null) =>
            new Combatant(sheet, Team.Enemies, new GridPosition(x, y)) { Weapon = weapon };
    }
}
