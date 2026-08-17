# Playtest plan

The group is the ideal first audience and the worst possible one: they know the world, so
they will fill in gaps a stranger cannot. Plan around that.

## Distribution

A **private itch.io** build - unlisted page, password protected, Windows only. Free, fast,
and it handles updates.

Do not ship the raw project folder. Watching someone fail to open Unity tells you nothing
about the game.

## Session structure

Ninety minutes, one player at a time, screen shared or in person.

- **No help.** Write down every question you want to answer instead of answering it. Each
  one is a design note.
- **Watch the hands, not the face.** Where does the cursor hover uncertainly? What gets
  clicked twice?
- **Record the session** if they agree. You will miss things live.

## What to actually measure

| Question | How you know |
| --- | --- |
| Is the opening legible? | Do they know what to do within 60 seconds, unprompted? |
| Is the arithmetic readable? | Ask afterwards why a check failed. If they cannot say, `RollReadout` is not working. |
| Does the world feel reactive? | Do they notice a passive-check line firing? Do they comment on it? |
| Is combat comprehensible? | Can they explain the action economy afterwards without using the word "confusing"? |
| Does the arena transition break the fiction? | Do they mention it at all? Silence is a pass. |
| Are the three resolutions genuinely different? | Ask them to describe an ending they did not get. |
| Is the internal-voice conceit landing? | Do they quote a voice back at you? |

## What not to ask

"Did you like it?" produces politeness. "What would you change?" produces feature requests
for a different game. Ask what happened, and what they expected to happen.

## Triage afterwards

Sort every note into exactly one bucket:

1. **Broken** - fix now. Crashes, dead ends, unreadable text, unwinnable fights.
2. **Confusing** - fix before the next session. Usually a UI or first-minute problem.
3. **Different game** - write it down, do not build it. This bucket will be the largest and
   the most tempting.

Then re-test the same person on the next build. Watching whether a fix actually worked is
worth more than a fresh opinion.

## Special case: they co-wrote this world

Two failure modes to watch for.

**They defend their own character.** An NPC based on someone's PC will get notes that are
really about characterisation rights, not game design. Useful, but a different conversation
- and one that belongs in
[../legal/rights-and-release-template.md](../legal/rights-and-release-template.md).

**They cannot see the gaps.** They know why the harbourmaster matters, so they will not
notice the game never says. Recruit at least one player from outside the campaign before
you trust any conclusion about legibility.
