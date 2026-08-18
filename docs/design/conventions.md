# Naming conventions

Written on day one because every one of these becomes expensive to change once there is
recorded voiceover, imported content, or save files in the wild.

## Ids

| Thing | Pattern | Example |
| --- | --- | --- |
| Location | `location_<place>` | `location_dockyard` |
| Location scene | `Location_<place>` | `Location_dockyard` |
| Arena | `arena_<biome or place>` | `arena_dockyard` |
| Arena scene | `Arena_<place>` | `Arena_dockyard` |
| Encounter | `encounter_<place>_<what>` | `encounter_dockyard_ambush` |
| Hotspot | `<location id>_hotspot_<nn>` | `location_dockyard_hotspot_03` |
| Quest | `quest.<snake_case>` | `quest.missing_ledger` |
| Character definition | `<snake_case name>` | `vex_the_auditor` |
| Imported monster | Open5e slug, unchanged | `bandit_captain` |
| Imported spell | Open5e slug, unchanged | `guiding_bolt` |

Ids are lowercase snake_case and permanent. Display names are free to change; ids are not.

## Articy variable namespaces

One namespace per concern. Flat namespaces turn into a swamp by the fiftieth variable.

| Namespace | Holds | Type in C# |
| --- | --- | --- |
| `quest.*` | quest state and step flags | `WorldState` quests and flags |
| `world.*` | facts about the world the player changed | flags and numbers |
| `player.*` | protagonist choices, chosen name, self-image | flags and text |
| `rep.*` | standing with a faction or person, -5 to +5 | numbers |
| `met.*` | whether a character has been met | flags |
| `combat.*` | encounter outcomes written back by the arena | text: `won` / `lost` / `fled` |

`WorldState` keys are case-insensitive, so an articy rename that only changes casing will
not orphan a save.

## Entrytags and voiceover files

Dialogue System generates a stable **entrytag** per line and plays a clip whose filename
matches it, so voiceover needs no per-line wiring. Set the entrytag format in the Dialogue
Manager to **Title_ActorName_ID** and leave it alone forever - changing the format renames
every file and orphans every recording.

Voiceover lives in `Assets/Audio/VO/Resources/<entrytag>.wav`. The Dialogue Manager
entrytag format is **ConversationTitle_EntryID** and must not change after recording starts.

Recording format: 48 kHz, 24-bit mono WAV. Keep the raw takes outside the repo; commit only
the edited final clips, which Git LFS then tracks.

## Scenes

| Pattern | Purpose |
| --- | --- |
| `Location_*` | overworld, NavMesh, no grid |
| `Arena_*` | combat, grid-aligned, loaded additively |
| `Test_*` | throwaway harnesses, never in a shipping build |

## C#

- Namespaces mirror folders: `Jitaku.Rules.Combat`, `Jitaku.Game.Exploration`.
- The rules assembly never references `UnityEngine`. The `.asmdef` enforces it.
- Anything the player sees a number for goes through `Checks` or `Attacks` in the rules
  assembly, so the arithmetic and its explanation stay in one place.
- Serialized private fields are camelCase, matching Unity's inspector convention, and are
  exposed through PascalCase properties.

## Commits

Present tense, why over what:

```
Add opportunity attacks to the encounter loop

Movement now resolves cell by cell so a mover leaving a hostile's reach
provokes correctly. Previously the whole path was applied at once.
```
