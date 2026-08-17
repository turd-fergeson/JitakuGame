using System.Collections.Generic;
using System.Linq;
using Jitaku.Rules.Combat;
using Jitaku.Rules.Core;
using Jitaku.Rules.Encounters;
using Jitaku.Rules.Saves;
using NUnit.Framework;

namespace Jitaku.Rules.Tests
{
    [TestFixture]
    public class EncounterFlowTests
    {
        [Test]
        public void InitiativeOrdersByRollDescending()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(), 1, 0);
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1));

            encounter.Start();

            Assert.That(encounter.TurnOrder.First(), Is.SameAs(party));
            Assert.That(party.Initiative, Is.EqualTo(21), "20 + DEX 1");
            Assert.That(enemy.Initiative, Is.EqualTo(1));
            Assert.That(encounter.Current, Is.SameAs(party));
            Assert.That(encounter.Round, Is.EqualTo(1));
        }

        [Test]
        public void EndingTheLastTurnStartsANewRound()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(), 1, 0);
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1));
            encounter.Start();

            encounter.EndTurn();
            Assert.That(encounter.Current, Is.SameAs(enemy));

            encounter.EndTurn();

            Assert.That(encounter.Round, Is.EqualTo(2));
            Assert.That(encounter.Current, Is.SameAs(party));
        }

        [Test]
        public void LeavingAnEnemysReachProvokesAnOpportunityAttack()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug("Guard"), 1, 0, TestCharacters.PlainClub());
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1, 1));
            encounter.Start();

            var moved = encounter.TryMove(party, new[] { new GridPosition(0, 1), new GridPosition(0, 2) });

            Assert.That(moved, Is.True);
            Assert.That(party.Position, Is.EqualTo(new GridPosition(0, 2)));
            Assert.That(encounter.Log.Any(e => e.Kind == CombatEventKind.OpportunityAttack), Is.True);
            Assert.That(enemy.Actions.ReactionAvailable, Is.False);
        }

        [Test]
        public void StayingInsideReachDoesNotProvoke()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug("Guard"), 1, 0, TestCharacters.PlainClub());
            var rng = new ScriptedRandomSource(20, 1);
            var encounter = new Encounter(new[] { party, enemy }, rng);
            encounter.Start();

            encounter.TryMove(party, new[] { new GridPosition(0, 1) });

            Assert.That(encounter.Log.Any(e => e.Kind == CombatEventKind.OpportunityAttack), Is.False);
            Assert.That(enemy.Actions.ReactionAvailable, Is.True);
            Assert.That(rng.Remaining, Is.Zero, "no extra dice should have been rolled");
        }

        [Test]
        public void MovementIsRefusedWhenItExceedsSpeed()
        {
            var sheet = TestCharacters.Cleric();
            sheet.SpeedFeet = 5;
            var party = TestCharacters.Party(sheet, 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(), 9, 9);
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1));
            encounter.Start();

            var moved = encounter.TryMove(party, new[] { new GridPosition(0, 1), new GridPosition(0, 2) });

            Assert.That(moved, Is.False);
            Assert.That(party.Position, Is.EqualTo(new GridPosition(0, 0)));
        }

        [Test]
        public void DefeatingAllEnemiesEndsTheEncounterInVictory()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0, TestCharacters.PlainClub());
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(hitPoints: 1), 1, 0);
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1, 15, 3));
            encounter.Start();

            var attack = encounter.TryAttack(party, enemy);

            Assert.That(attack.Hit, Is.True);
            Assert.That(enemy.IsConscious, Is.False);
            Assert.That(encounter.Outcome, Is.EqualTo(EncounterOutcome.PartyVictory));
            Assert.That(encounter.IsOver, Is.True);
        }

        [Test]
        public void FleeingEndsTheEncounter()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(), 1, 0);
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1));
            encounter.Start();

            encounter.Flee();

            Assert.That(encounter.Outcome, Is.EqualTo(EncounterOutcome.PartyFled));
        }

        [Test]
        public void DodgeSpendsTheActionAndSetsTheFlag()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(), 5, 5);
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1));
            encounter.Start();

            Assert.That(encounter.TryDodge(party), Is.True);
            Assert.That(party.IsDodging, Is.True);
            Assert.That(encounter.TryDodge(party), Is.False, "no action left");
        }

        [Test]
        public void OnlyTheActiveCombatantMayAct()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0, TestCharacters.PlainClub());
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(), 1, 0, TestCharacters.PlainClub());
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1));
            encounter.Start();

            Assert.That(encounter.TryAttack(enemy, party), Is.Null, "it is not the enemy's turn");
        }

        [Test]
        public void EveryCombatantIncapacitatedEndsRatherThanLoopingForever()
        {
            var partySheet = TestCharacters.Cleric();
            partySheet.Conditions.Add(Condition.Stunned);
            var enemySheet = TestCharacters.Thug();
            enemySheet.Conditions.Add(Condition.Stunned);

            var encounter = new Encounter(
                new[] { TestCharacters.Party(partySheet, 0, 0), TestCharacters.Enemy(enemySheet, 1, 0) },
                new ScriptedRandomSource(20, 1));

            encounter.Start();

            Assert.That(encounter.IsOver, Is.True);
            Assert.That(encounter.Log.Any(e => e.Message.Contains("Stalemate")), Is.True);
        }
    }

    [TestFixture]
    public class EncounterSpellTests
    {
        [Test]
        public void CantripDealsDamageOnAFailedSaveWithoutSpendingASlot()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(), 1, 0);
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1, 5, 6));
            encounter.Start();

            var result = encounter.TryCastSpell(party, SliceSpells.SacredFlame(), new[] { enemy });

            Assert.That(result.Cast, Is.True);
            Assert.That(result.SlotLevelSpent, Is.Zero, "cantrips never consume a slot");
            Assert.That(result.TotalDamage, Is.EqualTo(6));
            Assert.That(enemy.Sheet.CurrentHitPoints, Is.EqualTo(5));
            Assert.That(party.Sheet.SpellSlots.Available(1), Is.EqualTo(4));
        }

        [Test]
        public void LeveledSpellConsumesASlot()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(hitPoints: 30), 1, 0);
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1, 15, 3, 3, 3, 3));
            encounter.Start();

            var result = encounter.TryCastSpell(party, SliceSpells.GuidingBolt(), new[] { enemy });

            Assert.That(result.Cast, Is.True);
            Assert.That(result.SlotLevelSpent, Is.EqualTo(1));
            Assert.That(result.TotalDamage, Is.EqualTo(12));
            Assert.That(party.Sheet.SpellSlots.Available(1), Is.EqualTo(3));
        }

        [Test]
        public void FailedCastDoesNotBurnASpellSlot()
        {
            var party = TestCharacters.Party(TestCharacters.Cleric(), 0, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(), 1, 0);
            var encounter = new Encounter(new[] { party, enemy }, new ScriptedRandomSource(20, 1));
            encounter.Start();
            encounter.TryDodge(party);

            var result = encounter.TryCastSpell(party, SliceSpells.GuidingBolt(), new[] { enemy });

            Assert.That(result.Cast, Is.False);
            Assert.That(result.FailureReason, Is.EqualTo("no action available"));
            Assert.That(party.Sheet.SpellSlots.Available(1), Is.EqualTo(4), "a refused cast must not cost a slot");
        }

        [Test]
        public void HealingSpellAddsTheCastingModifier()
        {
            var woundedSheet = TestCharacters.Cleric();
            woundedSheet.TakeDamage(20);
            var party = TestCharacters.Party(woundedSheet, 0, 0);
            var ally = TestCharacters.Party(TestCharacters.Cleric(), 1, 0);
            var enemy = TestCharacters.Enemy(TestCharacters.Thug(), 8, 8);

            var encounter = new Encounter(new[] { party, ally, enemy }, new ScriptedRandomSource(20, 10, 1, 4, 5));
            encounter.Start();

            var result = encounter.TryCastSpell(party, SliceSpells.CureWounds(), new[] { party });

            Assert.That(result.TotalHealing, Is.EqualTo(12), "2d8 rolling 4+5, plus WIS 3");
            Assert.That(woundedSheet.CurrentHitPoints, Is.EqualTo(16));
        }
    }

    [TestFixture]
    public class EncounterContractTests
    {
        private static EncounterRequest BuildRequest()
        {
            var cleric = TestCharacters.Cleric();
            var thug = TestCharacters.Thug("Dock Thug");

            return new EncounterRequest
            {
                EncounterId = "dockyard_ambush",
                ArenaId = "arena_dockyard",
                ReturnLocationId = "location_dockyard",
                OutcomeVariable = "quest.dockyard_fight",
                Party = new List<CombatantSpec>
                {
                    new CombatantSpec
                    {
                        Character = CharacterSnapshot.FromSheet(cleric),
                        WeaponName = "Mace",
                        WeaponDamage = "1d6",
                        WeaponAbility = nameof(Ability.Strength)
                    }
                },
                Enemies = new List<CombatantSpec>
                {
                    new CombatantSpec
                    {
                        Character = CharacterSnapshot.FromSheet(thug),
                        WeaponName = "Club",
                        WeaponDamage = "1d6"
                    }
                }
            };
        }

        [Test]
        public void RequestRoundTripsCharacterStateExactly()
        {
            var original = TestCharacters.Cleric();
            original.TakeDamage(7);
            original.SpellSlots.SpendExactly(1);
            original.Conditions.Add(Condition.Poisoned);

            var request = new EncounterRequest
            {
                Party = new List<CombatantSpec>
                {
                    new CombatantSpec { Character = CharacterSnapshot.FromSheet(original) }
                }
            };

            var encounter = EncounterFactory.Build(request);
            var rebuilt = encounter.Combatants.Single().Sheet;

            Assert.That(
                CharacterSnapshot.FromSheet(rebuilt).ToCanonicalString(),
                Is.EqualTo(CharacterSnapshot.FromSheet(original).ToCanonicalString()));
        }

        [Test]
        public void BuildAssignsTeamsAndWeapons()
        {
            var encounter = EncounterFactory.Build(BuildRequest());

            var party = encounter.Combatants.Single(c => c.Team == Team.Party);
            var enemy = encounter.Combatants.Single(c => c.Team == Team.Enemies);

            Assert.That(party.Weapon.Name, Is.EqualTo("Mace"));
            Assert.That(enemy.Weapon.Name, Is.EqualTo("Club"));
        }

        [Test]
        public void BuildUsesArenaSpawnPointsWhenProvided()
        {
            var partySpawns = new[] { new GridPosition(2, 9) };
            var enemySpawns = new[] { new GridPosition(7, 1) };

            var encounter = EncounterFactory.Build(BuildRequest(), partySpawns, enemySpawns);

            Assert.That(encounter.Combatants.Single(c => c.Team == Team.Party).Position, Is.EqualTo(new GridPosition(2, 9)));
            Assert.That(encounter.Combatants.Single(c => c.Team == Team.Enemies).Position, Is.EqualTo(new GridPosition(7, 1)));
        }

        [Test]
        public void SurprisedCombatantsRollInitiativeWithDisadvantage()
        {
            var request = BuildRequest();
            request.SurprisedNames = new List<string> { "Dock Thug" };

            var encounter = EncounterFactory.Build(request, rng: new ScriptedRandomSource(15, 20, 2));
            encounter.Start(request.SurprisedSet());

            var enemy = encounter.Combatants.Single(c => c.Team == Team.Enemies);

            Assert.That(enemy.Initiative, Is.EqualTo(2), "disadvantage keeps the lower of 20 and 2");
        }

        [Test]
        public void ResultCapturesPostCombatPartyStateAndOutcome()
        {
            var request = BuildRequest();
            var encounter = EncounterFactory.Build(request, rng: new ScriptedRandomSource(20, 1, 15, 3, 3));
            encounter.Start();

            var party = encounter.Combatants.Single(c => c.Team == Team.Party);
            var enemy = encounter.Combatants.Single(c => c.Team == Team.Enemies);
            enemy.Sheet.TakeDamage(999);
            encounter.EvaluateOutcome();

            var result = EncounterResult.From(request, encounter);

            Assert.That(result.Outcome, Is.EqualTo(EncounterOutcome.PartyVictory));
            Assert.That(result.OutcomeFlag, Is.EqualTo("won"));
            Assert.That(result.OutcomeVariable, Is.EqualTo("quest.dockyard_fight"));
            Assert.That(result.ReturnLocationId, Is.EqualTo("location_dockyard"));
            Assert.That(result.PartyAfter.Single().Name, Is.EqualTo(party.Name));
            Assert.That(result.DefeatedEnemies, Does.Contain("Dock Thug"));
        }

        [TestCase(EncounterOutcome.PartyVictory, "won")]
        [TestCase(EncounterOutcome.PartyDefeat, "lost")]
        [TestCase(EncounterOutcome.PartyFled, "fled")]
        [TestCase(EncounterOutcome.InProgress, "unresolved")]
        public void OutcomeFlagMapsToNarrativeValues(EncounterOutcome outcome, string expected)
        {
            Assert.That(new EncounterResult { Outcome = outcome }.OutcomeFlag, Is.EqualTo(expected));
        }
    }
}
