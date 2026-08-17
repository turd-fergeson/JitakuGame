using System;
using Jitaku.Rules.Core;

namespace Jitaku.Rules.Combat
{
    public enum Team
    {
        Party,
        Enemies,
        Neutral
    }

    public sealed class WeaponProfile
    {
        public WeaponProfile(string name, Ability attackAbility, string damageExpression, int reachFeet = 5, bool isRanged = false)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Weapon needs a name.", nameof(name));

            Name = name;
            AttackAbility = attackAbility;
            Damage = DiceExpression.Parse(damageExpression);
            ReachFeet = reachFeet;
            IsRanged = isRanged;
        }

        public string Name { get; }
        public Ability AttackAbility { get; }
        public DiceExpression Damage { get; }
        public int ReachFeet { get; }
        public bool IsRanged { get; }
        public bool Proficient { get; set; } = true;

        /// <summary>Adds the attacker's ability modifier to damage, as weapon attacks do.</summary>
        public bool AddAbilityModifierToDamage { get; set; } = true;

        public override string ToString() => $"{Name} ({Damage})";
    }

    public sealed class Combatant
    {
        public Combatant(CharacterSheet sheet, Team team, GridPosition position)
        {
            Sheet = sheet ?? throw new ArgumentNullException(nameof(sheet));
            Team = team;
            Position = position;
            Actions = new ActionEconomy(sheet.SpeedFeet);
        }

        public CharacterSheet Sheet { get; }
        public Team Team { get; }
        public GridPosition Position { get; set; }
        public ActionEconomy Actions { get; }
        public WeaponProfile Weapon { get; set; }

        public int Initiative { get; set; }
        public int InitiativeTiebreak { get; set; }

        /// <summary>
        /// Set by the Dodge action, cleared at the start of the creature's next turn.
        /// Modelled separately from ConditionSet because Dodging is not an SRD condition.
        /// </summary>
        public bool IsDodging { get; set; }

        public string Name => Sheet.Name;
        public bool IsConscious => Sheet.IsAlive && !Sheet.Conditions.Has(Condition.Unconscious);
        public bool CanAct => IsConscious && !Sheet.Conditions.IsIncapacitated;

        public bool IsHostileTo(Combatant other)
        {
            if (other == null) return false;
            if (Team == Team.Neutral || other.Team == Team.Neutral) return false;
            return Team != other.Team;
        }

        public int ReachFeet => Weapon?.ReachFeet ?? GridPosition.FeetPerCell;

        public void BeginTurn()
        {
            Actions.BeginRound();
            Actions.RefreshReaction();
            IsDodging = false;

            if (Sheet.Conditions.CannotMove)
            {
                Actions.ForfeitMovement();
            }

            if (!CanAct)
            {
                Actions.ForfeitAllActions();
            }
        }

        public override string ToString() =>
            $"{Name} [{Team}] {Position} {Sheet.CurrentHitPoints}/{Sheet.MaxHitPoints}hp";
    }
}
