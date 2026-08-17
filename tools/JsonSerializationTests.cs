using System.Text.Json;
using Jitaku.Rules.Combat;
using Jitaku.Rules.Core;
using Jitaku.Rules.Encounters;
using Jitaku.Rules.Saves;
using NUnit.Framework;

namespace Jitaku.Rules.Tests
{
    /// <summary>
    /// Proves the contract and save types really are serializable plain data.
    ///
    /// This file lives in tools/ rather than Assets/ on purpose: System.Text.Json is not
    /// available inside Unity, where Newtonsoft (com.unity.nuget.newtonsoft-json) does the
    /// same job. Unity only compiles Assets/, so it never sees this file.
    /// </summary>
    [TestFixture]
    public class JsonSerializationTests
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = false };

        [Test]
        public void EncounterRequestSurvivesAJsonRoundTrip()
        {
            var sheet = TestCharacters.Cleric();
            sheet.TakeDamage(6);
            sheet.SpellSlots.SpendExactly(1);

            var request = new EncounterRequest
            {
                EncounterId = "dockyard_ambush",
                ArenaId = "arena_dockyard",
                ReturnLocationId = "location_dockyard",
                OutcomeVariable = "quest.dockyard_fight",
                Formation = StartingFormation.PartyAmbushed,
                AllowFlee = false,
                RandomSeed = 12345
            };
            request.SurprisedNames.Add("Vex");
            request.Party.Add(new CombatantSpec
            {
                Character = CharacterSnapshot.FromSheet(sheet),
                WeaponName = "Mace",
                WeaponDamage = "1d6+1",
                WeaponAbility = nameof(Ability.Strength)
            });

            var json = JsonSerializer.Serialize(request, Options);
            var restored = JsonSerializer.Deserialize<EncounterRequest>(json, Options);

            Assert.That(restored.EncounterId, Is.EqualTo("dockyard_ambush"));
            Assert.That(restored.ArenaId, Is.EqualTo("arena_dockyard"));
            Assert.That(restored.Formation, Is.EqualTo(StartingFormation.PartyAmbushed));
            Assert.That(restored.AllowFlee, Is.False);
            Assert.That(restored.RandomSeed, Is.EqualTo(12345));
            Assert.That(restored.SurprisedSet(), Does.Contain("Vex"));
            Assert.That(
                restored.Party[0].Character.ToCanonicalString(),
                Is.EqualTo(CharacterSnapshot.FromSheet(sheet).ToCanonicalString()));
            Assert.That(restored.Party[0].ToWeapon().Name, Is.EqualTo("Mace"));
        }

        [Test]
        public void EncounterResultSurvivesAJsonRoundTrip()
        {
            var result = new EncounterResult
            {
                EncounterId = "dockyard_ambush",
                ReturnLocationId = "location_dockyard",
                Outcome = EncounterOutcome.PartyVictory,
                RoundsElapsed = 4,
                ExperienceAwarded = 150,
                OutcomeVariable = "quest.dockyard_fight"
            };
            result.PartyAfter.Add(CharacterSnapshot.FromSheet(TestCharacters.Cleric()));
            result.DefeatedEnemies.Add("Dock Thug");
            result.Loot.Add("item_bloodstained_ledger");

            var json = JsonSerializer.Serialize(result, Options);
            var restored = JsonSerializer.Deserialize<EncounterResult>(json, Options);

            Assert.That(restored.Outcome, Is.EqualTo(EncounterOutcome.PartyVictory));
            Assert.That(restored.OutcomeFlag, Is.EqualTo("won"));
            Assert.That(restored.RoundsElapsed, Is.EqualTo(4));
            Assert.That(restored.ExperienceAwarded, Is.EqualTo(150));
            Assert.That(restored.PartyAfter, Has.Count.EqualTo(1));
            Assert.That(restored.DefeatedEnemies, Does.Contain("Dock Thug"));
            Assert.That(restored.Loot, Does.Contain("item_bloodstained_ledger"));
        }

        [Test]
        public void SaveGameSurvivesAJsonRoundTrip()
        {
            var world = new WorldState();
            world.SetFlag("met_the_harbourmaster", true);
            world.SetNumber("reputation.dockers", -3);
            world.SetText("player.chosen_name", "The Auditor");
            world.SetQuest("quest.missing_ledger", QuestState.Active);
            world.MarkVisited("location_dockyard");

            var save = new SaveGame
            {
                SaveName = "Slice playtest",
                CurrentLocationId = "location_dockyard",
                World = world.ToSnapshot()
            };
            save.Party.Add(CharacterSnapshot.FromSheet(TestCharacters.Cleric()));

            var json = JsonSerializer.Serialize(save, Options);
            var restored = SaveMigrations.Migrate(JsonSerializer.Deserialize<SaveGame>(json, Options));

            Assert.That(restored.ToCanonicalString(), Is.EqualTo(save.ToCanonicalString()));

            var restoredWorld = WorldState.FromSnapshot(restored.World);
            Assert.That(restoredWorld.GetFlag("met_the_harbourmaster"), Is.True);
            Assert.That(restoredWorld.GetNumber("reputation.dockers"), Is.EqualTo(-3));
            Assert.That(restoredWorld.GetQuest("quest.missing_ledger"), Is.EqualTo(QuestState.Active));
        }

        [Test]
        public void RestoredPartyCanKeepPlayingAfterALoad()
        {
            var save = new SaveGame();
            save.Party.Add(CharacterSnapshot.FromSheet(TestCharacters.Cleric()));

            var json = JsonSerializer.Serialize(save, Options);
            var restored = JsonSerializer.Deserialize<SaveGame>(json, Options);
            var sheet = restored.Party[0].ToSheet();

            var outcome = Checks.SkillCheck(sheet, Skill.Persuasion, 15, new ScriptedRandomSource(14));

            Assert.That(outcome.Total, Is.EqualTo(17));
            Assert.That(Checks.PassiveScore(sheet, Skill.Insight), Is.EqualTo(17));
        }
    }
}
