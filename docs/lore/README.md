# Lore

Campaign material lives here as markdown, **not** in articy.

Two reasons. The articy free tier allows 700 objects, and reference material would consume
that budget without the game ever reading it - only things the game actually reads belong in
articy. And markdown in git is searchable, diffable, and greppable, which is what you
actually want from three years of notes.

The rule: **if the game reads it, it goes in articy. If a person reads it, it goes here.**

## Files

| File | What goes in it |
| --- | --- |
| `world-bible.md` | places, factions, history, cosmology, the rules of magic |
| `cast.md` | every character worth remembering, PC and NPC |
| `timeline.md` | what happened, in order, with session numbers |
| `sessions/` | raw notes, one file per session |

## Getting three years of notes in here

Do not try to organise it all first. Dump it, then extract.

1. Drop every existing note into `sessions/` as-is. Bad formatting is fine; losing them is
   not.
2. Work through them once, pulling names into `cast.md` and events into `timeline.md`.
3. Only write `world-bible.md` entries for things the vertical slice actually needs. The
   temptation to write the whole encyclopaedia first has killed more game projects than any
   technical problem.
