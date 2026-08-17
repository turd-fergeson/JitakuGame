# Vertical slice spec

Thirty to sixty minutes that proves the game is worth making. Fill in the bracketed parts
from the campaign - the shape is what matters, not these placeholders.

## Build order

Tooling - articy round trip - walk and talk - rules layer - combat in isolation - encounter
integration - voiceover last.

Voiceover is last because recording a line freezes it. Once a take is paid for, editing the
writing costs money and another session.

## Contents

- **One overworld location.** A town district or a single dungeon level.
- **Two combat arenas** dressed to match it.
- **One pre-made level 3 protagonist.** No character creation.
- **Three to five NPCs.**
- **Eight to twelve skill checks**, with visible arithmetic on every roll.
- **One or two encounters.**
- **One quest thread with three genuinely different resolutions** - not three flavours of
  the same ending.
- **Journal, character sheet, save and load, world-state flags.**
- **Scratch voiceover on every line**; finished voiceover on the two or three scenes that
  sell the game.

## The protagonist

An **original character**, with the campaign's player characters appearing as NPCs. This
avoids retreading sessions everyone lived through, sidesteps puppeteering a friend's
character, and turns the best material into memorable NPCs.

- Name: [player-chosen, stored in `player.chosen_name`]
- Class and level: [level 3 something]
- Hook: [why they are in this location on this day]

## The party as internal voices

Disco Elysium has 24 skill-voices; Esoteric Ebb uses the six ability scores. Here the voices
in the protagonist's head are the **former party members**, with the DM as narrator - voiced
by the players themselves, which is free, enthusiastic, and perfectly cast.

Mark these in articy with `is_party_voice` on the Character template.

| Voice | Former PC | Triggers on |
| --- | --- | --- |
| [voice] | [character] | [which checks or situations] |

## The quest thread

**Premise:** [one sentence]

**Resolutions:**

1. [outcome one] - reached by [path]
2. [outcome two] - reached by [path]
3. [outcome three] - reached by [path]

Each must change the world state differently. Write down which `quest.*` and `world.*`
variables each one sets before writing any dialogue.

## The location

- Id: `location_[place]`
- Mood: [one line]
- Hotspots: [list, each with what it is for]
- Passive reactivity: at least two things the world volunteers when a passive score is high
  enough. This is what makes a build feel different rather than just numerically better.

## The encounters

| Encounter | Arena | Enemies | How it starts | How it can be avoided |
| --- | --- | --- | --- | --- |
| `encounter_[x]` | `arena_[y]` | [what] | [story trigger] | [the talk-past option] |

Every fight in a dialogue-first game should have at least one non-violent route, or the
dialogue is decoration.

## Done when

- A player can finish it without a guide, without hitting a dead end, and without seeing a
  placeholder.
- All three resolutions are reachable and provably different in the journal.
- A save made anywhere loads back into the same state.
- Combat can be won, lost, and fled from.
- Every roll shows its arithmetic.
