# IP checklist

Not legal advice. This is a working checklist for a solo developer shipping a 5e-compatible
game set in a co-authored tabletop world.

## The SRD

SRD 5.2 is licensed under **CC-BY-4.0**, and that licence is **irrevocable**. The required
attribution statement is in [NOTICE](../../NOTICE) at the repo root, reproduced verbatim.
Do not reword it.

It must appear in the shipped game - the credits screen is the normal place - as well as in
this repository.

**Allowed**

- Using the rules content contained in the SRD.
- Saying the game is "compatible with fifth edition" or "5E compatible".

**Not allowed**

- Any other attribution to Wizards of the Coast or its affiliates.
- Using the "Dungeons & Dragons" or "D&D" names or logos as branding.
- Content that is not in the SRD.

## What is not in the SRD

- Setting lore. If the campaign ran in the **Forgotten Realms**, a commercial release needs
  the serial numbers filed off: rename cities, deities, organisations, and cosmology.
- Named characters from published material.
- Iconic monsters: **beholders, mind flayers, displacer beasts, carrion crawlers, umber
  hulks, yuan-ti**, and others. If it is not in the SRD monster list, it is not yours to
  use.

The SRD content cached by `tools/SrdFetch` comes from Open5e's `wotc-srd` document, which is
SRD 5.1. Wizards released 5.1 under CC-BY-4.0 as well, and the mechanics this project uses
are common to both - but if you want to claim 5.2 specifically, check anything you ship
against the 5.2 document rather than assuming parity.

## The co-authored world

This is the bigger risk, and the easier one to fix cheaply.

Three years of campaign material was authored by the whole table. In most jurisdictions
that makes the players and the DM plausible joint authors of the setting and of their own
characters. Nobody is going to sue you - but a Steam page, a publisher's due diligence, or
a falling-out three years from now all turn a vague understanding into a problem.

**Get it in writing now.** One evening's conversation costs nothing today and is very
expensive to arrange after there is revenue.

Use [rights-and-release-template.md](rights-and-release-template.md), which covers both the
world rights and the performance release for anyone voicing a character. Get it signed
before the first recording session.

## Assets

- Keep receipts and licence files for every purchased asset, in a folder outside the repo.
- Record the licence for each free asset - CC0, CC-BY, and Unity Asset Store terms are not
  interchangeable, and CC-BY needs attribution in the credits.
- Keep AI-generated assets in their own folders so provenance stays clear.
- Do not generate art derived from published D&D artwork or from iconic monsters.

## Before shipping

- [ ] NOTICE text present in the in-game credits, verbatim.
- [ ] No "D&D" or "Dungeons & Dragons" in the store page, trailer, or key art.
- [ ] No non-SRD monsters, spells, or setting names in the build.
- [ ] Signed rights agreement from every player and the DM.
- [ ] Signed performance release from every voice performer.
- [ ] Attribution for every CC-BY asset in the credits.
- [ ] Asset licence receipts archived somewhere that is not this repository.
