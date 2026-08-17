using System;
using Jitaku.Rules.Core;

namespace Jitaku.Rules.Combat
{
    public sealed class AttackResult
    {
        public AttackResult(CheckOutcome roll, bool hit, bool critical, int damage, string weaponName)
        {
            Roll = roll;
            Hit = hit;
            Critical = critical;
            Damage = damage;
            WeaponName = weaponName;
        }

        public CheckOutcome Roll { get; }
        public bool Hit { get; }
        public bool Critical { get; }
        public int Damage { get; }
        public string WeaponName { get; }

        public string Explain()
        {
            var text = Roll.Explain();
            return Hit ? $"{text} for {Damage} damage" : text;
        }

        public override string ToString() => Explain();
    }

    public static class Attacks
    {
        /// <summary>
        /// Determines advantage or disadvantage on an attack from the conditions
        /// affecting attacker and target. Multiple sources of each cancel to normal.
        /// </summary>
        public static RollMode DetermineAttackMode(Combatant attacker, Combatant target, bool isMelee)
        {
            var attackerConditions = attacker.Sheet.Conditions;
            var targetConditions = target.Sheet.Conditions;

            var advantage =
                targetConditions.HasAny(
                    Condition.Blinded,
                    Condition.Paralyzed,
                    Condition.Restrained,
                    Condition.Stunned,
                    Condition.Unconscious)
                || (isMelee && targetConditions.Has(Condition.Prone));

            var disadvantage =
                attackerConditions.HasAny(
                    Condition.Blinded,
                    Condition.Frightened,
                    Condition.Poisoned)
                || targetConditions.Has(Condition.Invisible)
                || (!isMelee && targetConditions.Has(Condition.Prone))
                || (attackerConditions.Has(Condition.Prone) && !isMelee)
                || target.IsDodging;

            return RollModes.Combine(advantage, disadvantage);
        }

        public static AttackResult ResolveAttack(
            Combatant attacker,
            Combatant target,
            IRandomSource rng,
            RollMode extraMode = RollMode.Normal)
        {
            if (attacker == null) throw new ArgumentNullException(nameof(attacker));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (attacker.Weapon == null) throw new InvalidOperationException($"{attacker.Name} has no weapon profile.");

            var weapon = attacker.Weapon;
            var isMelee = !weapon.IsRanged;
            var abilityModifier = attacker.Sheet.Abilities.Modifier(weapon.AttackAbility);

            var modifiers = new ModifierBreakdown()
                .Add(weapon.AttackAbility.ShortName(), abilityModifier);

            if (weapon.Proficient)
            {
                modifiers.Add("Proficiency", attacker.Sheet.ProficiencyBonus);
            }

            var mode = RollModes.Combine(DetermineAttackMode(attacker, target, isMelee), extraMode);
            var roll = Dice.RollD20(rng, mode);
            var total = roll.Natural + modifiers.Total;

            // Natural 20 always hits and always crits; natural 1 always misses.
            // Unlike ability checks, attack rolls do have these automatic outcomes.
            var hit = roll.IsNatural20 || (!roll.IsNatural1 && total >= target.Sheet.ArmorClass);
            var critical = roll.IsNatural20;

            // A melee hit against an unconscious creature within 5 feet is a critical hit.
            if (hit && isMelee && target.Sheet.Conditions.Has(Condition.Unconscious)
                && attacker.Position.DistanceInFeet(target.Position) <= GridPosition.FeetPerCell)
            {
                critical = true;
            }

            var outcome = new CheckOutcome(
                CheckKind.AttackRoll,
                $"{attacker.Name} attacks {target.Name} with {weapon.Name}",
                roll,
                modifiers,
                target.Sheet.ArmorClass,
                hit);

            var damage = 0;
            if (hit)
            {
                damage = weapon.Damage.Roll(rng, critical);
                if (weapon.AddAbilityModifierToDamage)
                {
                    damage = Math.Max(0, damage + abilityModifier);
                }

                target.Sheet.TakeDamage(damage);
            }

            return new AttackResult(outcome, hit, critical, damage, weapon.Name);
        }

        /// <summary>
        /// An opportunity attack is a single melee attack that consumes the attacker's reaction.
        /// Returns null when the reaction was unavailable.
        /// </summary>
        public static AttackResult ResolveOpportunityAttack(Combatant attacker, Combatant target, IRandomSource rng)
        {
            if (!attacker.CanAct || !attacker.Actions.TrySpendReaction())
            {
                return null;
            }

            return ResolveAttack(attacker, target, rng);
        }
    }
}
