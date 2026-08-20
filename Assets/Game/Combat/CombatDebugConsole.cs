using System.Collections.Generic;
using System.Linq;
using Jitaku.Game.Exploration;
using Jitaku.Game.UI;
using Jitaku.Rules.Combat;
using UnityEngine;

namespace Jitaku.Game.Combat
{
    /// <summary>
    /// An IMGUI control panel for building and testing combat in isolation, before any of
    /// it touches story content. Deliberately ugly and dependency-free: no canvas, no
    /// prefabs, nothing to wire up. Shipping combat UI replaces it later.
    /// </summary>
    [RequireComponent(typeof(EncounterRunner))]
    public class CombatDebugConsole : MonoBehaviour
    {
        [SerializeField] private bool visible = true;
        [SerializeField] private bool clickToMove = true;
        [SerializeField] private int logLinesShown = 12;

        private readonly List<string> _log = new List<string>();
        private EncounterRunner _runner;
        private Camera _camera;

        private void Awake()
        {
            _runner = GetComponent<EncounterRunner>();
            _runner.Logged += OnLogged;
        }

        private void OnDestroy()
        {
            if (_runner != null)
            {
                _runner.Logged -= OnLogged;
            }
        }

        private void OnLogged(CombatEvent combatEvent)
        {
            _log.Add(combatEvent.Message);

            if (_log.Count > 200)
            {
                _log.RemoveRange(0, 100);
            }
        }

        private void Update()
        {
            if (PauseMenuController.IsOpen
                || !clickToMove
                || _runner.Encounter == null
                || _runner.Encounter.IsOver)
            {
                return;
            }

            var current = _runner.Current;
            if (current == null || current.Team != Team.Party)
            {
                return;
            }

            if (!PointerInput.TryGetClick(out var screenPosition))
            {
                return;
            }

            if (!TryGetCellUnderPointer(screenPosition, out var cell))
            {
                return;
            }

            var occupant = _runner.CombatantAt(cell);
            if (occupant != null && occupant.IsHostileTo(current))
            {
                _runner.AttackWithCurrent(occupant);
                return;
            }

            _runner.MoveCurrentTo(cell);
        }

        private bool TryGetCellUnderPointer(Vector3 screenPosition, out GridPosition cell)
        {
            cell = default;

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null || _runner.Arena == null)
            {
                return false;
            }

            var ray = _camera.ScreenPointToRay(screenPosition);
            var ground = new Plane(Vector3.up, _runner.Arena.GridOrigin);

            if (!ground.Raycast(ray, out var distance))
            {
                return false;
            }

            cell = _runner.Arena.WorldToCell(ray.GetPoint(distance));
            return _runner.Arena.InBounds(cell);
        }

        private void OnGUI()
        {
            if (!visible || _runner.Encounter == null)
            {
                return;
            }

            GUI.skin.label.richText = true;

            var encounter = _runner.Encounter;
            var current = encounter.Current;

            GUILayout.BeginArea(new Rect(10, 10, 380, Screen.height - 20), GUI.skin.box);

            GUILayout.Label($"<b>Round {encounter.Round}</b>  -  {encounter.Outcome}");
            GUILayout.Label(current == null ? "No active combatant" : $"Turn: {current.Name} ({current.Team})");

            if (current != null)
            {
                GUILayout.Label(current.Actions.ToString());
            }

            GUILayout.Space(6);
            GUILayout.Label("<b>Combatants</b>");
            foreach (var combatant in encounter.TurnOrder)
            {
                var marker = ReferenceEquals(combatant, current) ? "> " : "   ";
                var status = combatant.IsConscious ? string.Empty : "  DOWN";
                GUILayout.Label($"{marker}{combatant.Name} init {combatant.Initiative}  " +
                                $"{combatant.Sheet.CurrentHitPoints}/{combatant.Sheet.MaxHitPoints}hp  " +
                                $"AC {combatant.Sheet.ArmorClass}  {combatant.Position}{status}");
            }

            GUILayout.Space(6);

            if (current != null && current.Team == Team.Party && !encounter.IsOver)
            {
                DrawPartyControls(current);
            }

            GUILayout.Space(6);
            GUILayout.Label("<b>Log</b>");
            foreach (var line in _log.Skip(Mathf.Max(0, _log.Count - logLinesShown)))
            {
                GUILayout.Label(line);
            }

            GUILayout.EndArea();
        }

        private void DrawPartyControls(Combatant current)
        {
            var nearestEnemy = _runner.Encounter.Combatants
                .Where(c => c.IsHostileTo(current) && c.IsConscious)
                .OrderBy(c => c.Position.DistanceInCells(current.Position))
                .FirstOrDefault();

            GUILayout.Label("<b>Actions</b>  (click the grid to move, click an enemy to attack)");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Attack nearest") && nearestEnemy != null)
            {
                _runner.AttackWithCurrent(nearestEnemy);
            }

            if (GUILayout.Button("Dodge"))
            {
                _runner.DodgeWithCurrent();
            }

            if (GUILayout.Button("Dash"))
            {
                _runner.DashWithCurrent();
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Sacred Flame") && nearestEnemy != null)
            {
                _runner.CastWithCurrent(SliceSpells.SacredFlame(), nearestEnemy);
            }

            if (GUILayout.Button("Guiding Bolt") && nearestEnemy != null)
            {
                _runner.CastWithCurrent(SliceSpells.GuidingBolt(), nearestEnemy);
            }

            if (GUILayout.Button("Cure Wounds (self)"))
            {
                _runner.CastWithCurrent(SliceSpells.CureWounds(), current);
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("End turn"))
            {
                _runner.EndCurrentTurn();
            }

            if (GUILayout.Button("Flee"))
            {
                _runner.FleeEncounter();
            }

            GUILayout.EndHorizontal();
        }
    }
}
