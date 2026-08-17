using System;
using Jitaku.Rules.Core;
using NUnit.Framework;

namespace Jitaku.Rules.Tests
{
    [TestFixture]
    public class AbilityScoreTests
    {
        [TestCase(1, -5)]
        [TestCase(7, -2)]
        [TestCase(8, -1)]
        [TestCase(9, -1)]
        [TestCase(10, 0)]
        [TestCase(11, 0)]
        [TestCase(12, 1)]
        [TestCase(16, 3)]
        [TestCase(20, 5)]
        [TestCase(30, 10)]
        public void ModifierFloorsTowardNegativeInfinity(int score, int expected)
        {
            Assert.That(AbilityScores.ModifierForScore(score), Is.EqualTo(expected));
        }

        [Test]
        public void CloneIsIndependent()
        {
            var original = new AbilityScores(10, 10, 10, 10, 10, 10);
            var clone = original.Clone();

            clone.SetScore(Ability.Strength, 18);

            Assert.That(original.Score(Ability.Strength), Is.EqualTo(10));
            Assert.That(clone.Score(Ability.Strength), Is.EqualTo(18));
        }
    }

    [TestFixture]
    public class ProficiencyTests
    {
        [TestCase(1, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 3)]
        [TestCase(8, 3)]
        [TestCase(9, 4)]
        [TestCase(12, 4)]
        [TestCase(13, 5)]
        [TestCase(16, 5)]
        [TestCase(17, 6)]
        [TestCase(20, 6)]
        public void BonusFollowsSrdProgression(int level, int expected)
        {
            Assert.That(Proficiency.BonusForLevel(level), Is.EqualTo(expected));
        }

        [TestCase(0)]
        [TestCase(21)]
        public void RejectsLevelsOutsideOneToTwenty(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Proficiency.BonusForLevel(level));
        }
    }

    [TestFixture]
    public class RollModeTests
    {
        [Test]
        public void AdvantageAndDisadvantageCancelToNormal()
        {
            Assert.That(RollModes.Combine(true, true), Is.EqualTo(RollMode.Normal));
            Assert.That(RollModes.Combine(false, false), Is.EqualTo(RollMode.Normal));
            Assert.That(RollModes.Combine(true, false), Is.EqualTo(RollMode.Advantage));
            Assert.That(RollModes.Combine(false, true), Is.EqualTo(RollMode.Disadvantage));
        }

        [Test]
        public void CombiningTwoModesCancels()
        {
            Assert.That(RollModes.Combine(RollMode.Advantage, RollMode.Disadvantage), Is.EqualTo(RollMode.Normal));
            Assert.That(RollModes.Combine(RollMode.Advantage, RollMode.Normal), Is.EqualTo(RollMode.Advantage));
            Assert.That(RollModes.Combine(RollMode.Disadvantage, RollMode.Normal), Is.EqualTo(RollMode.Disadvantage));
        }
    }

    [TestFixture]
    public class DiceTests
    {
        [Test]
        public void AdvantageTakesTheHigherDie()
        {
            var roll = Dice.RollD20(new ScriptedRandomSource(7, 15), RollMode.Advantage);

            Assert.That(roll.Natural, Is.EqualTo(15));
            Assert.That(roll.Describe(), Does.Contain("adv(7,15)"));
        }

        [Test]
        public void DisadvantageTakesTheLowerDie()
        {
            var roll = Dice.RollD20(new ScriptedRandomSource(7, 15), RollMode.Disadvantage);

            Assert.That(roll.Natural, Is.EqualTo(7));
            Assert.That(roll.Describe(), Does.Contain("dis(7,15)"));
        }

        [Test]
        public void NormalRollUsesASingleDie()
        {
            var rng = new ScriptedRandomSource(11);
            var roll = Dice.RollD20(rng);

            Assert.That(roll.Natural, Is.EqualTo(11));
            Assert.That(roll.Second, Is.Null);
            Assert.That(rng.Remaining, Is.Zero);
        }

        [Test]
        public void NaturalTwentyAndOneAreDetected()
        {
            Assert.That(Dice.RollD20(new ScriptedRandomSource(20)).IsNatural20, Is.True);
            Assert.That(Dice.RollD20(new ScriptedRandomSource(1)).IsNatural1, Is.True);
        }

        [Test]
        public void ScriptedSourceThrowsWhenExhausted()
        {
            var rng = new ScriptedRandomSource(5);
            Dice.Roll(rng, 20);

            Assert.Throws<InvalidOperationException>(() => Dice.Roll(rng, 20));
        }

        [Test]
        public void ScriptedSourceRejectsOutOfRangeFaces()
        {
            var rng = new ScriptedRandomSource(25);

            Assert.Throws<InvalidOperationException>(() => Dice.Roll(rng, 20));
        }
    }

    [TestFixture]
    public class DiceExpressionTests
    {
        [Test]
        public void ParsesDiceAndFlatModifier()
        {
            var expression = DiceExpression.Parse("2d6+3");

            Assert.That(expression.DiceParts.Count, Is.EqualTo(1));
            Assert.That(expression.DiceParts[0].Count, Is.EqualTo(2));
            Assert.That(expression.DiceParts[0].Sides, Is.EqualTo(6));
            Assert.That(expression.FlatModifier, Is.EqualTo(3));
        }

        [Test]
        public void ParsesNegativeModifier()
        {
            Assert.That(DiceExpression.Parse("2d6-1").FlatModifier, Is.EqualTo(-1));
        }

        [Test]
        public void ParsesFlatValueWithNoDice()
        {
            var expression = DiceExpression.Parse("4");

            Assert.That(expression.DiceParts, Is.Empty);
            Assert.That(expression.Roll(new ScriptedRandomSource()), Is.EqualTo(4));
        }

        [Test]
        public void RollsSumOfDicePlusModifier()
        {
            var expression = DiceExpression.Parse("2d6+3");

            Assert.That(expression.Roll(new ScriptedRandomSource(4, 5)), Is.EqualTo(12));
        }

        [Test]
        public void CriticalDoublesDiceButNotTheFlatModifier()
        {
            var expression = DiceExpression.Parse("2d6+3");

            var damage = expression.Roll(new ScriptedRandomSource(4, 5, 1, 2), doubleDice: true);

            Assert.That(damage, Is.EqualTo(15));
        }

        [Test]
        public void NeverReturnsNegativeDamage()
        {
            Assert.That(DiceExpression.Parse("1d4-10").Roll(new ScriptedRandomSource(1)), Is.Zero);
        }

        [Test]
        public void AverageMatchesExpectedValue()
        {
            Assert.That(DiceExpression.Parse("2d6+3").Average(), Is.EqualTo(10));
            Assert.That(DiceExpression.Parse("1d8").Average(), Is.EqualTo(4));
        }

        [TestCase("banana")]
        [TestCase("")]
        [TestCase("2d")]
        public void RejectsMalformedExpressions(string text)
        {
            Assert.That(DiceExpression.TryParse(text, out _), Is.False);
        }
    }

    [TestFixture]
    public class SkillMappingTests
    {
        [Test]
        public void EverySkillHasAGoverningAbility()
        {
            foreach (var skill in Skills.All)
            {
                Assert.DoesNotThrow(() => Skills.AbilityFor(skill), $"{skill} has no governing ability");
            }
        }

        [Test]
        public void MapsSkillsToTheSrdAbilities()
        {
            Assert.That(Skills.AbilityFor(Skill.Athletics), Is.EqualTo(Ability.Strength));
            Assert.That(Skills.AbilityFor(Skill.Stealth), Is.EqualTo(Ability.Dexterity));
            Assert.That(Skills.AbilityFor(Skill.Arcana), Is.EqualTo(Ability.Intelligence));
            Assert.That(Skills.AbilityFor(Skill.Insight), Is.EqualTo(Ability.Wisdom));
            Assert.That(Skills.AbilityFor(Skill.Persuasion), Is.EqualTo(Ability.Charisma));
        }

        [Test]
        public void DisplayNamesAreSpaced()
        {
            Assert.That(Skills.DisplayName(Skill.AnimalHandling), Is.EqualTo("Animal Handling"));
            Assert.That(Skills.DisplayName(Skill.SleightOfHand), Is.EqualTo("Sleight of Hand"));
        }
    }
}
