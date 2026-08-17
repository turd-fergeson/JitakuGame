using System;
using System.Collections.Generic;
using System.Linq;
using Jitaku.Game.Data;
using Jitaku.Rules.Core;
using Jitaku.Rules.Encounters;
using Jitaku.Rules.Saves;
using UnityEngine;

namespace Jitaku.Game.Bootstrap
{
    /// <summary>
    /// The one long-lived object in the game. Owns the party's rules-layer sheets and the
    /// narrative world state, and survives every scene load - including the additive swap
    /// into a combat arena and back.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameSession : MonoBehaviour
    {
        [Header("Starting party")]
        [SerializeField] private List<CharacterDefinition> startingParty = new List<CharacterDefinition>();

        [Header("Randomness")]
        [Tooltip("Leave at 0 for a time-seeded run. Set a value to make a playtest reproducible.")]
        [SerializeField] private int randomSeed;

        private readonly List<CharacterSheet> _party = new List<CharacterSheet>();
        private readonly Dictionary<string, CharacterDefinition> _definitionsByName =
            new Dictionary<string, CharacterDefinition>(StringComparer.OrdinalIgnoreCase);

        public static GameSession Instance { get; private set; }

        public IReadOnlyList<CharacterSheet> Party => _party;
        public WorldState World { get; private set; } = new WorldState();
        public IRandomSource Rng { get; private set; }
        public string CurrentLocationId { get; set; } = string.Empty;

        /// <summary>The character skill checks resolve against unless a specific sheet is named.</summary>
        public CharacterSheet Protagonist => _party.Count > 0 ? _party[0] : null;

        public event Action<CheckOutcome> CheckResolved;
        public event Action PartyChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            Rng = randomSeed == 0 ? new SystemRandomSource() : new SystemRandomSource(randomSeed);

            if (_party.Count == 0)
            {
                BuildStartingParty();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void BuildStartingParty()
        {
            foreach (var definition in startingParty.Where(d => d != null))
            {
                var sheet = definition.ToSheet();
                _party.Add(sheet);
                _definitionsByName[sheet.Name] = definition;
            }

            PartyChanged?.Invoke();
        }

        public CharacterSheet FindMember(string characterName)
        {
            if (string.IsNullOrWhiteSpace(characterName))
            {
                return Protagonist;
            }

            return _party.FirstOrDefault(s => string.Equals(s.Name, characterName, StringComparison.OrdinalIgnoreCase))
                   ?? Protagonist;
        }

        /// <summary>
        /// Resolves a skill check and raises CheckResolved so the UI can show the arithmetic.
        /// Dialogue calls this rather than rolling dice itself.
        /// </summary>
        public CheckOutcome SkillCheck(Skill skill, int difficultyClass, string characterName = null, RollMode mode = RollMode.Normal)
        {
            var sheet = FindMember(characterName);
            if (sheet == null)
            {
                Debug.LogError("[Jitaku] Skill check requested with no party member available.");
                return null;
            }

            var outcome = Checks.SkillCheck(sheet, skill, difficultyClass, Rng, mode);
            CheckResolved?.Invoke(outcome);
            return outcome;
        }

        public bool PassiveCheck(Skill skill, int difficultyClass, string characterName = null)
        {
            var sheet = FindMember(characterName);
            return sheet != null && Checks.PassiveBeats(sheet, skill, difficultyClass);
        }

        /// <summary>Highest passive score across the party - the "someone in the group notices" rule.</summary>
        public bool PartyPassiveCheck(Skill skill, int difficultyClass) =>
            _party.Any(sheet => Checks.PassiveBeats(sheet, skill, difficultyClass));

        public List<CombatantSpec> BuildPartySpecs()
        {
            return _party.Select(sheet =>
            {
                var spec = new CombatantSpec { Character = CharacterSnapshot.FromSheet(sheet) };

                if (_definitionsByName.TryGetValue(sheet.Name, out var definition))
                {
                    var weapon = definition.Weapon;
                    spec.WeaponName = weapon.weaponName;
                    spec.WeaponDamage = weapon.damageExpression;
                    spec.WeaponAbility = weapon.attackAbility.ToString();
                    spec.WeaponReachFeet = weapon.reachFeet;
                    spec.WeaponIsRanged = weapon.isRanged;
                }

                return spec;
            }).ToList();
        }

        /// <summary>
        /// Writes post-combat state back onto the live sheets. Matching is by id first so a
        /// renamed character still lands on the right sheet.
        /// </summary>
        public void ApplyEncounterResult(EncounterResult result)
        {
            if (result == null)
            {
                return;
            }

            foreach (var snapshot in result.PartyAfter)
            {
                var sheet = _party.FirstOrDefault(s => s.Id.ToString() == snapshot.Id)
                            ?? _party.FirstOrDefault(s => string.Equals(s.Name, snapshot.Name, StringComparison.OrdinalIgnoreCase));

                if (sheet == null)
                {
                    continue;
                }

                sheet.CurrentHitPoints = snapshot.CurrentHitPoints;
                sheet.TemporaryHitPoints = snapshot.TemporaryHitPoints;
                sheet.SpellSlots.RestoreFromSnapshot(snapshot.SpellSlotMaximums, snapshot.SpellSlotCurrent);

                sheet.Conditions.Clear();
                foreach (var condition in snapshot.Conditions ?? new List<string>())
                {
                    if (Enum.TryParse(condition, out Condition parsed))
                    {
                        sheet.Conditions.Add(parsed);
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(result.OutcomeVariable))
            {
                World.SetText(result.OutcomeVariable, result.OutcomeFlag);
            }

            PartyChanged?.Invoke();
        }

        public SaveGame CaptureSave(string saveName)
        {
            return new SaveGame
            {
                SaveName = saveName,
                CurrentLocationId = CurrentLocationId,
                Party = _party.Select(CharacterSnapshot.FromSheet).ToList(),
                World = World.ToSnapshot()
            };
        }

        public void RestoreSave(SaveGame save)
        {
            if (save == null)
            {
                return;
            }

            SaveMigrations.Migrate(save);

            _party.Clear();
            foreach (var snapshot in save.Party ?? new List<CharacterSnapshot>())
            {
                _party.Add(snapshot.ToSheet());
            }

            World = WorldState.FromSnapshot(save.World);
            CurrentLocationId = save.CurrentLocationId;
            PartyChanged?.Invoke();
        }
    }
}
