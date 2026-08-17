# Jitaku

An isometric, dialogue-first CRPG built on a 5e-compatible ruleset, set in a tabletop
campaign world. Reference points: Disco Elysium, Esoteric Ebb, Pillars of Eternity.

## Current state

The engine-independent half of the project is built and tested. The Unity half is written
but has not been compiled, because Unity is not installed on this machine yet - see
[docs/SETUP.md](docs/SETUP.md) for the remaining steps, all of which need a human
(licences, accounts, and paid assets).

| Area | State |
| --- | --- |
| 5e rules assembly | Built, 141 unit tests passing |
| Grid pathfinding, action economy, encounter flow | Built and tested |
| Encounter contract (world to arena and back) | Built and tested, including JSON round trip |
| Save / world state | Built and tested |
| SRD content pipeline | Working: 319 spells, 322 monsters, 15 conditions cached |
| Unity gameplay, editor tools, importer | Written, needs Unity to compile |
| articy and Dialogue System integration | Written behind a compile flag, needs both products |

## Layout

```
Assets/
  Rules/          pure C# 5e rules - no UnityEngine reference, enforced by the asmdef
  Rules.Tests/    NUnit tests, run in Unity or from the command line
  Game/           gameplay, combat presentation, dialogue bridge, UI
  Data/           ScriptableObject content (Raw/ holds the SRD JSON cache, not committed)
  Editor/         location tool, arena tool, SRD importer, project bootstrap
  Articy/         articy XML exports, treated as generated input
  Dialogue/       Dialogue System database and generated VO lists
  Audio/VO/       voiceover, named by entrytag
  Art/
  Scenes/
tools/
  Jitaku.Rules.Tests.csproj   runs the rules tests without opening Unity
  SrdFetch/                   caches SRD content from Open5e
docs/
  lore/           world bible, cast, timeline, session notes (deliberately not in articy)
  design/         slice spec, conventions, pipelines, combat decisions
  legal/          IP checklist, rights and performance release template
NOTICE            SRD attribution - required in the repo and in the shipped credits
```

## Running the tests

The rules assembly has no engine dependency, so the whole 5e layer is verifiable without
opening the editor:

```bash
cd tools
dotnet test
```

The same test files also run inside Unity's Test Runner through
`Assets/Rules.Tests/Jitaku.Rules.Tests.asmdef`. One suite, two ways to run it.

## Refreshing SRD content

```bash
dotnet run --project tools/SrdFetch
```

Caches spells, monsters, conditions, magic items, weapons, and armour into
`Assets/Data/Raw/`. Then in Unity: **Jitaku - Import SRD Content**. The cache is
regenerated rather than committed.

## The two rules that keep this project sane

**Narrative content is edited in articy only.** The Dialogue System database is
regenerated wholesale on every import, so anything you customise on that side - UI
prefabs, sequencer defaults, quest presentation - must live outside the database.

**The rules assembly never references UnityEngine.** Its `.asmdef` sets
`noEngineReferences: true`, so this is a compiler error rather than a good intention. That
boundary is what makes combat testable in isolation and what makes the arena handoff
ordinary serialization instead of a special case.

## Attribution

This project uses SRD content under CC-BY-4.0. See [NOTICE](NOTICE) - the statement there
is required verbatim in the shipped game as well as in this repository.
