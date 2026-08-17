using System;
using System.Collections.Generic;
using System.Linq;
using Jitaku.Game.Bootstrap;
using Jitaku.Game.Data;
using Jitaku.Rules.Combat;
using Jitaku.Rules.Core;
using Jitaku.Rules.Encounters;
using Jitaku.Rules.Saves;
using UnityEngine;

namespace Jitaku.Game.Combat
{
    /// <summary>
    /// Drives one fight. All 5e semantics live in the rules assembly; this class only
    /// spawns views, translates cells to world space, feeds player and AI intent in, and
    /// reports the result back through the encounter contract.
    ///
    /// It runs standalone in an isolated test scene (using the debug rosters below) as well
    /// as inside a real transition, which is how combat gets built without touching story
    /// content - the thing that stalls projects for years when it goes wrong.
    /// </summary>
    [DisallowMultipleComponent]
    public class EncounterRunner : MonoBehaviour
    {
        [Header("Arena")]
        [SerializeField] private CombatArenaDefinition arena;
        [SerializeField] private Camera arenaCamera;

        [Header("Isolated testing")]
        [Tooltip("Used only when no EncounterRequest was handed over, i.e. when playing this scene directly.")]
        [SerializeField] private List<CharacterDefinition> debugParty = new List<CharacterDefinition>();
        [SerializeField] private List<CharacterDefinition> debugEnemies = new List<CharacterDefinition>();
        [SerializeField] private int debugSeed = 12345;

        [Header("Presentation")]
        [SerializeField] private List<CharacterDefinition> characterCatalog = new List<CharacterDefinition>();
        [SerializeField] private float unitHeight = 1f;
        [SerializeField] private float aiTurnDelaySeconds = 0.6f;

        private readonly Dictionary<Combatant, GameObject> _views = new Dictionary<Combatant, GameObject>();
        private EncounterRequest _request;
        private float _aiTimer;
        private bool _finished;

        public Encounter Encounter { get; private set; }
        public CombatArenaDefinition Arena => arena;
        public Combatant Current => Encounter?.Current;

        public event Action<CombatEvent> Logged;
        public event Action TurnChanged;
        public event Action<EncounterResult> Finished;

        private int _lastLogCount;
        private Combatant _lastCurrent;

        private void Start()
        {
            if (arena == null)
            {
                Debug.LogError("[Jitaku] EncounterRunner has no CombatArenaDefinition assigned.", this);
                return;
            }

            _request = EncounterTransition.PendingRequest ?? BuildDebugRequest();

            if (_request == null)
            {
                Debug.LogError("[Jitaku] No encounter request and no debug roster; nothing to run.", this);
                return;
            }

            var rng = _request.RandomSeed != 0
                ? new SystemRandomSource(_request.RandomSeed)
                : GameSession.Instance?.Rng ?? new SystemRandomSource();

            Encounter = EncounterFactory.Build(_request, arena.PartySpawns(), arena.EnemySpawns(), rng);

            SpawnViews();
            FrameCamera();

            Encounter.Start(_request.SurprisedSet());
            PumpEvents();
        }

        private EncounterRequest BuildDebugRequest()
        {
            if (debugParty.Count == 0 && debugEnemies.Count == 0)
            {
                return null;
            }

            var request = new EncounterRequest
            {
                EncounterId = "debug_encounter",
                ArenaId = arena.ArenaId,
                RandomSeed = debugSeed,
                AllowFlee = true
            };

            request.Party.AddRange(debugParty.Where(d => d != null).Select(ToSpec));
            request.Enemies.AddRange(debugEnemies.Where(d => d != null).Select(ToSpec));
            return request;
        }

        private static CombatantSpec ToSpec(CharacterDefinition definition)
        {
            var weapon = definition.Weapon;
            return new CombatantSpec
            {
                Character = CharacterSnapshot.FromSheet(definition.ToSheet()),
                WeaponName = weapon.weaponName,
                WeaponDamage = weapon.damageExpression,
                WeaponAbility = weapon.attackAbility.ToString(),
                WeaponReachFeet = weapon.reachFeet,
                WeaponIsRanged = weapon.isRanged
            };
        }

        private void SpawnViews()
        {
            foreach (var combatant in Encounter.Combatants)
            {
                var definition = characterCatalog.FirstOrDefault(d =>
                    d != null && combatant.Name.StartsWith(d.DisplayName, StringComparison.OrdinalIgnoreCase));

                GameObject view;
                if (definition != null && definition.CombatPrefab != null)
                {
                    view = Instantiate(definition.CombatPrefab);
                }
                else
                {
                    view = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    view.transform.localScale = new Vector3(0.7f, unitHeight * 0.5f, 0.7f);
                }

                view.name = $"Unit_{combatant.Team}_{combatant.Name}";
                view.transform.SetParent(transform, worldPositionStays: false);
                view.transform.position = WorldPositionOf(combatant);
                _views[combatant] = view;
            }
        }

        private Vector3 WorldPositionOf(Combatant combatant) =>
            arena.CellToWorld(combatant.Position) + Vector3.up * (unitHeight * 0.5f);

        private void FrameCamera()
        {
            if (arenaCamera == null)
            {
                arenaCamera = Camera.main;
            }

            if (arenaCamera == null)
            {
                return;
            }

            var centre = arena.CellToWorld(new GridPosition(arena.Width / 2, arena.Height / 2));
            arenaCamera.orthographic = true;
            arenaCamera.orthographicSize = arena.OrthographicSize;
            arenaCamera.transform.SetPositionAndRotation(centre + arena.CameraOffset, arena.CameraRotation);
        }

        private void Update()
        {
            if (Encounter == null || _finished)
            {
                return;
            }

            if (Encounter.IsOver)
            {
                Finish();
                return;
            }

            TickEnemyTurn();
        }

        private void TickEnemyTurn()
        {
            var current = Encounter.Current;
            if (current == null || current.Team != Team.Enemies)
            {
                _aiTimer = 0f;
                return;
            }

            _aiTimer += Time.deltaTime;
            if (_aiTimer < aiTurnDelaySeconds)
            {
                return;
            }

            _aiTimer = 0f;
            TakeEnemyTurn(current);
        }

        /// <summary>
        /// Deliberately simple AI: close on the nearest conscious party member and swing.
        /// Enough to prove the action economy and opportunity attacks work; smarter
        /// behaviour belongs after the slice is playable.
        /// </summary>
        private void TakeEnemyTurn(Combatant enemy)
        {
            var target = Encounter.Combatants
                .Where(c => c.Team == Team.Party && c.IsConscious)
                .OrderBy(c => c.Position.DistanceInCells(enemy.Position))
                .FirstOrDefault();

            if (target == null)
            {
                Encounter.EndTurn();
                PumpEvents();
                return;
            }

            if (!enemy.Position.IsWithinReach(target.Position, enemy.ReachFeet))
            {
                var path = BuildPath(enemy, target.Position, enemy.Actions.MovementRemainingFeet);
                if (path != null && path.Count > 0)
                {
                    // Stop short of the target's own square.
                    if (path[path.Count - 1] == target.Position)
                    {
                        path.RemoveAt(path.Count - 1);
                    }

                    if (path.Count > 0)
                    {
                        Encounter.TryMove(enemy, path);
                        SyncViews();
                    }
                }
            }

            if (enemy.Position.IsWithinReach(target.Position, enemy.ReachFeet))
            {
                Encounter.TryAttack(enemy, target);
            }

            Encounter.EndTurn();
            PumpEvents();
        }

        public HashSet<GridPosition> OccupiedCells(Combatant excluding = null)
        {
            return new HashSet<GridPosition>(Encounter.Combatants
                .Where(c => c.IsConscious && c != excluding)
                .Select(c => c.Position));
        }

        public List<GridPosition> BuildPath(Combatant mover, GridPosition destination, int movementBudgetFeet)
        {
            var path = GridPathfinder.FindPath(mover.Position, destination, arena, OccupiedCells(mover));
            if (path == null)
            {
                return null;
            }

            var maxCells = Math.Max(0, movementBudgetFeet / GridPosition.FeetPerCell);
            if (path.Count > maxCells)
            {
                path = path.Take(maxCells).ToList();
            }

            return path;
        }

        public Dictionary<GridPosition, int> ReachableCellsForCurrent()
        {
            var current = Encounter?.Current;
            if (current == null)
            {
                return new Dictionary<GridPosition, int>();
            }

            return GridPathfinder.ReachableCells(
                current.Position,
                current.Actions.MovementRemainingFeet,
                arena,
                OccupiedCells(current));
        }

        public bool MoveCurrentTo(GridPosition destination)
        {
            var current = Encounter?.Current;
            if (current == null)
            {
                return false;
            }

            var path = BuildPath(current, destination, current.Actions.MovementRemainingFeet);
            if (path == null || path.Count == 0)
            {
                return false;
            }

            var moved = Encounter.TryMove(current, path);
            SyncViews();
            PumpEvents();
            return moved;
        }

        public AttackResult AttackWithCurrent(Combatant target)
        {
            var result = Encounter?.TryAttack(Encounter.Current, target);
            SyncViews();
            PumpEvents();
            return result;
        }

        public SpellCastResult CastWithCurrent(SpellDefinition spell, params Combatant[] targets)
        {
            var result = Encounter?.TryCastSpell(Encounter.Current, spell, targets);
            SyncViews();
            PumpEvents();
            return result;
        }

        public bool DodgeWithCurrent()
        {
            var ok = Encounter != null && Encounter.TryDodge(Encounter.Current);
            PumpEvents();
            return ok;
        }

        public bool DashWithCurrent()
        {
            var ok = Encounter != null && Encounter.TryDash(Encounter.Current);
            PumpEvents();
            return ok;
        }

        public void EndCurrentTurn()
        {
            Encounter?.EndTurn();
            PumpEvents();
        }

        public void FleeEncounter()
        {
            if (_request != null && !_request.AllowFlee)
            {
                Debug.Log("[Jitaku] This encounter does not allow fleeing.");
                return;
            }

            Encounter?.Flee();
            PumpEvents();
        }

        public Combatant CombatantAt(GridPosition cell) =>
            Encounter?.Combatants.FirstOrDefault(c => c.IsConscious && c.Position == cell);

        private void SyncViews()
        {
            foreach (var pair in _views)
            {
                if (pair.Value == null)
                {
                    continue;
                }

                pair.Value.transform.position = WorldPositionOf(pair.Key);
                pair.Value.SetActive(pair.Key.IsConscious);
            }
        }

        /// <summary>Forwards anything new in the rules-layer log, then notifies on turn changes.</summary>
        private void PumpEvents()
        {
            if (Encounter == null)
            {
                return;
            }

            for (var i = _lastLogCount; i < Encounter.Log.Count; i++)
            {
                Logged?.Invoke(Encounter.Log[i]);
            }

            _lastLogCount = Encounter.Log.Count;

            if (!ReferenceEquals(_lastCurrent, Encounter.Current))
            {
                _lastCurrent = Encounter.Current;
                TurnChanged?.Invoke();
            }

            if (Encounter.IsOver)
            {
                Finish();
            }
        }

        private void Finish()
        {
            if (_finished)
            {
                return;
            }

            _finished = true;
            SyncViews();

            var result = EncounterResult.From(_request, Encounter);
            result.ExperienceAwarded = _request?.Enemies?.Count * 50 ?? 0;

            Debug.Log($"[Jitaku] Encounter '{result.EncounterId}' ended: {result.OutcomeFlag} after {result.RoundsElapsed} rounds.");

            Finished?.Invoke(result);
            EncounterTransition.Instance?.Complete(result);
        }
    }
}
