using System.Collections.Generic;
using Jitaku.Game.Bootstrap;
using Jitaku.Game.Data;
using Jitaku.Rules.Core;
using Jitaku.Rules.Saves;
using UnityEngine;

namespace Jitaku.Game.UI
{
    /// <summary>
    /// Journal, character sheet, and save/load in one debug panel. Reads quest state from
    /// WorldState, so what the player sees is exactly what the narrative layer believes.
    ///
    /// IMGUI on purpose: it exists to make the slice playtestable, not to look good.
    /// </summary>
    public class JournalView : MonoBehaviour
    {
        private enum Tab
        {
            Journal,
            Character,
            System
        }

        [SerializeField] private List<QuestDefinition> quests = new List<QuestDefinition>();
        [SerializeField] private KeyCode toggleKey = KeyCode.J;
        [SerializeField] private string saveSlot = "playtest";

        private bool _open;
        private Tab _tab = Tab.Journal;
        private Vector2 _scroll;
        private string _message = string.Empty;

        private void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (PauseMenuController.IsOpen)
            {
                return;
            }

            if (Input.GetKeyDown(toggleKey))
            {
                _open = !_open;
            }
#endif
        }

        private void OnGUI()
        {
            if (PauseMenuController.IsOpen)
            {
                return;
            }

            if (!_open)
            {
                GUI.Label(new Rect(10, Screen.height - 24, 400, 20), $"[{toggleKey}] journal");
                return;
            }

            GUI.skin.label.richText = true;

            var area = new Rect(Screen.width * 0.5f - 320f, 40f, 640f, Screen.height - 120f);
            GUILayout.BeginArea(area, GUI.skin.box);

            _tab = (Tab)GUILayout.Toolbar((int)_tab, new[] { "Journal", "Character", "System" });
            GUILayout.Space(6);

            _scroll = GUILayout.BeginScrollView(_scroll);

            switch (_tab)
            {
                case Tab.Journal:
                    DrawJournal();
                    break;
                case Tab.Character:
                    DrawCharacter();
                    break;
                default:
                    DrawSystem();
                    break;
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawJournal()
        {
            var session = GameSession.Instance;
            if (session == null)
            {
                GUILayout.Label("No GameSession.");
                return;
            }

            var anyShown = false;

            foreach (var quest in quests)
            {
                if (quest == null)
                {
                    continue;
                }

                var state = session.World.GetQuest(quest.QuestId);
                if (state == QuestState.Unknown)
                {
                    continue;
                }

                anyShown = true;
                GUILayout.Label($"<b>{quest.Title}</b>  -  {state}");

                if (!string.IsNullOrWhiteSpace(quest.Summary))
                {
                    GUILayout.Label(quest.Summary);
                }

                foreach (var step in quest.Steps)
                {
                    var done = !string.IsNullOrWhiteSpace(step.completionFlag)
                               && session.World.GetFlag(step.completionFlag);

                    if (step.hiddenUntilComplete && !done)
                    {
                        continue;
                    }

                    GUILayout.Label(done ? $"   [x] {step.description}" : $"   [ ] {step.description}");
                }

                GUILayout.Space(8);
            }

            if (!anyShown)
            {
                GUILayout.Label("Nothing recorded yet.");
            }
        }

        private void DrawCharacter()
        {
            var session = GameSession.Instance;
            if (session == null || session.Party.Count == 0)
            {
                GUILayout.Label("No party.");
                return;
            }

            foreach (var sheet in session.Party)
            {
                GUILayout.Label($"<b>{sheet.Name}</b>  level {sheet.Level} {sheet.ClassName}");
                GUILayout.Label($"HP {sheet.CurrentHitPoints}/{sheet.MaxHitPoints}" +
                                (sheet.TemporaryHitPoints > 0 ? $" (+{sheet.TemporaryHitPoints} temp)" : string.Empty) +
                                $"   AC {sheet.ArmorClass}   Speed {sheet.SpeedFeet} ft   Proficiency +{sheet.ProficiencyBonus}");

                var abilities = new List<string>();
                foreach (Ability ability in System.Enum.GetValues(typeof(Ability)))
                {
                    var modifier = sheet.Abilities.Modifier(ability);
                    var sign = modifier >= 0 ? "+" : string.Empty;
                    abilities.Add($"{ability.ShortName()} {sheet.Abilities.Score(ability)} ({sign}{modifier})");
                }

                GUILayout.Label(string.Join("   ", abilities));

                if (sheet.Conditions.Count > 0)
                {
                    GUILayout.Label($"Conditions: {sheet.Conditions}");
                }

                GUILayout.Space(4);
                GUILayout.Label("<b>Skills</b>");

                foreach (var skill in Skills.All)
                {
                    var tier = sheet.SkillProficiency(skill);
                    if (tier == ProficiencyTier.None)
                    {
                        continue;
                    }

                    var modifier = sheet.SkillModifier(skill);
                    var sign = modifier >= 0 ? "+" : string.Empty;
                    GUILayout.Label($"   {Skills.DisplayName(skill)} {sign}{modifier} " +
                                    $"({tier}, passive {Checks.PassiveScore(sheet, skill)})");
                }

                GUILayout.Space(10);
            }
        }

        private void DrawSystem()
        {
            var session = GameSession.Instance;

            saveSlot = GUILayout.TextField(saveSlot);

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Save") && session != null)
            {
                _message = SaveService.Save(session.CaptureSave(saveSlot), saveSlot)
                    ? $"Saved to {SaveService.PathForSlot(saveSlot)}"
                    : "Save failed - see the console.";
            }

            if (GUILayout.Button("Load") && session != null)
            {
                var save = SaveService.Load(saveSlot);
                if (save == null)
                {
                    _message = $"No save in slot '{saveSlot}'.";
                }
                else
                {
                    session.RestoreSave(save);
                    _message = $"Loaded '{save.SaveName}' from {save.SavedAtUtc}.";
                }
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("<b>Existing slots</b>");
            foreach (var slot in SaveService.ListSlots())
            {
                GUILayout.Label($"   {slot}");
            }

            if (!string.IsNullOrEmpty(_message))
            {
                GUILayout.Space(6);
                GUILayout.Label(_message);
            }

            if (session == null)
            {
                return;
            }

            GUILayout.Space(10);
            GUILayout.Label("<b>World state</b>");
            var snapshot = session.World.ToSnapshot();

            foreach (var flag in snapshot.Flags)
            {
                GUILayout.Label($"   {flag.Key} = {flag.Value}");
            }

            foreach (var number in snapshot.Numbers)
            {
                GUILayout.Label($"   {number.Key} = {number.Value}");
            }

            foreach (var text in snapshot.Text)
            {
                GUILayout.Label($"   {text.Key} = {text.Value}");
            }
        }
    }
}
