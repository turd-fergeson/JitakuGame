using Jitaku.Rules.Combat;
using Jitaku.Rules.Core;
using NUnit.Framework;

namespace Jitaku.Rules.Tests
{
    [TestFixture]
    public class GridPositionTests
    {
        [Test]
        public void DistanceUsesChebyshevSoDiagonalsCostFiveFeet()
        {
            var origin = new GridPosition(0, 0);

            Assert.That(origin.DistanceInCells(new GridPosition(3, 4)), Is.EqualTo(4));
            Assert.That(origin.DistanceInCells(new GridPosition(1, 1)), Is.EqualTo(1));
            Assert.That(origin.DistanceInFeet(new GridPosition(1, 1)), Is.EqualTo(5));
        }

        [Test]
        public void DiagonalNeighboursAreAdjacent()
        {
            var origin = new GridPosition(0, 0);

            Assert.That(origin.IsAdjacent(new GridPosition(1, 1)), Is.True);
            Assert.That(origin.IsAdjacent(new GridPosition(2, 0)), Is.False);
            Assert.That(origin.IsAdjacent(origin), Is.False);
        }

        [Test]
        public void ReachIsMeasuredInFeet()
        {
            var origin = new GridPosition(0, 0);

            Assert.That(origin.IsWithinReach(new GridPosition(1, 1), 5), Is.True);
            Assert.That(origin.IsWithinReach(new GridPosition(2, 0), 5), Is.False);
            Assert.That(origin.IsWithinReach(new GridPosition(2, 0), 10), Is.True);
        }

        [Test]
        public void EqualityAndHashingWork()
        {
            Assert.That(new GridPosition(2, 3), Is.EqualTo(new GridPosition(2, 3)));
            Assert.That(new GridPosition(2, 3) == new GridPosition(2, 3), Is.True);
            Assert.That(new GridPosition(2, 3) != new GridPosition(3, 2), Is.True);
            Assert.That(new GridPosition(2, 3).GetHashCode(), Is.EqualTo(new GridPosition(2, 3).GetHashCode()));
        }
    }

    [TestFixture]
    public class ActionEconomyTests
    {
        [Test]
        public void ReactionIsAvailableBeforeTheFirstTurn()
        {
            var economy = new ActionEconomy(30);

            Assert.That(economy.ReactionAvailable, Is.True);
        }

        [Test]
        public void EachResourceCanOnlyBeSpentOncePerRound()
        {
            var economy = new ActionEconomy(30);

            Assert.That(economy.TrySpendAction(), Is.True);
            Assert.That(economy.TrySpendAction(), Is.False);
            Assert.That(economy.TrySpendBonusAction(), Is.True);
            Assert.That(economy.TrySpendBonusAction(), Is.False);
            Assert.That(economy.TrySpendReaction(), Is.True);
            Assert.That(economy.TrySpendReaction(), Is.False);
        }

        [Test]
        public void MovementIsLimitedBySpeed()
        {
            var economy = new ActionEconomy(30);

            Assert.That(economy.TrySpendMovement(30), Is.True);
            Assert.That(economy.CanMove(5), Is.False);
            Assert.That(economy.TrySpendMovement(5), Is.False);
        }

        [Test]
        public void DashSpendsTheActionAndAddsSpeedAgain()
        {
            var economy = new ActionEconomy(30);
            economy.TrySpendMovement(10);

            Assert.That(economy.TryDash(), Is.True);
            Assert.That(economy.MovementRemainingFeet, Is.EqualTo(50));
            Assert.That(economy.MovementAllowanceFeet, Is.EqualTo(60));
            Assert.That(economy.TryDash(), Is.False, "no action left for a second dash");
        }

        [Test]
        public void ReactionDoesNotComeBackUntilTheNextTurn()
        {
            var economy = new ActionEconomy(30);
            economy.TrySpendReaction();

            economy.BeginRound();
            Assert.That(economy.ReactionAvailable, Is.False, "a new round alone does not refresh a spent reaction");

            economy.RefreshReaction();
            Assert.That(economy.ReactionAvailable, Is.True);
        }
    }

    [TestFixture]
    public class AttackTests
    {
        [Test]
        public void NaturalTwentyHitsAndDoublesTheDamageDice()
        {
            var attacker = TestCharacters.Party(TestCharacters.Thug("Bruiser"), 0, 0, TestCharacters.PlainClub());
            var target = TestCharacters.Enemy(TestCharacters.Thug(armorClass: 25), 1, 0);

            var result = Attacks.ResolveAttack(attacker, target, new ScriptedRandomSource(20, 3, 4));

            Assert.That(result.Hit, Is.True, "a nat 20 hits regardless of AC");
            Assert.That(result.Critical, Is.True);
            Assert.That(result.Damage, Is.EqualTo(7));
            Assert.That(target.Sheet.CurrentHitPoints, Is.EqualTo(4));
        }

        [Test]
        public void NaturalOneMissesRegardlessOfModifiers()
        {
            var attacker = TestCharacters.Party(TestCharacters.Thug("Bruiser"), 0, 0, TestCharacters.PlainClub());
            var target = TestCharacters.Enemy(TestCharacters.Thug(armorClass: 1), 1, 0);

            var result = Attacks.ResolveAttack(attacker, target, new ScriptedRandomSource(1));

            Assert.That(result.Hit, Is.False);
            Assert.That(result.Damage, Is.Zero);
            Assert.That(target.Sheet.CurrentHitPoints, Is.EqualTo(11));
        }

        [Test]
        public void AttackAddsAbilityModifierAndProficiency()
        {
            var attacker = TestCharacters.Party(TestCharacters.Thug("Bruiser"), 0, 0, TestCharacters.PlainClub());
            var target = TestCharacters.Enemy(TestCharacters.Thug(armorClass: 14), 1, 0);

            var result = Attacks.ResolveAttack(attacker, target, new ScriptedRandomSource(10, 2));

            Assert.That(result.Roll.Total, Is.EqualTo(14), "10 + STR 2 + proficiency 2");
            Assert.That(result.Hit, Is.True);
        }

        [Test]
        public void MeleeAttackAgainstAProneTargetHasAdvantage()
        {
            var attacker = TestCharacters.Party(TestCharacters.Thug("Bruiser"), 0, 0, TestCharacters.PlainClub());
            var target = TestCharacters.Enemy(TestCharacters.Thug(), 1, 0);
            target.Sheet.Conditions.Add(Condition.Prone);

            var result = Attacks.ResolveAttack(attacker, target, new ScriptedRandomSource(5, 18, 2));

            Assert.That(result.Roll.Roll.Mode, Is.EqualTo(RollMode.Advantage));
            Assert.That(result.Roll.Roll.Natural, Is.EqualTo(18));
            Assert.That(result.Hit, Is.True);
        }

        [Test]
        public void RangedAttackAgainstAProneTargetHasDisadvantage()
        {
            var attacker = TestCharacters.Party(TestCharacters.Thug("Archer"), 0, 0, TestCharacters.PlainBow());
            var target = TestCharacters.Enemy(TestCharacters.Thug(armorClass: 12), 5, 0);
            target.Sheet.Conditions.Add(Condition.Prone);

            var result = Attacks.ResolveAttack(attacker, target, new ScriptedRandomSource(18, 5));

            Assert.That(result.Roll.Roll.Mode, Is.EqualTo(RollMode.Disadvantage));
            Assert.That(result.Roll.Roll.Natural, Is.EqualTo(5));
            Assert.That(result.Hit, Is.False);
        }

        [Test]
        public void DodgingImposesDisadvantageOnAttackers()
        {
            var attacker = TestCharacters.Party(TestCharacters.Thug("Bruiser"), 0, 0, TestCharacters.PlainClub());
            var target = TestCharacters.Enemy(TestCharacters.Thug(), 1, 0);
            target.IsDodging = true;

            var result = Attacks.ResolveAttack(attacker, target, new ScriptedRandomSource(20, 3));

            Assert.That(result.Roll.Roll.Mode, Is.EqualTo(RollMode.Disadvantage));
            Assert.That(result.Roll.Roll.Natural, Is.EqualTo(3));
            Assert.That(result.Critical, Is.False, "the discarded 20 must not count as a crit");
        }

        [Test]
        public void BlindedAttackerAgainstProneTargetCancelsToNormal()
        {
            var attacker = TestCharacters.Party(TestCharacters.Thug("Bruiser"), 0, 0, TestCharacters.PlainClub());
            attacker.Sheet.Conditions.Add(Condition.Blinded);
            var target = TestCharacters.Enemy(TestCharacters.Thug(), 1, 0);
            target.Sheet.Conditions.Add(Condition.Prone);

            var rng = new ScriptedRandomSource(12, 2);
            var result = Attacks.ResolveAttack(attacker, target, rng);

            Assert.That(result.Roll.Roll.Mode, Is.EqualTo(RollMode.Normal));
            Assert.That(rng.Remaining, Is.Zero, "only one d20 should have been rolled");
        }

        [Test]
        public void MeleeHitOnAnUnconsciousTargetWithinFiveFeetIsCritical()
        {
            var attacker = TestCharacters.Party(TestCharacters.Thug("Bruiser"), 0, 0, TestCharacters.PlainClub());
            var target = TestCharacters.Enemy(TestCharacters.Thug(hitPoints: 20), 1, 0);
            target.Sheet.Conditions.Add(Condition.Unconscious);

            var result = Attacks.ResolveAttack(attacker, target, new ScriptedRandomSource(10, 12, 3, 4));

            Assert.That(result.Hit, Is.True);
            Assert.That(result.Critical, Is.True, "not a nat 20, but an automatic crit against an unconscious target");
            Assert.That(result.Damage, Is.EqualTo(7));
        }

        [Test]
        public void OpportunityAttackConsumesTheReaction()
        {
            var attacker = TestCharacters.Enemy(TestCharacters.Thug("Guard"), 0, 0, TestCharacters.PlainClub());
            var target = TestCharacters.Party(TestCharacters.Thug(), 1, 0);

            var first = Attacks.ResolveOpportunityAttack(attacker, target, new ScriptedRandomSource(1));
            var second = Attacks.ResolveOpportunityAttack(attacker, target, new ScriptedRandomSource(1));

            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Null, "the reaction is spent");
        }
    }
}
