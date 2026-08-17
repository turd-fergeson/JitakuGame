using System;
using System.Collections.Generic;
using Jitaku.Rules.Combat;
using Jitaku.Rules.Core;
using UnityEngine;

namespace Jitaku.Game.Data
{
    [Serializable]
    public struct SkillProficiencyRow
    {
        public Skill skill;
        public ProficiencyTier tier;
    }

    [Serializable]
    public struct WeaponRow
    {
        public string weaponName;
        public Ability attackAbility;
        public string damageExpression;
        public int reachFeet;
        public bool isRanged;
        public bool proficient;
        public bool addAbilityModifierToDamage;

        public WeaponProfile ToWeapon()
        {
            if (string.IsNullOrWhiteSpace(weaponName) || string.IsNullOrWhiteSpace(damageExpression))
            {
                return null;
            }

            return new WeaponProfile(
                weaponName,
                attackAbility,
                damageExpression,
                Mathf.Max(GridPosition.FeetPerCell, reachFeet),
                isRanged)
            {
                Proficient = proficient,
                AddAbilityModifierToDamage = addAbilityModifierToDamage
            };
        }
    }

    /// <summary>
    /// Authored character data. The single job of this type is to produce a rules-layer
    /// CharacterSheet; no gameplay logic lives here, so the rules stay testable outside Unity.
    /// </summary>
    [CreateAssetMenu(menuName = "Jitaku/Character Definition", fileName = "NewCharacter")]
    public class CharacterDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string characterId = string.Empty;
        [SerializeField] private string displayName = "Unnamed";
        [SerializeField] private string className = string.Empty;
        [SerializeField, Range(Proficiency.MinLevel, Proficiency.MaxLevel)] private int level = 1;

        [Header("Ability scores")]
        [SerializeField, Range(1, 30)] private int strength = 10;
        [SerializeField, Range(1, 30)] private int dexterity = 10;
        [SerializeField, Range(1, 30)] private int constitution = 10;
        [SerializeField, Range(1, 30)] private int intelligence = 10;
        [SerializeField, Range(1, 30)] private int wisdom = 10;
        [SerializeField, Range(1, 30)] private int charisma = 10;

        [Header("Defences")]
        [SerializeField] private int maxHitPoints = 10;
        [SerializeField] private int armorClass = 10;
        [SerializeField] private int speedFeet = 30;

        [Header("Proficiencies")]
        [SerializeField] private List<SkillProficiencyRow> skills = new List<SkillProficiencyRow>();
        [SerializeField] private List<Ability> savingThrows = new List<Ability>();

        [Header("Spellcasting")]
        [Tooltip("Slots per level starting at level 1. Leave empty for a non-caster.")]
        [SerializeField] private int[] spellSlotsByLevel = Array.Empty<int>();

        [Header("Equipment")]
        [SerializeField] private WeaponRow weapon = new WeaponRow
        {
            weaponName = "Club",
            damageExpression = "1d6",
            reachFeet = GridPosition.FeetPerCell,
            proficient = true,
            addAbilityModifierToDamage = true
        };

        [Header("Presentation")]
        [SerializeField] private GameObject combatPrefab;
        [SerializeField] private Sprite portrait;

        public string CharacterId => string.IsNullOrWhiteSpace(characterId) ? name : characterId;
        public string DisplayName => displayName;
        public GameObject CombatPrefab => combatPrefab;
        public Sprite Portrait => portrait;
        public WeaponRow Weapon => weapon;

        public CharacterSheet ToSheet()
        {
            var abilities = new AbilityScores(strength, dexterity, constitution, intelligence, wisdom, charisma);

            var sheet = new CharacterSheet(displayName, level, abilities)
            {
                ClassName = className,
                MaxHitPoints = maxHitPoints,
                CurrentHitPoints = maxHitPoints,
                ArmorClass = armorClass,
                SpeedFeet = speedFeet
            };

            foreach (var row in skills)
            {
                sheet.WithSkill(row.skill, row.tier);
            }

            foreach (var ability in savingThrows)
            {
                sheet.WithSavingThrow(ability);
            }

            if (spellSlotsByLevel != null && spellSlotsByLevel.Length > 0)
            {
                sheet.SetSpellSlots(SpellSlots.FromMaximums(spellSlotsByLevel));
            }

            return sheet;
        }

        public WeaponProfile ToWeapon() => weapon.ToWeapon();

        private void OnValidate()
        {
            level = Mathf.Clamp(level, Proficiency.MinLevel, Proficiency.MaxLevel);
            maxHitPoints = Mathf.Max(1, maxHitPoints);
            speedFeet = Mathf.Max(0, speedFeet);

            if (!string.IsNullOrWhiteSpace(weapon.damageExpression)
                && !DiceExpression.TryParse(weapon.damageExpression, out _))
            {
                Debug.LogWarning($"[{name}] '{weapon.damageExpression}' is not a valid dice expression.", this);
            }
        }
    }
}
