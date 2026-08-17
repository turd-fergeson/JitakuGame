using System;
using System.Collections.Generic;
using System.Linq;
using Jitaku.Rules.Core;

namespace Jitaku.Rules.Combat
{
    public enum EncounterOutcome
    {
        InProgress,
        PartyVictory,
        PartyDefeat,
        PartyFled
    }

    public enum CombatEventKind
    {
        EncounterStarted,
        RoundStarted,
        TurnStarted,
        Move,
        Attack,
        OpportunityAttack,
        Spell,
        Dodge,
        Dash,
        Downed,
        EncounterEnded
    }

    public sealed class CombatEvent
    {
        public CombatEvent(CombatEventKind kind, string message)
        {
            Kind = kind;
            Message = message;
        }

        public CombatEventKind Kind { get; }
        public string Message { get; }
        public AttackResult Attack { get; set; }
        public CheckOutcome Check { get; set; }

        public override string ToString() => Message;
    }

    /// <summary>
    /// Turn-based 5e combat on a grid, with no presentation concerns. The Unity layer
    /// drives this by calling the Try* methods and rendering the resulting events.
    /// </summary>
    public sealed class Encounter
    {
        private readonly IRandomSource _rng;
        private readonly List<Combatant> _combatants;
        private readonly List<CombatEvent> _log = new List<CombatEvent>();
        private List<Combatant> _turnOrder = new List<Combatant>();
        private int _consecutiveSkippedTurns;

        public Encounter(IEnumerable<Combatant> combatants, IRandomSource rng)
        {
            _combatants = combatants?.ToList() ?? throw new ArgumentNullException(nameof(combatants));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));

            if (_combatants.Count == 0)
            {
                throw new ArgumentException("An encounter needs at least one combatant.", nameof(combatants));
            }
        }

        public int Round { get; private set; }
        public int TurnIndex { get; private set; }
        public bool Started { get; private set; }
        public EncounterOutcome Outcome { get; private set; } = EncounterOutcome.InProgress;

        public IReadOnlyList<Combatant> Combatants => _combatants;
        public IReadOnlyList<Combatant> TurnOrder => _turnOrder;
        public IReadOnlyList<CombatEvent> Log => _log;

        public Combatant Current => _turnOrder.Count > 0 && TurnIndex < _turnOrder.Count ? _turnOrder[TurnIndex] : null;

        public bool IsOver => Outcome != EncounterOutcome.InProgress;

        public void Start(ISet<string> surprisedNames = null)
        {
            if (Started)
            {
                throw new InvalidOperationException("Encounter already started.");
            }

            _turnOrder = Initiative.RollOrder(_combatants, _rng, surprisedNames);
            Started = true;
            Round = 1;
            TurnIndex = 0;

            Record(CombatEventKind.EncounterStarted,
                "Initiative: " + string.Join(", ", _turnOrder.Select(c => $"{c.Name} {c.Initiative}")));
            Record(CombatEventKind.RoundStarted, "Round 1");

            BeginCurrentTurn();
        }

        private void BeginCurrentTurn()
        {
            var current = Current;
            if (current == null)
            {
                return;
            }

            current.BeginTurn();
            Record(CombatEventKind.TurnStarted, $"{current.Name}'s turn");

            if (!current.CanAct)
            {
                // Guard against every remaining combatant being incapacitated without
                // either side being defeated, which would otherwise recurse forever.
                _consecutiveSkippedTurns++;
                if (_consecutiveSkippedTurns >= _turnOrder.Count)
                {
                    Record(CombatEventKind.EncounterEnded, "Stalemate: no combatant can act");
                    Outcome = EncounterOutcome.PartyFled;
                    return;
                }

                EndTurn();
                return;
            }

            _consecutiveSkippedTurns = 0;
        }

        public void EndTurn()
        {
            if (!Started || IsOver)
            {
                return;
            }

            TurnIndex++;

            if (TurnIndex >= _turnOrder.Count)
            {
                TurnIndex = 0;
                Round++;
                Record(CombatEventKind.RoundStarted, $"Round {Round}");
            }

            if (EvaluateOutcome() != EncounterOutcome.InProgress)
            {
                return;
            }

            BeginCurrentTurn();
        }

        public bool TryDodge(Combatant combatant)
        {
            if (!IsActive(combatant) || !combatant.Actions.TrySpendAction())
            {
                return false;
            }

            combatant.IsDodging = true;
            Record(CombatEventKind.Dodge, $"{combatant.Name} takes the Dodge action");
            return true;
        }

        public bool TryDash(Combatant combatant)
        {
            if (!IsActive(combatant) || !combatant.Actions.TryDash())
            {
                return false;
            }

            Record(CombatEventKind.Dash, $"{combatant.Name} Dashes ({combatant.Actions.MovementRemainingFeet}ft remaining)");
            return true;
        }

        /// <summary>
        /// Moves a combatant along a path of adjacent cells, spending movement per step and
        /// provoking opportunity attacks from hostiles whose reach the combatant leaves.
        /// Movement stops early if the combatant is downed mid-path.
        /// </summary>
        public bool TryMove(Combatant combatant, IReadOnlyList<GridPosition> path)
        {
            if (!IsActive(combatant) || path == null || path.Count == 0)
            {
                return false;
            }

            var cost = path.Count * GridPosition.FeetPerCell;
            if (!combatant.Actions.CanMove(cost))
            {
                return false;
            }

            var start = combatant.Position;
            foreach (var step in path)
            {
                if (!combatant.Position.IsAdjacent(step))
                {
                    throw new ArgumentException(
                        $"Path step {step} is not adjacent to {combatant.Position}; pathfinding must supply contiguous cells.",
                        nameof(path));
                }

                var from = combatant.Position;
                combatant.Actions.TrySpendMovement(GridPosition.FeetPerCell);
                combatant.Position = step;

                ProvokeOpportunityAttacks(combatant, from, step);

                if (!combatant.IsConscious)
                {
                    break;
                }
            }

            Record(CombatEventKind.Move, $"{combatant.Name} moves {start} -> {combatant.Position}");
            EvaluateOutcome();
            return true;
        }

        private void ProvokeOpportunityAttacks(Combatant mover, GridPosition from, GridPosition to)
        {
            foreach (var hostile in _combatants.Where(c => c.IsHostileTo(mover) && c.CanAct).ToList())
            {
                var wasInReach = hostile.Position.IsWithinReach(from, hostile.ReachFeet);
                var stillInReach = hostile.Position.IsWithinReach(to, hostile.ReachFeet);

                if (!wasInReach || stillInReach || hostile.Weapon == null)
                {
                    continue;
                }

                var result = Attacks.ResolveOpportunityAttack(hostile, mover, _rng);
                if (result == null)
                {
                    continue;
                }

                Record(CombatEventKind.OpportunityAttack,
                    $"Opportunity attack - {result.Explain()}", attack: result);

                if (!mover.IsConscious)
                {
                    Record(CombatEventKind.Downed, $"{mover.Name} is down");
                    break;
                }
            }
        }

        public AttackResult TryAttack(Combatant attacker, Combatant target)
        {
            if (!IsActive(attacker) || target == null || !target.IsConscious)
            {
                return null;
            }

            if (!attacker.Position.IsWithinReach(target.Position, attacker.ReachFeet) && !(attacker.Weapon?.IsRanged ?? false))
            {
                return null;
            }

            if (!attacker.Actions.TrySpendAction())
            {
                return null;
            }

            var result = Attacks.ResolveAttack(attacker, target, _rng);
            Record(CombatEventKind.Attack, result.Explain(), attack: result);

            if (!target.IsConscious)
            {
                Record(CombatEventKind.Downed, $"{target.Name} is down");
            }

            EvaluateOutcome();
            return result;
        }

        public SpellCastResult TryCastSpell(Combatant caster, SpellDefinition spell, IReadOnlyList<Combatant> targets)
        {
            if (spell == null) throw new ArgumentNullException(nameof(spell));

            if (!IsActive(caster))
            {
                return new SpellCastResult(spell.Name, false, "caster cannot act");
            }

            // Check the action before spending the slot, so a failed cast never burns
            // a spell slot. Spend can upcast into a higher slot when the exact one is out.
            if (!caster.Actions.ActionAvailable)
            {
                return new SpellCastResult(spell.Name, false, "no action available");
            }

            var slotSpent = 0;
            if (!spell.IsCantrip)
            {
                slotSpent = caster.Sheet.SpellSlots.Spend(spell.Level);
                if (slotSpent == 0)
                {
                    return new SpellCastResult(spell.Name, false, "no spell slot available");
                }
            }

            caster.Actions.TrySpendAction();

            var result = new SpellCastResult(spell.Name, true) { SlotLevelSpent = slotSpent };

            foreach (var target in targets ?? Array.Empty<Combatant>())
            {
                ApplySpellToTarget(caster, spell, target, result);
            }

            Record(CombatEventKind.Spell, result.Explain());
            EvaluateOutcome();
            return result;
        }

        private void ApplySpellToTarget(Combatant caster, SpellDefinition spell, Combatant target, SpellCastResult result)
        {
            switch (spell.Resolution)
            {
                case SpellResolution.Healing:
                {
                    var amount = spell.Effect?.Roll(_rng) ?? 0;
                    if (spell.AddCastingModifierToEffect)
                    {
                        amount += caster.Sheet.Abilities.Modifier(spell.CastingAbility);
                    }

                    var healed = target.Sheet.Heal(amount);
                    result.TotalHealing += healed;
                    result.Effects.Add($"{target.Name} heals {healed}");
                    break;
                }

                case SpellResolution.SavingThrow:
                {
                    var dc = spell.SaveDifficultyClass(caster.Sheet);
                    var save = Checks.SavingThrow(target.Sheet, spell.SaveAbility, dc, _rng);
                    result.Outcomes.Add(save);

                    var damage = spell.Effect?.Roll(_rng) ?? 0;
                    if (save.Success)
                    {
                        damage = spell.HalfDamageOnSuccessfulSave ? damage / 2 : 0;
                    }

                    if (damage > 0)
                    {
                        target.Sheet.TakeDamage(damage);
                    }

                    result.TotalDamage += damage;
                    result.Effects.Add($"{save.Explain()} -> {damage} damage to {target.Name}");
                    break;
                }

                case SpellResolution.AttackRoll:
                {
                    var modifiers = new ModifierBreakdown()
                        .Add(spell.CastingAbility.ShortName(), caster.Sheet.Abilities.Modifier(spell.CastingAbility))
                        .Add("Proficiency", caster.Sheet.ProficiencyBonus);

                    var mode = Attacks.DetermineAttackMode(caster, target, isMelee: false);
                    var roll = Dice.RollD20(_rng, mode);
                    var total = roll.Natural + modifiers.Total;
                    var hit = roll.IsNatural20 || (!roll.IsNatural1 && total >= target.Sheet.ArmorClass);

                    var outcome = new CheckOutcome(
                        CheckKind.AttackRoll,
                        $"{caster.Name} casts {spell.Name} at {target.Name}",
                        roll,
                        modifiers,
                        target.Sheet.ArmorClass,
                        hit);

                    result.Outcomes.Add(outcome);

                    var damage = 0;
                    if (hit)
                    {
                        damage = spell.Effect?.Roll(_rng, roll.IsNatural20) ?? 0;
                        target.Sheet.TakeDamage(damage);
                    }

                    result.TotalDamage += damage;
                    result.Effects.Add(hit ? $"{outcome.Explain()} for {damage} damage" : outcome.Explain());
                    break;
                }

                default:
                    result.Effects.Add($"{spell.Name} affects {target.Name}");
                    break;
            }

            if (!target.IsConscious)
            {
                Record(CombatEventKind.Downed, $"{target.Name} is down");
            }
        }

        /// <summary>Ends the encounter with the party escaping, e.g. a dialogue-driven retreat.</summary>
        public void Flee()
        {
            Outcome = EncounterOutcome.PartyFled;
            Record(CombatEventKind.EncounterEnded, "The party flees");
        }

        public EncounterOutcome EvaluateOutcome()
        {
            if (IsOver)
            {
                return Outcome;
            }

            var partyStanding = _combatants.Any(c => c.Team == Team.Party && c.IsConscious);
            var enemiesStanding = _combatants.Any(c => c.Team == Team.Enemies && c.IsConscious);

            if (!partyStanding)
            {
                Outcome = EncounterOutcome.PartyDefeat;
                Record(CombatEventKind.EncounterEnded, "The party falls");
            }
            else if (!enemiesStanding)
            {
                Outcome = EncounterOutcome.PartyVictory;
                Record(CombatEventKind.EncounterEnded, "The party wins");
            }

            return Outcome;
        }

        private bool IsActive(Combatant combatant) =>
            Started && !IsOver && combatant != null && ReferenceEquals(combatant, Current) && combatant.CanAct;

        private void Record(CombatEventKind kind, string message, AttackResult attack = null, CheckOutcome check = null)
        {
            _log.Add(new CombatEvent(kind, message) { Attack = attack, Check = check });
        }
    }
}
