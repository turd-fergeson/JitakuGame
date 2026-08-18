# Setup

Everything that can be automated is done. What is left needs a human, because it involves
licences, accounts, and paid assets.

## Already installed and verified

| Tool | Version | Notes |
| --- | --- | --- |
| Git | 2.55.0 | repo initialised, `main` branch |
| Git LFS | 3.7.1 | audio, images, 3D, fonts, and archives tracked in `.gitattributes` |
| .NET SDK | 8.0.424 | runs the rules tests and the SRD fetch tool |

Verify at any time:

```powershell
git --version; git lfs version; dotnet --list-sdks
cd tools; dotnet test
```

## Step 1 - Unity

`winget install Unity.UnityHub` reported success but installed nothing usable, which is
normal for the Hub when it cannot elevate. Note that `winget list` will still claim the Hub
is installed afterwards - don't trust it; check for the executable instead. Install by hand:

1. Download Unity Hub from <https://unity.com/download> and install it.
2. Sign in and activate a **Personal** licence (free under $200K revenue or funding; the
   runtime fee was cancelled in September 2024).
3. Install **Unity 6.3 LTS** - version string `6000.3.x`, currently `6000.3.22f1` - with the
   **Windows Build Support (IL2CPP)** module.

   Take the LTS line specifically. The Hub will happily offer `6000.5` (Unity 6.5), which is
   an Update release with a much shorter support window; 6.3 LTS is supported until December
   2027, and Asset Store packages track LTS more reliably. `6000.6` and `6000.7` are beta and
   alpha.
4. In the Hub, create a project with the **Universal 3D** template at any temporary path -
   this is only to get correctly versioned URP settings.
5. Copy `ProjectSettings/` and `Packages/` from that temporary project into this repo root,
   then delete the temporary project.
6. Open this repo folder as a Unity project.

Step 5 exists because the Hub will not create a project inside a folder that already has
content. `Assets/` here is already populated, so the settings are borrowed instead.

On first load, `Assets/Editor/ProjectBootstrap.cs` sets asset serialization to **Force
Text** and version control mode to **Visible Meta Files** automatically, so scenes and
prefabs stay diffable. No manual step needed.

### Packages to add

Run **Jitaku - Install Required Packages** from the menu bar. It installs whatever is
missing, requesting names without versions so Unity resolves what fits your editor rather
than pinning something incompatible.

| Package | Why |
| --- | --- |
| `com.unity.probuilder` | arena blockout. **Use 6.1.2 or later** - 6.1.0 and 6.1.1 break scene view rendering on import, and the menu item warns you if you land on one |
| `com.unity.ai.navigation` | NavMesh baking for overworld click-to-move |
| `com.unity.addressables` | VO and art streaming; also pulls in Newtonsoft Json |
| `com.unity.nuget.newtonsoft-json` | save files and the SRD importer both need it |
| `com.unity.test-framework` | usually present already; runs the rules tests in-editor |

If it fails, add the same names by hand in Window - Package Manager - Install package by
name. Either way the `Jitaku.Game` assembly declares version defines, so `NEWTONSOFT_JSON`
and `ADDRESSABLES` switch on by themselves once the packages are present.

### One project setting to change by hand

**Project Settings - Player - Active Input Handling: Both.**

`Assets/Game/Exploration/PointerInput.cs` reads the legacy input manager. If you would
rather commit to the Input System, that one file is the only thing to replace.

## Step 2 - articy:draft X

1. Register at <https://www.articy.com/en/downloads/> and install **articy:draft X FREE**.
2. Create a project and set up templates and variable namespaces as described in
   [design/articy-pipeline.md](design/articy-pipeline.md).
3. Export XML into `Assets/Articy/`.
4. Follow the full watchman walkthrough in [design/dialogue-workflow.md](design/dialogue-workflow.md).

The free tier allows 700 objects, counting flow elements, dialogue nodes, dialogue
fragments, entities, assets, and locations. Commercial use is permitted on free. Keep the
world bible and session notes in `docs/lore/` as markdown - reference material would eat
that budget for nothing, and only things the game actually reads belong in articy.

## Step 3 - Dialogue System for Unity

1. Buy and import [Dialogue System for
   Unity](https://assetstore.unity.com/packages/tools/behavior-ai/dialogue-system-for-unity-11672).
2. Import the articy XML: **Tools - Pixel Crushers - Dialogue System - Import -
   articy:draft**. Tick **Export XML Namespace** on the articy side first, and use
   **Overwrite** when re-importing.
3. Add `DIALOGUE_SYSTEM_PRESENT` to **Project Settings - Player - Scripting Define
   Symbols**.

That define switches on the Lua registration in `DialogueBridge`, which is what makes
`SkillCheck("Persuasion", 15)` callable from articy expresso. Until then a
`StubDialogueRuntime` stands in, so the game is playable without the paid asset.

articy also ships its own Unity importer. Do not use both - Dialogue System's runtime is
the reason for this combination.

## Step 4 - first run

1. **Jitaku - SRD Content Importer** to turn the cached JSON in `Assets/Data/Raw` into
   ScriptableObjects. If that folder is empty, refill it with
   `dotnet run --project tools/SrdFetch` - it is gitignored on purpose, since regenerating it
   is cheaper than versioning it.
2. **Jitaku - Location Tool**, create `location_dockyard`. Add a NavMeshSurface to the
   ground and bake.
3. **Jitaku - Arena Tool**, create `arena_dockyard`.
4. Add both scenes to **Build Settings**.
5. Create a `CharacterDefinition` for the protagonist (**Create - Jitaku - Character
   Definition**) and assign it to `GameSession`'s starting party.
6. Assign debug party and enemy definitions on the arena's `EncounterRunner`, then press
   play in the arena scene. Combat runs standalone there, with a debug console - build it
   there before it ever touches story content.

## Optional

- **Blender** only if you need characters. ProBuilder covers arena blockout.
- **JetBrains Rider** or Visual Studio for C#. Visual Studio 2022 is already installed.
- **UnityYAMLMerge** as a merge driver, which makes scene conflicts resolvable:

```powershell
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver '"C:/Program Files/Unity/Hub/Editor/<version>/Editor/Data/Tools/UnityYAMLMerge.exe" merge -p "$BASE" "$REMOTE" "$LOCAL" "$MERGED"'
```

`.gitattributes` already marks Unity YAML files as `merge=unityyamlmerge`, so registering
the driver is all that is missing.
