using Jitaku.Rules.Core;
using NUnit.Framework;

namespace Jitaku.Rules.Tests
{
    [TestFixture]
    public class CharacterSheetTests
    {
        [Test]
        public void TemporaryHitPointsAbsorbDamageFirst()
        {
            var sheet = TestCharacters.Cleric();
            sheet.TemporaryHitPoints = 5;

            var lost = sheet.TakeDamage(8);

            Assert.That(sheet.TemporaryHitPoints, Is.Zero);
            Assert.That(sheet.CurrentHitPoints, Is.EqualTo(21));
            Assert.That(lost, Is.EqualTo(3));
        }

        [Test]
        public void TemporaryHitPointsCanAbsorbEverything()
        {
            var sheet = TestCharacters.Cleric();
            sheet.TemporaryHitPoints = 10;

            var lost = sheet.TakeDamage(4);

            Assert.That(sheet.TemporaryHitPoints, Is.EqualTo(6));
            Assert.That(sheet.CurrentHitPoints, Is.EqualTo(24));
            Assert.That(lost, Is.Zero);
        }

        [Test]
        public void DroppingToZeroHitPointsAppliesUnconscious()
        {
            var sheet = TestCharacters.Cleric();

            sheet.TakeDamage(100);

            Assert.That(sheet.CurrentHitPoints, Is.Zero, "hit points floor at zero rather than going negative");
            Assert.That(sheet.IsAlive, Is.False);
            Assert.That(sheet.Conditions.Has(Condition.Unconscious), Is.True);
            Assert.That(sheet.Conditions.IsIncapacitated, Is.True);
        }

        [Test]
        public void HealingFromZeroClearsUnconscious()
        {
            var sheet = TestCharacters.Cleric();
            sheet.TakeDamage(100);

            var healed = sheet.Heal(6);

            Assert.That(healed, Is.EqualTo(6));
            Assert.That(sheet.CurrentHitPoints, Is.EqualTo(6));
            Assert.That(sheet.Conditions.Has(Condition.Unconscious), Is.False);
        }

        [Test]
        public void HealingCannotExceedMaximum()
        {
            var sheet = TestCharacters.Cleric();
            sheet.CurrentHitPoints = 20;

            Assert.That(sheet.Heal(50), Is.EqualTo(4));
            Assert.That(sheet.CurrentHitPoints, Is.EqualTo(24));
        }

        [Test]
        public void LongRestRestoresHitPointsAndSpellSlots()
        {
            var sheet = TestCharacters.Cleric();
            sheet.TakeDamage(20);
            sheet.SpellSlots.SpendExactly(1);
            sheet.SpellSlots.SpendExactly(1);

            sheet.LongRest();

            Assert.That(sheet.CurrentHitPoints, Is.EqualTo(24));
            Assert.That(sheet.SpellSlots.Available(1), Is.EqualTo(4));
        }

        [Test]
        public void CloneIsFullyIndependent()
        {
            var sheet = TestCharacters.Cleric();
            var clone = sheet.Clone();

            clone.TakeDamage(10);
            clone.Conditions.Add(Condition.Poisoned);
            clone.SpellSlots.SpendExactly(1);

            Assert.That(sheet.CurrentHitPoints, Is.EqualTo(24));
            Assert.That(sheet.Conditions.Has(Condition.Poisoned), Is.False);
            Assert.That(sheet.SpellSlots.Available(1), Is.EqualTo(4));
            Assert.That(clone.Id, Is.EqualTo(sheet.Id), "a clone represents the same character");
        }

        [Test]
        public void SkillModifierUsesTheGoverningAbility()
        {
            var sheet = TestCharacters.Cleric();

            Assert.That(sheet.SkillModifier(Skill.Persuasion), Is.EqualTo(3));
            Assert.That(sheet.SkillModifier(Skill.Stealth), Is.EqualTo(1));
        }
    }

    [TestFixture]
    public class ConditionSetTests
    {
        [Test]
        public void IncapacitatingConditionsImplyIncapacitated()
        {
            foreach (var condition in new[] { Condition.Paralyzed, Condition.Petrified, Condition.Stunned, Condition.Unconscious })
            {
                var set = new ConditionSet();
                set.Add(condition);

                Assert.That(set.IsIncapacitated, Is.True, $"{condition} should imply incapacitated");
            }
        }

        [Test]
        public void GrappledAndRestrainedPreventMovement()
        {
            var grappled = new ConditionSet();
            grappled.Add(Condition.Grappled);

            Assert.That(grappled.CannotMove, Is.True);
            Assert.That(grappled.IsIncapacitated, Is.False, "a grappled creature can still act");
        }

        [Test]
        public void PoisonedDoesNotPreventActingOrMoving()
        {
            var set = new ConditionSet();
            set.Add(Condition.Poisoned);

            Assert.That(set.IsIncapacitated, Is.False);
            Assert.That(set.CannotMove, Is.False);
        }
    }

    [TestFixture]
    public class SpellSlotTests
    {
        [Test]
        public void FreshSlotsStartFull()
        {
            var slots = SpellSlots.FromMaximums(4, 2);

            Assert.That(slots.Available(1), Is.EqualTo(4));
            Assert.That(slots.Available(2), Is.EqualTo(2));
            Assert.That(slots.HighestAvailableLevel, Is.EqualTo(2));
        }

        [Test]
        public void SpendUpcastsWhenTheExactLevelIsExhausted()
        {
            var slots = SpellSlots.FromMaximums(1, 1);
            Assert.That(slots.Spend(1), Is.EqualTo(1));

            var upcast = slots.Spend(1);

            Assert.That(upcast, Is.EqualTo(2), "with no level 1 slots left it should burn a level 2 slot");
            Assert.That(slots.HasAny, Is.False);
        }

        [Test]
        public void SpendReturnsZeroWhenNothingIsAvailable()
        {
            var slots = SpellSlots.FromMaximums(0);

            Assert.That(slots.Spend(1), Is.Zero);
        }

        [Test]
        public void SpendExactlyDoesNotUpcast()
        {
            var slots = SpellSlots.FromMaximums(0, 1);

            Assert.That(slots.SpendExactly(1), Is.False);
            Assert.That(slots.Available(2), Is.EqualTo(1));
        }

        [Test]
        public void SnapshotRoundTripPreservesSlots()
        {
            var slots = SpellSlots.FromMaximums(4, 3, 2);
            slots.SpendExactly(2);

            var restored = SpellSlots.None();
            restored.RestoreFromSnapshot(slots.SnapshotMaximum(), slots.SnapshotCurrent());

            Assert.That(restored.Available(1), Is.EqualTo(4));
            Assert.That(restored.Available(2), Is.EqualTo(2));
            Assert.That(restored.Maximum(2), Is.EqualTo(3));
        }
    }
}
