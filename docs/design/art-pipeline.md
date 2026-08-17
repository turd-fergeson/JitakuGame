# Art pipeline

Two map types, two pipelines. Splitting them removes a great deal of work.

## Overworld locations - no grid at all

Composition is whatever reads well. There is no cell alignment to honour, because movement
runs on a **NavMesh** baked over invisible collision geometry.

Either approach works, per location:

**Painted backdrop.** A single isometric image, with invisible collision geometry over it
for the NavMesh, and props separated onto sorted layers where the player must pass behind
them. Assign it to `LocationDefinition.backgroundArt`.

**3D blockout.** ProBuilder geometry under an orthographic camera, with textures projected
using URP's **Decal Projector**. Assign the prefab to `LocationDefinition.blockoutPrefab`.

The blockout route is usually the better first move: it is faster to iterate, it gives real
occlusion and lighting for free, and it can be painted over later without redoing layout.

Camera framing lives on the `LocationDefinition` - position, euler angles, orthographic
size - so every location's look is data, not a scene someone remembered to set up.

## Combat arenas - grid is king

One cell is **5 feet**. Set scene view grid snapping to the arena's `cellWorldSize` and
ProBuilder geometry stays aligned for free. `ArenaGridGizmo` draws cells, blocked squares,
cover, and spawn zones in the scene view so alignment problems are visible while you build.

Tag arenas by biome - tavern interior, sewer, forest clearing, temple, dockyard - and dress
them so an arena reads as the place the player was standing. **Six to eight well-dressed
arenas can cover an entire game.**

This is why the split is worth it: grid discipline only has to hold in geometry you build
in-editor, where it is trivial to enforce, instead of in painted art where it is nearly
impossible.

### Continuity across the transition

The player has to believe the arena is where they were standing. Use a fast transition -
wipe plus a "Roll for initiative" card, which `EncounterTransition.initiativeCardSeconds`
already leaves room for - matching biome dressing, and carried-over landmarks.

Do not chase an exact match. Final Fantasy Tactics, Fire Emblem, and most JRPGs run on this
convention and players accept it instantly.

## Characters

3D cel-shaded, which is far cheaper to animate than hand-drawn sprites and reads well under
an orthographic camera.

1. Model or buy the base mesh. Blender only becomes necessary here; ProBuilder covers
   arena blockout.
2. Rig and animate through [Mixamo](https://www.mixamo.com/) - free, and enough for a
   slice: idle, walk, talk gesture, attack, hit reaction, death.
3. Cel shading via a custom URP Shader Graph, or a bought toon shader.
4. Assign the prefab to `CharacterDefinition.combatPrefab`. Until one exists,
   `EncounterRunner` spawns a capsule, so combat is playable before any art lands.

## Y-sorting and occlusion

With a 3D blockout under an orthographic camera this is free - depth handles it. With a
painted backdrop it is not: split the art so anything the player can walk behind is its own
sorted object.

Worth deciding per location rather than globally, and worth deciding before painting
anything.

## AI-assisted work

Fine for texture generation, concept exploration, and scratch portraits. Two cautions:

- Keep AI-generated assets out of the same folders as licensed purchases, so provenance
  stays clear if a storefront ever asks.
- Do not generate anything derived from published D&D art or iconic monsters. See
  [../legal/ip-checklist.md](../legal/ip-checklist.md).

## Order of work for the slice

1. Blockout one location, unlit, with a baked NavMesh. Prove click-to-move.
2. One arena, grid-aligned, with cover. Prove combat.
3. One cel-shaded character with Mixamo animations. Prove the character pipeline.
4. Only then dress anything.
