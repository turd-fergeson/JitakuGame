using System.Collections.Generic;
using Jitaku.Rules.Core;
using NUnit.Framework;

namespace Jitaku.Rules.Tests
{
    [TestFixture]
    public class ChecksTests
    {
        [Test]
        public void SkillCheckAddsAbilityModifierAndProficiency()
        {
            var sheet = TestCharacters.Cleric();

            var outcome = Checks.SkillCheck(sheet, Skill.Persuasion, 15, new ScriptedRandomSource(14));

            Assert.That(outcome.Total, Is.EqualTo(17));
            Assert.That(outcome.Success, Is.True);
        }

        [Test]
        public void SkillCheckExplanationShowsTheFullArithmetic()
        {
            var sheet = TestCharacters.Cleric();

            var explanation = Checks.SkillCheck(sheet, Skill.Persuasion, 15, new ScriptedRandomSource(14)).Explain();

            Assert.That(explanation, Does.Contain("Persuasion"));
            Assert.That(explanation, Does.Contain("d20(14)"));
            Assert.That(explanation, Does.Contain("+1 CHA"));
            Assert.That(explanation, Does.Contain("+2 Proficiency"));
            Assert.That(explanation, Does.Contain("= 17"));
            Assert.That(explanation, Does.Contain("vs DC 15"));
            Assert.That(explanation, Does.Contain("success"));
        }

        [Test]
        public void ExpertiseDoublesTheProficiencyBonus()
        {
            var sheet = TestCharacters.Cleric();

            Assert.That(sheet.SkillModifier(Skill.Insight), Is.EqualTo(7));

            var explanation = Checks.SkillCheck(sheet, Skill.Insight, 10, new ScriptedRandomSource(5)).Explain();
            Assert.That(explanation, Does.Contain("+4 Expertise"));
        }

        [Test]
        public void NaturalTwentyDoesNotAutomaticallySucceedAnAbilityCheck()
        {
            var sheet = TestCharacters.Cleric();

            var outcome = Checks.SkillCheck(sheet, Skill.Persuasion, 40, new ScriptedRandomSource(20));

            Assert.That(outcome.IsNatural20, Is.True);
            Assert.That(outcome.Success, Is.False, "a nat 20 on an ability check is not an automatic success in 5e");
        }

        [Test]
        public void NaturalOneCanStillSucceedAnEasyCheck()
        {
            var sheet = TestCharacters.Cleric();

            var outcome = Checks.SkillCheck(sheet, Skill.Insight, 5, new ScriptedRandomSource(1));

            Assert.That(outcome.IsNatural1, Is.True);
            Assert.That(outcome.Total, Is.EqualTo(8));
            Assert.That(outcome.Success, Is.True);
        }

        [Test]
        public void ExtraModifiersAppearInTheBreakdown()
        {
            var sheet = TestCharacters.Cleric();
            var extra = new[] { new ModifierComponent("Guidance", 3) };

            var outcome = Checks.SkillCheck(sheet, Skill.Persuasion, 15, new ScriptedRandomSource(10), extraModifiers: extra);

            Assert.That(outcome.Total, Is.EqualTo(16));
            Assert.That(outcome.Explain(), Does.Contain("+3 Guidance"));
        }

        [Test]
        public void SavingThrowUsesProficiencyOnlyForProficientAbilities()
        {
            var sheet = TestCharacters.Cleric();

            var wisdom = Checks.SavingThrow(sheet, Ability.Wisdom, 12, new ScriptedRandomSource(10));
            var strength = Checks.SavingThrow(sheet, Ability.Strength, 12, new ScriptedRandomSource(10));

            Assert.That(wisdom.Total, Is.EqualTo(15));
            Assert.That(strength.Total, Is.EqualTo(10));
        }

        [Test]
        public void PassiveScoreIsTenPlusModifier()
        {
            var sheet = TestCharacters.Cleric();

            Assert.That(Checks.PassiveScore(sheet, Skill.Insight), Is.EqualTo(17));
            Assert.That(Checks.PassiveScore(sheet, Skill.Persuasion), Is.EqualTo(13));
        }

        [Test]
        public void PassiveScoreShiftsByFiveForAdvantageAndDisadvantage()
        {
            var sheet = TestCharacters.Cleric();

            Assert.That(Checks.PassiveScore(sheet, Skill.Insight, RollMode.Advantage), Is.EqualTo(22));
            Assert.That(Checks.PassiveScore(sheet, Skill.Insight, RollMode.Disadvantage), Is.EqualTo(12));
        }

        [Test]
        public void PassiveBeatsComparesAgainstTheDifficultyClass()
        {
            var sheet = TestCharacters.Cleric();

            Assert.That(Checks.PassiveBeats(sheet, Skill.Insight, 17), Is.True);
            Assert.That(Checks.PassiveBeats(sheet, Skill.Insight, 18), Is.False);
        }

        [Test]
        public void InspirationRerollsOnceAndIsConsumed()
        {
            var sheet = TestCharacters.Cleric();
            sheet.HasInspiration = true;
            var rng = new ScriptedRandomSource(5, 18);

            var first = Checks.SkillCheck(sheet, Skill.Persuasion, 15, rng);
            Assert.That(first.Success, Is.False);

            var second = Checks.RerollWithInspiration(sheet, first, rng);

            Assert.That(second.Total, Is.EqualTo(21));
            Assert.That(second.Success, Is.True);
            Assert.That(sheet.HasInspiration, Is.False);
        }

        [Test]
        public void RerollWithoutInspirationReturnsTheOriginalOutcome()
        {
            var sheet = TestCharacters.Cleric();
            sheet.HasInspiration = false;
            var rng = new ScriptedRandomSource(5);

            var first = Checks.SkillCheck(sheet, Skill.Persuasion, 15, rng);
            var second = Checks.RerollWithInspiration(sheet, first, rng);

            Assert.That(second, Is.SameAs(first));
            Assert.That(rng.Remaining, Is.Zero);
        }

        [Test]
        public void AdvantageOnASkillCheckRollsTwiceAndKeepsTheBest()
        {
            var sheet = TestCharacters.Cleric();

            var outcome = Checks.SkillCheck(sheet, Skill.Persuasion, 15, new ScriptedRandomSource(4, 19), RollMode.Advantage);

            Assert.That(outcome.Total, Is.EqualTo(22));
            Assert.That(outcome.Success, Is.True);
        }
    }
}
