using System;
using System.Collections.Generic;
using System.Linq;
using Jitaku.Rules.Combat;
using Jitaku.Rules.Core;
using Jitaku.Rules.Saves;

namespace Jitaku.Rules.Encounters
{
    public enum StartingFormation
    {
        Standard,
        PartyAmbushed,
        EnemiesAmbushed,
        Surrounded
    }

    public sealed class CombatantSpec
    {
        public CharacterSnapshot Character { get; set; }

        /// <summary>Index into the arena's spawn zone for this team. -1 lets the arena choose.</summary>
        public int SpawnSlot { get; set; } = -1;

        public string WeaponName { get; set; }
        public string WeaponDamage { get; set; }
        public string WeaponAbility { get; set; } = nameof(Ability.Strength);
        public int WeaponReachFeet { get; set; } = GridPosition.FeetPerCell;
        public bool WeaponIsRanged { get; set; }

        public WeaponProfile ToWeapon()
        {
            if (string.IsNullOrWhiteSpace(WeaponName) || string.IsNullOrWhiteSpace(WeaponDamage))
            {
                return null;
            }

            var ability = Enum.TryParse(WeaponAbility, out Ability parsed) ? parsed : Ability.Strength;
            return new WeaponProfile(WeaponName, ability, WeaponDamage, WeaponReachFeet, WeaponIsRanged);
        }
    }

    /// <summary>
    /// Everything the arena scene needs to run a fight. Combat lives in its own scene, so
    /// this is the only channel between the overworld and the arena - keeping it a plain
    /// serializable payload is what makes that transition ordinary rather than special-cased.
    /// </summary>
    public sealed class EncounterRequest
    {
        public string EncounterId { get; set; }
        public string ArenaId { get; set; }
        public string ReturnLocationId { get; set; }

        public List<CombatantSpec> Party { get; set; } = new List<CombatantSpec>();
        public List<CombatantSpec> Enemies { get; set; } = new List<CombatantSpec>();

        public StartingFormation Formation { get; set; } = StartingFormation.Standard;

        /// <summary>
        /// Names rolling initiative with disadvantage. Populated from dialogue and skill
        /// check results, which is how narrative choices feed the tactical layer.
        /// </summary>
        public List<string> SurprisedNames { get; set; } = new List<string>();

        public bool AllowFlee { get; set; } = true;
        public int RandomSeed { get; set; }

        /// <summary>Articy variable to receive the outcome flag, e.g. "quest.dockyard_fight".</summary>
        public string OutcomeVariable { get; set; }

        public ISet<string> SurprisedSet() =>
            new HashSet<string>(SurprisedNames ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
    }

    public sealed class EncounterResult
    {
        public string EncounterId { get; set; }
        public string ReturnLocationId { get; set; }
        public EncounterOutcome Outcome { get; set; }
        public int RoundsElapsed { get; set; }

        /// <summary>Post-combat party state, written straight back onto the live sheets.</summary>
        public List<CharacterSnapshot> PartyAfter { get; set; } = new List<CharacterSnapshot>();

        public List<string> DownedPartyMembers { get; set; } = new List<string>();
        public List<string> DefeatedEnemies { get; set; } = new List<string>();
        public List<string> Loot { get; set; } = new List<string>();
        public int ExperienceAwarded { get; set; }
        public string OutcomeVariable { get; set; }

        /// <summary>The value written to the articy variable named by OutcomeVariable.</summary>
        public string OutcomeFlag => Outcome switch
        {
            EncounterOutcome.PartyVictory => "won",
            EncounterOutcome.PartyDefeat => "lost",
            EncounterOutcome.PartyFled => "fled",
            _ => "unresolved"
        };

        public static EncounterResult From(EncounterRequest request, Encounter encounter)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (encounter == null) throw new ArgumentNullException(nameof(encounter));

            var party = encounter.Combatants.Where(c => c.Team == Team.Party).ToList();

            return new EncounterResult
            {
                EncounterId = request.EncounterId,
                ReturnLocationId = request.ReturnLocationId,
                Outcome = encounter.Outcome,
                RoundsElapsed = encounter.Round,
                OutcomeVariable = request.OutcomeVariable,
                PartyAfter = party.Select(c => CharacterSnapshot.FromSheet(c.Sheet)).ToList(),
                DownedPartyMembers = party.Where(c => !c.IsConscious).Select(c => c.Name).ToList(),
                DefeatedEnemies = encounter.Combatants
                    .Where(c => c.Team == Team.Enemies && !c.IsConscious)
                    .Select(c => c.Name)
                    .ToList()
            };
        }
    }

    public static class EncounterFactory
    {
        /// <summary>
        /// Builds a runnable encounter from a request. Spawn positions come from the arena
        /// definition in the Unity layer; the fallback here keeps the rules layer testable
        /// without any scene data.
        /// </summary>
        public static Encounter Build(
            EncounterRequest request,
            IReadOnlyList<GridPosition> partySpawns = null,
            IReadOnlyList<GridPosition> enemySpawns = null,
            IRandomSource rng = null)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            var combatants = new List<Combatant>();
            combatants.AddRange(BuildTeam(request.Party, Team.Party, partySpawns, 0));
            combatants.AddRange(BuildTeam(request.Enemies, Team.Enemies, enemySpawns, 6));

            return new Encounter(combatants, rng ?? new SystemRandomSource(request.RandomSeed));
        }

        private static IEnumerable<Combatant> BuildTeam(
            IReadOnlyList<CombatantSpec> specs,
            Team team,
            IReadOnlyList<GridPosition> spawns,
            int fallbackRow)
        {
            for (var i = 0; i < (specs?.Count ?? 0); i++)
            {
                var spec = specs[i];
                var slot = spec.SpawnSlot >= 0 ? spec.SpawnSlot : i;

                var position = spawns != null && spawns.Count > 0
                    ? spawns[Math.Min(slot, spawns.Count - 1)]
                    : new GridPosition(slot, fallbackRow);

                yield return new Combatant(spec.Character.ToSheet(), team, position)
                {
                    Weapon = spec.ToWeapon()
                };
            }
        }
    }
}
