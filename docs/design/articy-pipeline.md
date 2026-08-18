# The articy pipeline

articy:draft X is the single source of truth for narrative content. Dialogue System for
Unity is the runtime, not an authoring tool.

> **Narrative content is edited in articy only.** Re-importing uses **Overwrite**, which
> replaces the Dialogue System database wholesale. Anything you customise on the Dialogue
> System side - UI prefabs, sequencer defaults, quest presentation - must live outside the
> database, because the database is regenerated on every import.

## The round trip

Step-by-step for the watchman conversation: **[dialogue-workflow.md](dialogue-workflow.md)**.

Short version:

1. articy main menu - **Export - XML**, with **Export XML Namespace** ticked.
2. Export into `Assets/Articy/`. Commit the XML: it is generated input, and having it in
   history means an import can always be reproduced.
3. Unity - **Tools - Pixel Crushers - Dialogue System - Import - articy:draft**.
4. Choose **Overwrite**.
5. Press play.

articy **expresso** conditions and instructions are converted to Lua automatically, so
branching logic survives the import intact.

## Project setup in articy

### Global variable namespaces

Create these namespaces before writing anything. See
[conventions.md](conventions.md) for what belongs in each.

```
quest    world    player    rep    met    combat
```

### Entity templates

| Template | Features | Notes |
| --- | --- | --- |
| `Character` | `voice_actor` (string), `portrait` (asset), `is_party_voice` (bool) | `is_party_voice` marks the former party members who live in the protagonist's head |
| `Location` | `unity_location_id` (string) | must match a `LocationDefinition` id exactly |
| `Item` | `item_id` (string), `is_quest_item` (bool) | |
| `Encounter` | `unity_encounter_id` (string) | must match an `EncounterDefinition` id |

Only create entities the game actually reads. The world bible, cast list, timeline, and
session notes stay in `docs/lore/` as markdown - see the object budget below.

### Calling the rules from dialogue

Once `DIALOGUE_SYSTEM_PRESENT` is defined, `DialogueBridge` registers three Lua functions.
Use them in an articy condition or instruction:

```lua
SkillCheck("Persuasion", 15)      -- rolls, shows the maths, returns true or false
PassiveCheck("Insight", 14)       -- no roll, no interruption: does the party notice?
PassiveScore("Perception")        -- the raw number, for finer-grained branching
```

`SkillCheck` rolls once and publishes the result to the UI, so put it in a **condition on
a single branch** and branch on the result. Calling it in two sibling conditions rolls
twice, which reads as the game cheating.

Skill names are the SRD skills with spaces removed: `AnimalHandling`, `SleightOfHand`.

### Stage directions

Stage directions map to Dialogue System sequencer commands, configured in the importer's
dropdowns. That lets camera moves, animations, and audio cues be authored next to the
writing instead of hand-wired in Unity:

```
Camera(Closeup, listener); Animation(Shrug)
```

Establish the vocabulary early and keep it small. Every new command is a thing the writer
has to remember and the programmer has to support.

## Free tier object budget

700 objects, counting flow elements, dialogue nodes, dialogue fragments, entities, assets,
and locations. Commercial use is permitted on free, and the vertical slice plausibly fits.

- Watch the object counter in the bubble menu.
- Exceeding the cap locks the project for adding objects. You can still open, view, and
  export it.
- Upgrading is instant: paste a licence key and the cap lifts across all projects.
- If a paid subscription later lapses you revert to free, and a project over 700 objects
  locks for editing until you renew. The data stays viewable and exportable, so it is not
  hostage - but treat roughly EUR 70 a year as permanent once you pass the cap.
- articy needs an internet check-in every 30 days.

## Voiceover tooling in articy

- The **Localization and Voice-over Export/Import** plugin produces recording scripts.
- The **VO Report** gives per-speaker word and line counts in Excel, which is how you
  budget an actor's time before booking them.
- The **VO Extension** can synthesize scratch takes for timing.

Localization also stays in articy: **Export - localization xlsx**, translate, import back.

See [vo-pipeline.md](vo-pipeline.md) for the recording order and why it must come last.
