using System;
using Jitaku.Rules.Core;
using Jitaku.Rules.Saves;
using NUnit.Framework;

namespace Jitaku.Rules.Tests
{
    [TestFixture]
    public class CharacterSnapshotTests
    {
        [Test]
        public void RoundTripPreservesEverySheetField()
        {
            var original = TestCharacters.Cleric();
            original.TakeDamage(9);
            original.TemporaryHitPoints = 4;
            original.HasInspiration = true;
            original.SpellSlots.SpendExactly(2);
            original.Conditions.Add(Condition.Frightened);

            var restored = CharacterSnapshot.FromSheet(original).ToSheet();

            Assert.That(
                CharacterSnapshot.FromSheet(restored).ToCanonicalString(),
                Is.EqualTo(CharacterSnapshot.FromSheet(original).ToCanonicalString()));
        }

        [Test]
        public void RoundTripPreservesIdentityAndProficiencies()
        {
            var original = TestCharacters.Cleric();

            var restored = CharacterSnapshot.FromSheet(original).ToSheet();

            Assert.That(restored.Id, Is.EqualTo(original.Id));
            Assert.That(restored.SkillProficiency(Skill.Insight), Is.EqualTo(ProficiencyTier.Expertise));
            Assert.That(restored.SkillProficiency(Skill.Persuasion), Is.EqualTo(ProficiencyTier.Proficient));
            Assert.That(restored.SkillProficiency(Skill.Stealth), Is.EqualTo(ProficiencyTier.None));
            Assert.That(restored.IsProficientInSave(Ability.Wisdom), Is.True);
            Assert.That(restored.IsProficientInSave(Ability.Strength), Is.False);
        }

        [Test]
        public void RestoredSheetComputesTheSameDerivedNumbers()
        {
            var original = TestCharacters.Cleric();

            var restored = CharacterSnapshot.FromSheet(original).ToSheet();

            Assert.That(restored.ProficiencyBonus, Is.EqualTo(original.ProficiencyBonus));
            Assert.That(restored.SkillModifier(Skill.Insight), Is.EqualTo(original.SkillModifier(Skill.Insight)));
            Assert.That(Checks.PassiveScore(restored, Skill.Insight), Is.EqualTo(17));
        }

        [Test]
        public void SnapshotDetectsStateDriftAcrossACombatTransition()
        {
            var before = CharacterSnapshot.FromSheet(TestCharacters.Cleric());

            var afterSheet = TestCharacters.Cleric();
            afterSheet.TakeDamage(5);
            var after = CharacterSnapshot.FromSheet(afterSheet);

            Assert.That(after.ToCanonicalString(), Is.Not.EqualTo(before.ToCanonicalString()));
        }
    }

    [TestFixture]
    public class WorldStateTests
    {
        [Test]
        public void FlagsNumbersTextAndQuestsRoundTrip()
        {
            var state = new WorldState();
            state.SetFlag("met_the_harbourmaster", true);
            state.SetNumber("reputation.dockers", -3);
            state.SetText("player.chosen_name", "The Auditor");
            state.SetQuest("quest.missing_ledger", QuestState.Active);
            state.MarkVisited("location_dockyard");

            var restored = WorldState.FromSnapshot(state.ToSnapshot());

            Assert.That(restored.GetFlag("met_the_harbourmaster"), Is.True);
            Assert.That(restored.GetNumber("reputation.dockers"), Is.EqualTo(-3));
            Assert.That(restored.GetText("player.chosen_name"), Is.EqualTo("The Auditor"));
            Assert.That(restored.GetQuest("quest.missing_ledger"), Is.EqualTo(QuestState.Active));
            Assert.That(restored.HasVisited("location_dockyard"), Is.True);
        }

        [Test]
        public void ObjectStateIsKeyedByGuidSoRenamesCannotBreakSaves()
        {
            var chestId = Guid.NewGuid();
            var otherId = Guid.NewGuid();
            var state = new WorldState();
            state.MarkObjectConsumed(chestId);

            var restored = WorldState.FromSnapshot(state.ToSnapshot());

            Assert.That(restored.IsObjectConsumed(chestId), Is.True);
            Assert.That(restored.IsObjectConsumed(otherId), Is.False);
        }

        [Test]
        public void KeysAreCaseInsensitiveToSurviveArticyRenames()
        {
            var state = new WorldState();
            state.SetFlag("Met_The_Harbourmaster", true);

            Assert.That(state.GetFlag("met_the_harbourmaster"), Is.True);
        }

        [Test]
        public void UnsetKeysReturnTheFallback()
        {
            var state = new WorldState();

            Assert.That(state.GetFlag("nope"), Is.False);
            Assert.That(state.GetNumber("nope", 7), Is.EqualTo(7));
            Assert.That(state.GetText("nope", "default"), Is.EqualTo("default"));
            Assert.That(state.GetQuest("nope"), Is.EqualTo(QuestState.Unknown));
        }

        [Test]
        public void AddToNumberAccumulates()
        {
            var state = new WorldState();

            Assert.That(state.AddToNumber("reputation.dockers", 2), Is.EqualTo(2));
            Assert.That(state.AddToNumber("reputation.dockers", -5), Is.EqualTo(-3));
        }

        [Test]
        public void BlankKeysAreRejected()
        {
            var state = new WorldState();

            Assert.Throws<ArgumentException>(() => state.SetFlag("   ", true));
        }
    }

    [TestFixture]
    public class SaveGameTests
    {
        [Test]
        public void MigrateStampsTheCurrentSchemaVersion()
        {
            var save = new SaveGame { SchemaVersion = 0 };

            var migrated = SaveMigrations.Migrate(save);

            Assert.That(migrated.SchemaVersion, Is.EqualTo(SaveGame.CurrentSchemaVersion));
        }

        [Test]
        public void SaveFromANewerBuildIsRejectedRatherThanSilentlyLoaded()
        {
            var save = new SaveGame { SchemaVersion = SaveGame.CurrentSchemaVersion + 1 };

            Assert.Throws<NotSupportedException>(() => SaveMigrations.Migrate(save));
        }

        [Test]
        public void CanonicalStringCapturesPartyAndWorld()
        {
            var world = new WorldState();
            world.SetFlag("met_the_harbourmaster", true);

            var save = new SaveGame
            {
                CurrentLocationId = "location_dockyard",
                World = world.ToSnapshot()
            };
            save.Party.Add(CharacterSnapshot.FromSheet(TestCharacters.Cleric()));

            var canonical = save.ToCanonicalString();

            Assert.That(canonical, Does.Contain("location_dockyard"));
            Assert.That(canonical, Does.Contain("Vex"));
            Assert.That(canonical, Does.Contain("met_the_harbourmaster=true"));
        }
    }
}
