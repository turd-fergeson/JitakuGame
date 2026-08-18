articy XML exports go here
============================

This folder is the hand-off point between articy:draft X and Unity.

Export steps (articy):
  1. Main menu → Export → XML
  2. Tick "Export XML Namespace"
  3. Save into this folder as Jitaku.xml (Assets/Articy/Jitaku.xml)

Import steps (Unity, after Dialogue System is installed):
  1. Tools → Pixel Crushers → Dialogue System → Import → articy:draft
  2. Select Jitaku.xml from this folder
  3. Choose Overwrite (always Overwrite on re-import)
  4. See Jitaku → Dialogue Workflow → Overwrite Import Checklist
     for converter checkboxes (FlowFragment Script blank, entities Player/NPC)

The watchman hotspot expects the Dialogue object's Display Name:
  conv_dockyard_watchman

Authoring rules so Overwrite shows player buttons (Player speaker on
choices, spoken NPC lines in the large Text box, start pin wired):
  docs/design/dialogue-workflow.md

