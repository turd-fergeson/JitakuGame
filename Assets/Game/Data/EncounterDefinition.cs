using System;
using System.Collections.Generic;
using Jitaku.Rules.Encounters;
using Jitaku.Rules.Saves;
using UnityEngine;

namespace Jitaku.Game.Data
{
    [Serializable]
    public struct EnemyGroup
    {
        public CharacterDefinition enemy;
        [Min(1)] public int count;
    }

    /// <summary>
    /// An authored fight. Turns designer data plus the live party into the
    /// EncounterRequest that the arena scene consumes.
    /// </summary>
    [CreateAssetMenu(menuName = "Jitaku/Encounter Definition", fileName = "NewEncounter")]
    public class EncounterDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string encounterId = string.Empty;
        [SerializeField] private string displayName = "Unnamed encounter";

        [Header("Arena")]
        [SerializeField] private CombatArenaDefinition arena;

        [Header("Enemies")]
        [SerializeField] private List<EnemyGroup> enemies = new List<EnemyGroup>();

        [Header("Rules")]
        [SerializeField] private bool allowFlee = true;
        [SerializeField] private int experienceAward;

        [Tooltip("Articy variable that receives won / lost / fled / unresolved.")]
        [SerializeField] private string outcomeVariable = string.Empty;

        public string EncounterId => string.IsNullOrWhiteSpace(encounterId) ? name : encounterId;
        public string DisplayName => displayName;
        public CombatArenaDefinition Arena => arena;
        public int ExperienceAward => experienceAward;
        public string OutcomeVariable => outcomeVariable;

        /// <summary>
        /// Builds the request. Surprise and formation come from narrative state rather than
        /// pre-combat positioning, which is what replaces "I attack from the balcony" in a
        /// dialogue-first game.
        /// </summary>
        public EncounterRequest BuildRequest(
            IEnumerable<CombatantSpec> party,
            string returnLocationId,
            StartingFormation formation = StartingFormation.Standard,
            IEnumerable<string> surprised = null,
            int randomSeed = 0)
        {
            var request = new EncounterRequest
            {
                EncounterId = EncounterId,
                ArenaId = arena != null ? arena.ArenaId : string.Empty,
                ReturnLocationId = returnLocationId,
                Formation = formation,
                AllowFlee = allowFlee,
                OutcomeVariable = outcomeVariable,
                RandomSeed = randomSeed
            };

            request.Party.AddRange(party);

            if (surprised != null)
            {
                request.SurprisedNames.AddRange(surprised);
            }

            foreach (var group in enemies)
            {
                if (group.enemy == null)
                {
                    continue;
                }

                for (var i = 0; i < Mathf.Max(1, group.count); i++)
                {
                    var sheet = group.enemy.ToSheet();

                    // Distinct names keep the combat log readable and make the surprise
                    // list unambiguous when several copies of one enemy are present.
                    if (Mathf.Max(1, group.count) > 1)
                    {
                        sheet.Name = $"{sheet.Name} {i + 1}";
                    }

                    var weapon = group.enemy.Weapon;
                    request.Enemies.Add(new CombatantSpec
                    {
                        Character = CharacterSnapshot.FromSheet(sheet),
                        WeaponName = weapon.weaponName,
                        WeaponDamage = weapon.damageExpression,
                        WeaponAbility = weapon.attackAbility.ToString(),
                        WeaponReachFeet = weapon.reachFeet,
                        WeaponIsRanged = weapon.isRanged
                    });
                }
            }

            return request;
        }
    }
}
