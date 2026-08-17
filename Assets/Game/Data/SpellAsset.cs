using Jitaku.Rules.Combat;
using Jitaku.Rules.Core;
using UnityEngine;

namespace Jitaku.Game.Data
{
    /// <summary>
    /// A spell as authored content. The reference block is imported from the SRD; the
    /// gameplay block has to be filled in by hand, because how a spell resolves cannot be
    /// reliably inferred from its prose. Anything still marked needsGameplayMapping is
    /// readable in the codex but not yet castable.
    /// </summary>
    [CreateAssetMenu(menuName = "Jitaku/Spell", fileName = "NewSpell")]
    public class SpellAsset : ScriptableObject
    {
        [Header("Reference (imported from SRD)")]
        [SerializeField] private string slug = string.Empty;
        [SerializeField] private string displayName = string.Empty;
        [SerializeField, Range(0, 9)] private int level;
        [SerializeField] private string school = string.Empty;
        [SerializeField] private string castingTime = string.Empty;
        [SerializeField] private string range = string.Empty;
        [SerializeField] private string duration = string.Empty;
        [SerializeField] private string components = string.Empty;
        [SerializeField] private bool requiresConcentration;
        [SerializeField] private bool canBeCastAsRitual;
        [SerializeField] private string classes = string.Empty;
        [SerializeField, TextArea(4, 12)] private string description = string.Empty;
        [SerializeField, TextArea(2, 6)] private string higherLevel = string.Empty;

        [Header("Gameplay (authored by hand)")]
        [Tooltip("True until someone decides how this spell actually resolves in play.")]
        [SerializeField] private bool needsGameplayMapping = true;

        [SerializeField] private SpellResolution resolution = SpellResolution.Utility;
        [SerializeField] private Ability saveAbility = Ability.Dexterity;
        [SerializeField] private Ability castingAbility = Ability.Wisdom;
        [Tooltip("Damage or healing, e.g. 4d6 or 2d8.")]
        [SerializeField] private string effectExpression = string.Empty;
        [SerializeField] private bool halfDamageOnSuccessfulSave;
        [SerializeField] private bool addCastingModifierToEffect;
        [SerializeField] private int rangeFeet = 60;

        public string Slug => slug;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public int Level => level;
        public string School => school;
        public string Description => description;
        public string HigherLevel => higherLevel;
        public string CastingTime => castingTime;
        public string RangeText => range;
        public string Duration => duration;
        public string Components => components;
        public bool RequiresConcentration => requiresConcentration;
        public bool CanBeCastAsRitual => canBeCastAsRitual;
        public string Classes => classes;
        public bool NeedsGameplayMapping => needsGameplayMapping;
        public bool IsCastable => !needsGameplayMapping;

        /// <summary>Returns null when the spell has no gameplay mapping yet.</summary>
        public SpellDefinition ToDefinition()
        {
            if (needsGameplayMapping)
            {
                return null;
            }

            var definition = new SpellDefinition(DisplayName, level, resolution)
            {
                SaveAbility = saveAbility,
                CastingAbility = castingAbility,
                RangeFeet = rangeFeet,
                HalfDamageOnSuccessfulSave = halfDamageOnSuccessfulSave,
                AddCastingModifierToEffect = addCastingModifierToEffect
            };

            if (!string.IsNullOrWhiteSpace(effectExpression))
            {
                definition.WithEffect(effectExpression);
            }

            return definition;
        }

        public void ApplyImportedReference(
            string importedSlug,
            string importedName,
            int importedLevel,
            string importedSchool,
            string importedCastingTime,
            string importedRange,
            string importedDuration,
            string importedComponents,
            bool concentration,
            bool ritual,
            string importedClasses,
            string importedDescription,
            string importedHigherLevel)
        {
            slug = importedSlug;
            displayName = importedName;
            level = Mathf.Clamp(importedLevel, 0, 9);
            school = importedSchool;
            castingTime = importedCastingTime;
            range = importedRange;
            duration = importedDuration;
            components = importedComponents;
            requiresConcentration = concentration;
            canBeCastAsRitual = ritual;
            classes = importedClasses;
            description = importedDescription;
            higherLevel = importedHigherLevel;
        }

        private void OnValidate()
        {
            if (!needsGameplayMapping
                && !string.IsNullOrWhiteSpace(effectExpression)
                && !DiceExpression.TryParse(effectExpression, out _))
            {
                Debug.LogWarning($"[{name}] '{effectExpression}' is not a valid dice expression.", this);
            }
        }
    }
}
