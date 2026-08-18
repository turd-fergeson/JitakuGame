using Jitaku.Game.Dialogue;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Jitaku.Editor
{
    /// <summary>
    /// One-click checks and runtime swap for the articy → Dialogue System workflow.
    /// </summary>
    public static class DialogueWorkflowMenu
    {
        private const string DefineSymbol = "DIALOGUE_SYSTEM_PRESENT";

        [MenuItem("Jitaku/Dialogue Workflow/Open Setup Guide", priority = 20)]
        public static void OpenSetupGuide()
        {
            var markdown = System.IO.Path.GetFullPath("docs/design/dialogue-workflow.md");
            if (System.IO.File.Exists(markdown))
            {
                Application.OpenURL(markdown);
                return;
            }

            var guide = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Articy/README.txt");
            if (guide != null)
            {
                AssetDatabase.OpenAsset(guide);
                return;
            }

            EditorUtility.DisplayDialog(
                "Dialogue workflow",
                "See docs/design/dialogue-workflow.md in the project root for the full walkthrough.",
                "OK");
        }

        [MenuItem("Jitaku/Dialogue Workflow/Overwrite Import Checklist", priority = 21)]
        public static void ShowOverwriteImportChecklist()
        {
            EditorUtility.DisplayDialog(
                "Overwrite import checklist",
                "In articy before export:\n" +
                "• Player (or Xavien) entity exists; IsPlayer ticked if you added that boolean\n" +
                "• Choice fragments: Speaker = Player, text in Menu Text, large Text box empty\n" +
                "• NPC fragments: Speaker = Guard, spoken line in the large Text box, Menu Text empty\n" +
                "• Inner start pin wired to the first Guard fragment\n" +
                "• No Hub between the opening line and the two choices (wire them directly)\n" +
                "• Skill checks: one Condition node SkillCheck(\"SkillName\", DC), green/red to spoken NPC lines. Do not type (Skill Check) in Menu Text\n" +
                "• Dialogue Display Name = conv_dockyard_watchman\n\n" +
                "Export: XML, tick Export XML Namespace, save Assets/Articy/Jitaku.xml\n\n" +
                "Unity import (Tools → Pixel Crushers → Dialogue System → Import → articy:draft):\n" +
                "• Stage Directions are = Sequences\n" +
                "• Instructions as = Regular Entry\n" +
                "• FlowFragment Script = blank (clear OnFlowFragment)\n" +
                "• Use Technical Names = on\n" +
                "• Entities: Player/Xavien = Player, Guard = NPC\n" +
                "• Overwrite ticked, save to Assets/Jitaku.asset\n\n" +
                "Do not hand-edit Jitaku.asset. Fix articy and Overwrite again.\n" +
                "Full steps: docs/design/dialogue-workflow.md",
                "OK");
        }

        [MenuItem("Jitaku/Dialogue Workflow/Verify Setup", priority = 22)]
        public static void VerifySetup()
        {
            var issues = new System.Text.StringBuilder();

#if DIALOGUE_SYSTEM_PRESENT
            if (!PixelCrushers.DialogueSystem.DialogueManager.hasInstance)
            {
                issues.AppendLine("• Add a Dialogue Manager (Tools → Pixel Crushers → Dialogue System → Dialogue Manager).");
            }

            var session = Object.FindAnyObjectByType<DialogueBridge>();
            if (session == null)
            {
                issues.AppendLine("• GameSession with DialogueBridge is missing from the open scene.");
            }
            else if (session.GetComponent<DialogueSystemRuntime>() == null)
            {
                issues.AppendLine("• GameSession still uses StubDialogueRuntime. Run “Switch GameSession to Dialogue System”.");
            }

            AppendDatabaseIssues(issues);
#else
            issues.AppendLine("• Dialogue System is not active. Import the asset, then add DIALOGUE_SYSTEM_PRESENT to Project Settings → Player → Scripting Define Symbols.");
#endif

            if (!PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone).Contains("USE_ARTICY"))
            {
                issues.AppendLine("• USE_ARTICY is missing. Tick articy:draft in the Dialogue System welcome window, or add USE_ARTICY to Scripting Define Symbols.");
            }

            if (!System.IO.Directory.Exists("Assets/Articy"))
            {
                issues.AppendLine("• Create Assets/Articy/ and export articy XML there.");
            }
            else
            {
                var xmlCount = System.IO.Directory.GetFiles("Assets/Articy", "*.xml", System.IO.SearchOption.AllDirectories).Length;
                if (xmlCount == 0)
                {
                    issues.AppendLine("• No XML in Assets/Articy/. Export from articy (Export → XML, tick Export XML Namespace).");
                }
            }

            var hotspot = GameObject.Find("Hotspot_00");
            if (hotspot != null)
            {
                var component = hotspot.GetComponent<Jitaku.Game.Exploration.InteractionHotspot>();
                if (component != null && string.IsNullOrWhiteSpace(GetHotspotConversation(component)))
                {
                    issues.AppendLine("• Hotspot_00 has no Conversation Title. Set it to conv_dockyard_watchman.");
                }
            }

            if (issues.Length == 0)
            {
                EditorUtility.DisplayDialog(
                    "Dialogue workflow",
                    "Setup looks good. Press Play and click the watchman hotspot. Success is the NPC line plus two player buttons.",
                    "OK");
                return;
            }

            EditorUtility.DisplayDialog("Dialogue workflow — needs attention", issues.ToString(), "OK");
        }

#if DIALOGUE_SYSTEM_PRESENT
        [MenuItem("Jitaku/Dialogue Workflow/Switch GameSession to Dialogue System", priority = 23)]
        public static void SwitchToDialogueSystemRuntime()
        {
            var bridge = Object.FindAnyObjectByType<DialogueBridge>();
            if (bridge == null)
            {
                EditorUtility.DisplayDialog(
                    "Dialogue workflow",
                    "Select the scene that contains GameSession, or create one with Jitaku → Location Tool.",
                    "OK");
                return;
            }

            var go = bridge.gameObject;
            var stub = go.GetComponent<StubDialogueRuntime>();
            if (stub != null)
            {
                Object.DestroyImmediate(stub);
            }

            if (go.GetComponent<DialogueSystemRuntime>() == null)
            {
                go.AddComponent<DialogueSystemRuntime>();
            }

            if (go.GetComponent<DialogueVariableSync>() == null)
            {
                go.AddComponent<DialogueVariableSync>();
            }

            EditorUtility.SetDirty(go);
            Debug.Log("[Jitaku] GameSession now uses DialogueSystemRuntime. Stub runtime removed.");
        }

        [MenuItem("Jitaku/Dialogue Workflow/Add Scripting Define Symbol", priority = 24)]
        public static void AddDefineSymbol()
        {
            AddDefineToBuildTarget(NamedBuildTarget.Standalone);
            Debug.Log($"[Jitaku] Added {DefineSymbol} to Standalone scripting define symbols.");
        }

        private static void AddDefineToBuildTarget(NamedBuildTarget target)
        {
            var defines = PlayerSettings.GetScriptingDefineSymbols(target);
            foreach (var entry in defines.Split(';'))
            {
                if (entry == DefineSymbol)
                {
                    return;
                }
            }

            PlayerSettings.SetScriptingDefineSymbols(
                target,
                string.IsNullOrEmpty(defines) ? DefineSymbol : defines + ";" + DefineSymbol);
        }

        private static void AppendDatabaseIssues(System.Text.StringBuilder issues)
        {
            var database = AssetDatabase.LoadAssetAtPath<PixelCrushers.DialogueSystem.DialogueDatabase>("Assets/Jitaku.asset");
            if (database == null)
            {
                issues.AppendLine("• Assets/Jitaku.asset is missing. Import articy XML with Overwrite (see Overwrite Import Checklist).");
                return;
            }

            var hasPlayer = false;
            if (database.actors != null)
            {
                for (var i = 0; i < database.actors.Count; i++)
                {
                    if (database.actors[i] != null && database.actors[i].IsPlayer)
                    {
                        hasPlayer = true;
                        break;
                    }
                }
            }

            if (!hasPlayer)
            {
                issues.AppendLine("• No actor has Is Player. In articy, add boolean IsPlayer on the Player/Xavien entity, or set that row to Player in the importer Entities list.");
            }

            var conversation = database.GetConversation("conv_dockyard_watchman");
            if (conversation == null)
            {
                issues.AppendLine("• Database has no conversation titled conv_dockyard_watchman. Set the Dialogue object's Display Name in articy, then Overwrite-import.");
                return;
            }

            var start = conversation.GetFirstDialogueEntry();
            if (start == null || !CanReachPlayableEntry(conversation, start, new System.Collections.Generic.HashSet<int>()))
            {
                issues.AppendLine("• Conversation START never reaches a spoken line or menu. In articy, wire the inner start pin to the first Guard fragment.");
            }

            var hasSpokenLine = false;
            var menuOnNpc = false;
            if (conversation.dialogueEntries != null)
            {
                for (var i = 0; i < conversation.dialogueEntries.Count; i++)
                {
                    var entry = conversation.dialogueEntries[i];
                    if (entry == null)
                    {
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(entry.DialogueText))
                    {
                        hasSpokenLine = true;
                    }

                    if (!menuOnNpc && !string.IsNullOrWhiteSpace(entry.MenuText))
                    {
                        var actor = database.GetActor(entry.ActorID);
                        if (actor != null && !actor.IsPlayer)
                        {
                            menuOnNpc = true;
                        }
                    }
                }
            }

            if (!hasSpokenLine)
            {
                issues.AppendLine("• No Dialogue Text on any line. In articy, put Guard's spoken lines in the large Text box, not Menu Text.");
            }

            if (menuOnNpc)
            {
                issues.AppendLine("• A Menu Text line belongs to an NPC, so buttons will not show. In articy, set Speaker to Player on choice fragments.");
            }
        }

        private static bool CanReachPlayableEntry(
            PixelCrushers.DialogueSystem.Conversation conversation,
            PixelCrushers.DialogueSystem.DialogueEntry from,
            System.Collections.Generic.HashSet<int> seen)
        {
            if (from == null || !seen.Add(from.id))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(from.DialogueText) || !string.IsNullOrWhiteSpace(from.MenuText))
            {
                return true;
            }

            if (from.outgoingLinks == null)
            {
                return false;
            }

            for (var i = 0; i < from.outgoingLinks.Count; i++)
            {
                var next = conversation.GetDialogueEntry(from.outgoingLinks[i].destinationDialogueID);
                if (CanReachPlayableEntry(conversation, next, seen))
                {
                    return true;
                }
            }

            return false;
        }

        [MenuItem("Jitaku/Dialogue Workflow/List Expected VO Files", priority = 25)]
        public static void ListExpectedVoFiles()
        {
            var database = AssetDatabase.LoadAssetAtPath<PixelCrushers.DialogueSystem.DialogueDatabase>("Assets/Jitaku.asset");
            if (database == null)
            {
                EditorUtility.DisplayDialog("Voiceover", "Assets/Jitaku.asset is missing. Import articy XML first.", "OK");
                return;
            }

            var lines = new System.Text.StringBuilder();
            lines.AppendLine("Drop clips in Assets/Audio/VO/Resources/ named exactly:");
            lines.AppendLine();

            for (var c = 0; c < database.conversations.Count; c++)
            {
                var conversation = database.conversations[c];
                if (conversation?.dialogueEntries == null)
                {
                    continue;
                }

                for (var i = 0; i < conversation.dialogueEntries.Count; i++)
                {
                    var entry = conversation.dialogueEntries[i];
                    if (entry == null || entry.isGroup || string.IsNullOrWhiteSpace(entry.DialogueText))
                    {
                        continue;
                    }

                    var tag = database.GetEntrytag(
                        conversation,
                        entry,
                        PixelCrushers.DialogueSystem.EntrytagFormat.ConversationTitle_EntryID);
                    var actor = database.GetActor(entry.ActorID);
                    var speaker = actor != null ? actor.Name : "?";
                    lines.AppendLine(tag + ".wav");
                    lines.AppendLine("  " + speaker + ": " + entry.DialogueText);
                    lines.AppendLine();
                }
            }

            Debug.Log("[Jitaku] Expected VO files:\n" + lines);
            EditorUtility.DisplayDialog("Expected VO files", lines.ToString(), "OK");
        }
#endif

        private static string GetHotspotConversation(Jitaku.Game.Exploration.InteractionHotspot hotspot)
        {
            var so = new SerializedObject(hotspot);
            return so.FindProperty("conversationTitle").stringValue;
        }
    }
}
