# Dialogue workflow: articy → Unity

This is the repeatable loop for getting written dialogue into the game. The watchman at the
dockyard is the first proof.

**You write in articy. Unity plays what you export.** Re-importing always uses **Overwrite**.
Do not hand-edit `Assets/Jitaku.asset` — the next import replaces it. If a conversation is
wrong after import, fix it in articy and export again.

The first import needed a one-time rescue in Unity so we could playtest. Buttons working
is the success signal. From here on, articy habits below are what make Overwrite produce
those buttons without another rescue.

---

## The loop (after one-time setup)

```
articy: edit conv_dockyard_watchman
    ↓
articy: Export → XML  →  Assets/Articy/Jitaku.xml
    ↓
Unity:  Tools → Pixel Crushers → Dialogue System → Import → articy:draft  (Overwrite)
    ↓
Unity:  Press Play → click watchman hotspot → NPC line + player buttons
```

Each time you change dialogue in articy, run those three steps. New conversations and
new skill checks do **not** need C# — copy the graph shape below.

---

## Phase 1 — One-time Unity setup

Do this once, before the first import.

### 1. Buy and import Dialogue System for Unity

[Asset Store link](https://assetstore.unity.com/packages/tools/behavior-ai/dialogue-system-for-unity-11672) (~$65).

After import, Unity will offer a welcome window. You can close it — we wire things manually.

### 2. Enable the compile flags

**Edit → Project Settings → Player → Scripting Define Symbols** (Standalone row)

These should already be present:

```
DIALOGUE_SYSTEM_PRESENT
USE_ARTICY
```

Or use **Jitaku → Dialogue Workflow → Add Scripting Define Symbol** after the asset is imported
(that adds `DIALOGUE_SYSTEM_PRESENT`; tick **articy:draft (USE_ARTICY)** in Dialogue System's
welcome window if the Import menu is missing).

Wait for Unity to recompile.

### 3. Add a Dialogue Manager

**Tools → Pixel Crushers → Dialogue System → Dialogue Manager**

This creates a prefab instance in the scene (or use their persistent prefab in a bootstrap
scene). For now, open `Location_dockyard`, add the Dialogue Manager there, and leave the
default Standard Dialogue UI — it is enough to prove the pipeline.

Set **Initial Database** to `Assets/Jitaku.asset` after the first import.

### 4. Swap the stub runtime on GameSession

Select **GameSession** in the Hierarchy.

**Jitaku → Dialogue Workflow → Switch GameSession to Dialogue System**

This removes `StubDialogueRuntime` and adds `DialogueSystemRuntime` + variable sync.
Hotspots and `DialogueBridge` keep working unchanged.

### 5. Wire the hotspot (if not already)

Select **Hotspots → Hotspot_00** (the watchman).

In the Inspector, **Conversation Title** must be exactly:

```
conv_dockyard_watchman
```

That string must match the Dialogue object's **Display Name** in articy (not the auto
Technical Name like `Dlg_…`). The importer uses Display Name as the conversation title.

---

## Authoring for Overwrite import

These are the articy habits that make Overwrite produce a working conversation: spoken NPC
lines, a start pin that actually starts, and player **buttons** instead of auto-play.

### 1. Speakers: a Player entity and an NPC entity

Dialogue System shows a response menu only when the next lines belong to an actor marked
**Is Player**. If the next lines belong to Guard, it auto-plays the first one and never
shows buttons.

You already have an NPC entity named **Guard**. You also have **Xavien**. You do **not**
yet have a Player speaker on the choice fragments, and Xavien is not marked as the player
in articy.

Do this:

1. In the Navigator, open **Entities**.
2. If you want a dedicated player speaker: **New → Entity**, Display Name `Player`.
   Template is optional — a named entity is enough.
3. Or skip creating a new one and use **Xavien** as the player speaker. Either works.
   What failed last time was using Guard (or nobody) on the choice fragments.
4. Open that player entity's property sheet (**F8**). On the **General** tab, set
   **Technical Name** to `Player` or `Xavien` (not the auto `Ntt_…` name). With
   **Use Technical Names** on import, that Technical Name becomes the actor's Name in Unity.
5. Drag **both** the player entity and **Guard** onto the dialogue container's
   **"Drag & drop objects here"** strip. Put the **player first**, Guard second — that
   becomes Actor / Conversant in Unity.

**NPC lines:** Speaker = **Guard**.  
**Player choice fragments:** Speaker = **Player** (or Xavien). Never Guard, never blank.

#### Making Is Player survive Overwrite

The importer treats every entity as an NPC unless you tell it otherwise. Two ways; the
articy property is the one you will not forget on the next import:

**Preferred — boolean on the entity**

1. **Template Design → Features** (or the feature already on your character template).
2. Add a **Boolean** property whose **Technical Name** is exactly `IsPlayer`.
3. On the Player / Xavien entity, tick **IsPlayer**.

The converter looks for that property name. If it is True, that entity imports as the
player actor (`Is Player` in the database). `IsNPC`, `IsItem`, and `IsQuest` work the
same way.

**Also on every import — Entities dropdown**

After you click **Read XML**, expand **Entities (Actors, Items & Quests)**. Set the
player row's dropdown to **Player**, Guard's to **NPC**. Do not leave the player row on
NPC or Item.

### 2. Dialogue Fragment fields (this is the one that bites)

On a Dialogue Fragment the fields are **not** interchangeable:

| What you see on the fragment | What Unity imports it as | Use it for |
| --- | --- | --- |
| **Speaker** | Actor on that line | Player on choices, Guard on spoken NPC lines |
| **Stage directions** (small box) | Sequence (leave empty unless you mean a camera/anim command) | not spoken text |
| **Menu Text** (the top / shorter field) | Button label | player choices only |
| **Text** (the large box under stage directions) | Dialogue Text — the spoken line | Guard's spoken lines |

Rules:

- **NPC spoken line:** Speaker = Guard. Type the line in the **large Text box**. Leave
  **Menu Text empty**.
- **Player choice:** Speaker = Player. Type the button label in **Menu Text**. Leave the
  **large Text box empty**.
- **Never** put a spoken Guard line in Menu Text. That is why the opening line and the
  success/fail lines imported silent the first time.
- **Never** put the player button and the Guard reply on the **same** fragment. Make two
  fragments and wire them: Player (Menu Text) → Guard (large Text).

Putting both on one node (`I'll come back later` in Menu Text and `See that you do.` in
Text, Speaker = Guard) imports as a Guard line. Dialogue System then auto-plays it
instead of showing a button.

### 3. Start pin

Double-click **`conv_dockyard_watchman`** so you are **inside** the graph.

On the inner canvas there is a **start pin** (left / incoming pin of the dialogue, often
shown as a small star or arrow). Drag a wire from that pin onto the **first Dialogue
Fragment** (Guard's opening line).

If that wire is missing, Unity's START node links to an empty "input" group and the
conversation flashes then shows nothing.

### 4. Hubs and Flow Fragments

A Hub between the Guard line and the choices imported as a group node. Combined with
choice fragments that still spoke as Guard, Dialogue System auto-played instead of
showing a menu.

**Prefer this:** wire the opening Guard fragment **directly** to the two player Menu
fragments. No Hub.

A Hub is safe only when every fragment coming out of it has Speaker = Player and
Menu Text filled. If you are unsure, delete the Hub and wire straight.

Do **not** wrap this conversation in a **Flow Fragment**. The importer's **FlowFragment
Script** defaults to `OnFlowFragment`. We do not register that Lua function, so leave
the script field **blank** on import (see Phase 4). Flow Fragments inside a dialogue
become extra group nodes and are another way to lose the menu.

### 5. Skill checks (copy this every time)

Unity already handles **every** `SkillCheck` the same way. Do not ask for a one-off
hookup. Build this shape in articy:

```
Player fragment          Condition                     NPC fragments
Menu Text = the line     SkillCheck("Insight", 14)     large Text = spoken line
Speaker = Xavien              ├─ green (true)  →       Speaker = Guard (or whoever)
large box empty               └─ red (false)   →       Menu Text empty
```

**Condition node, not the player fragment.** One node. Expression exactly:

```
SkillCheck("Insight", 14)
```

Use the skill's C# name in quotes, then the DC. Names:

`Acrobatics`, `AnimalHandling`, `Arcana`, `Athletics`, `Deception`, `History`,
`Insight`, `Intimidation`, `Investigation`, `Medicine`, `Nature`, `Perception`,
`Performance`, `Persuasion`, `Religion`, `SleightOfHand`, `Stealth`, `Survival`

It will show red in articy. That is normal — Unity registers the function on Play.

**What you do not type:** `(Insight Check)` on the Menu Text. Leave the button as the
spoken choice. On Play, Unity appends `(Insight Check)` itself, rolls once, and shows
SUCCESS / FAILURE plus the d20 math in the middle of the screen for twelve seconds.

**What breaks it:**

- Two Condition nodes that each call `SkillCheck` (two rolls)
- Putting `SkillCheck` on the player fragment *and* a Condition (two rolls, or a silent button)
- Speaker = Guard on the choice fragment (no button)
- Spoken NPC lines in Menu Text (empty subtitle)

`met.watchman = true;` still belongs on the **output pin** of the opening Guard fragment
(double-click the right-hand pin). That is a flag, not a skill check.

### 6. Dialogue Display Name

Select the dialogue container (the outer box, not a fragment). **Display Name** must be:

```
conv_dockyard_watchman
```

Unity's hotspot looks up that title. The Technical Name can stay as articy's `Dlg_…`
unless you want to rename it for yourself — the importer does **not** use Technical Name
for conversation titles.

---

## Watchman graph (the template)

The dockyard watchman conversation is already in this shape. Copy it for the next
dialogue: start pin, Guard in the large box, Xavien in Menu Text, no Hub, one
`SkillCheck` Condition with success/fail spoken lines.

Do not add `[f]` in articy.

---

## Phase 3 — Export from articy

1. articy main menu → **Export → XML**
2. Use the **technical / full project** XML export (the one that writes `Jitaku.xml`,
   not a cut-down preview)
3. Tick **Export XML Namespace** (keeps `met.watchman` namespacing intact)
4. Save as **`Assets/Articy/Jitaku.xml`**

Commit the XML if you use git — it is generated input and makes imports reproducible.

---

## Phase 4 — Import into Unity (Overwrite)

1. **Tools → Pixel Crushers → Dialogue System → Import → articy:draft**
2. **articy:draft Project:** `Assets/Articy/Jitaku.xml`
3. Click **Read XML** (or the equivalent load button), then set:

| Converter field | Value |
| --- | --- |
| Stage Directions are | **Sequences** |
| Instructions as | **Regular Entry** (not Group Entry) |
| FlowFragment Script | **cleared / blank** (delete `OnFlowFragment`) |
| Use Technical Names | **on** |
| Output folder | `Assets` (database is `Assets/Jitaku.asset`) |
| Overwrite | **ticked** |

4. Expand **Entities**. Player/Xavien dropdown = **Player**. Guard = **NPC**.
5. Click **Save Database**.

**Jitaku → Dialogue Workflow → Overwrite Import Checklist** shows this list in the editor.
**Jitaku → Dialogue Workflow → Verify Setup** checks the database after import.

On the Dialogue Manager, **Initial Database** must be `Assets/Jitaku.asset`.

Overwrite is the workflow. If something is wrong, fix articy and import again — do not
patch the YAML.

---

## Phase 5 — Playtest

1. Open **Location_dockyard**
2. Press **Play**
3. Click to move to the watchman capsule (**Hotspot_00**)
4. You should see Guard's opening line **and two player buttons**
5. Pick persuasion — the button should read `(Persuasion Check)`. After you click it, a
   dark box in the **middle** of the Game view shows SUCCESS or FAILURE and the d20 math
   for twelve seconds. Then the Guard's pass/fail line.

**Buttons appearing is the success signal.** If the line plays and then continues by
itself with no menu, a choice fragment still has Speaker = Guard (or the player actor
is not Is Player).

If nothing starts, check the Console:

| Message | Fix |
| --- | --- |
| `Stub runtime has no conversation` | GameSession still on stub — run Switch to Dialogue System |
| `Dialogue Manager is missing` | Add Dialogue Manager to the scene |
| `no conversation titled 'conv_dockyard_watchman'` | Display Name mismatch in articy, or import did not run |
| Conversation flashes / empty | Inner start pin not wired to the first fragment |
| Skill check never fires | `DIALOGUE_SYSTEM_PRESENT` missing, or condition syntax wrong |

### `[f]` tags (last resort, Unity only)

Dialogue System can auto-advance when there is **exactly one** player line and no
sibling choices. A `[f]` prefix on Menu Text forces the menu anyway.

If Speaker / Is Player is correct and you have **two** choices, you do **not** need
`[f]`. Do not put `[f]` in articy. Only if a single PC line still auto-advances after
a correct import, add `[f]` on that one Menu Text in the Dialogue System editor — and
expect Overwrite to wipe it, so prefer a second dummy choice or a real second option
in articy instead.

---

## What each piece does

| Piece | Role |
| --- | --- |
| articy | Where you write dialogue, branches, and variables |
| `Assets/Articy/*.xml` | Exported hand-off file |
| `Assets/Jitaku.asset` | Imported runtime data (regenerated every Overwrite) |
| `DialogueManager` | Pixel Crushers runtime + default UI |
| `DialogueBridge` | Starts conversations from hotspots; registers `SkillCheck` Lua |
| `DialogueSystemRuntime` | Our adapter so hotspots do not know which runtime is live |
| `DialogueVariableSync` | Keeps `met.watchman` etc. in saves via `WorldState` |
| `InteractionHotspot` | Calls `conv_dockyard_watchman` when the player clicks the watchman |

---

## After the watchman works

- Remove `conv_dockyard_watchman` from the stub asset list on GameSession (stub component
  should already be gone)
- Replace the IMGUI stub panel with a proper UI when you art-pass
- New conversations: same loop — articy (Player speaker on choices, Guard on NPC lines,
  start pin, Menu Text vs Text) → XML → Overwrite import → hotspot gets the Display Name

See also [articy-pipeline.md](articy-pipeline.md) for templates, variable namespaces, and VO
tooling.
