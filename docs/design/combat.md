# Combat: what is implemented, and the rules decisions behind it

All 5e semantics live in `Assets/Rules/`, which has no engine reference. The Unity layer
spawns views, translates cells to world space, and feeds intent in. Every rule below is
covered by a test in `Assets/Rules.Tests/`.

## Implemented

**Core resolution** - ability modifiers, proficiency progression, skill and ability checks,
saving throws, passive scores, advantage and disadvantage, Heroic Inspiration rerolls.

**Action economy** - one action, one bonus action, one reaction, movement in feet, Dash,
Dodge, forfeiting a turn.

**Attacks** - attack rolls with proficiency, critical hits doubling only the dice,
condition-driven advantage and disadvantage, opportunity attacks that consume a reaction.

**Movement** - A* over the grid, movement resolved cell by cell so opportunity attacks
trigger at the right moment, reachable-cell sets for range highlighting.

**Encounter flow** - initiative with tiebreaks, round and turn advance, surprise, victory,
defeat, fleeing, and a stalemate guard.

**Spells** - a small starter set: Sacred Flame (save), Guiding Bolt (spell attack), Cure
Wounds (healing). Slot spending with upcasting, and a refused cast never burns a slot.

**The encounter contract** - `EncounterRequest` in, `EncounterResult` out, both plain
serializable data, verified through a JSON round trip.

## Deliberately not implemented yet

Concentration, the full condition list, area-of-effect templates, reactions other than
opportunity attacks, multiattack, legendary actions, death saving throws, and cover applied
to attack rolls (arenas already carry the cover data; nothing consumes it yet).

Character creation is also out. The slice uses one pre-made level 3 protagonist.

## Rules decisions worth knowing

**Ability modifiers floor, they do not truncate.** `floor((score - 10) / 2)`. C# integer
division rounds toward zero, which would give a score of 7 a modifier of -1 instead of -2.
There is a test pinning this.

**A natural 20 is not an automatic success on an ability check.** Only attack rolls have
automatic hits and misses. A nat 20 on a DC 40 Persuasion check still fails - which is a
useful design tool, because it lets you write walls the player genuinely cannot talk
through.

**Diagonals cost 5 feet.** Chebyshev distance, the SRD's standard rule, so a diagonal move
is no more expensive than an orthogonal one. This is why the pathfinder prefers diagonals
and why a 30 ft move reaches six cells in any direction.

**Surprise gives disadvantage on initiative** rather than costing the whole first turn,
following the 2024 rules that SRD 5.2 describes. If you would rather have the 2014
behaviour, change `Initiative.RollOrder` and the test that documents it.

**Advantage and disadvantage cancel exactly once.** Any number of sources of each results in
a normal roll.

**A melee hit on an unconscious target within 5 feet is an automatic critical.**

**Monsters have no class levels.** The SRD importer maps challenge rating to whichever
character level produces the same proficiency bonus, so attack and save maths comes out
right. Monster skill bonuses are flat numbers in a stat block, so the importer infers
proficiency or expertise by comparing the listed bonus to what each would give - an
approximation, and close enough for encounter maths.

**Imported monster damage does not add the ability modifier twice.** Open5e's
`damage_bonus` already includes it, so imported weapon profiles set
`addAbilityModifierToDamage` to false.

## Build order, and why it matters

Combat is what stalled Esoteric Ebb's development for four years. Behind the encounter
contract it is a solved problem; entangled with everything else it is a project-ender.

1. Build in an **isolated arena scene** with the debug console. `EncounterRunner` runs
   standalone using its debug rosters, with no story content and no transition involved.
2. Only then wire it to the world through `LocationRuntime.TriggerEncounter`.

## Scope for the vertical slice

One or two encounters, four to six units, a level 3 protagonist, and a deliberate subset:
move, attack, Dodge, Dash, opportunity attacks, two or three spells. Skip the full
condition list.

## Positioning, and what replaces it

Combat happens in a separate arena scene, so there is no pre-combat positioning - you give
up "I want to fight them from the balcony". What replaces it is narrative setup: dialogue
and skill checks decide surprise, starting formation, terrain advantage, and whether allies
join. `EncounterRequest.SurprisedNames` and `Formation` are populated from story state.

For a dialogue-first game that is an upgrade, because it makes the writing the tactical
layer.
