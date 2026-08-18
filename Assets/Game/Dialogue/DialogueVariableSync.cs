#if DIALOGUE_SYSTEM_PRESENT
using System;
using Jitaku.Game.Bootstrap;
using PixelCrushers.DialogueSystem;
using UnityEngine;

namespace Jitaku.Game.Dialogue
{
    /// <summary>
    /// Keeps articy global variables and <see cref="Jitaku.Rules.Saves.WorldState"/> aligned
    /// so saves, C# checks, and dialogue conditions all read the same value.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DialogueVariableSync : MonoBehaviour
    {
        private void Start()
        {
            PushWorldStateToDialogue();
        }

        public void PushWorldStateToDialogue()
        {
            var session = GameSession.Instance;
            var database = DialogueManager.masterDatabase;
            if (session == null || database == null)
            {
                return;
            }

            foreach (var field in database.variables)
            {
                if (field == null || string.IsNullOrWhiteSpace(field.Name))
                {
                    continue;
                }

                PushField(session, field.Name, field.Type);
            }
        }

        public void PullDialogueToWorldState()
        {
            var session = GameSession.Instance;
            var database = DialogueManager.masterDatabase;
            if (session == null || database == null)
            {
                return;
            }

            foreach (var field in database.variables)
            {
                if (field == null || string.IsNullOrWhiteSpace(field.Name))
                {
                    continue;
                }

                PullField(session, field.Name, field.Type);
            }
        }

        private static void PushField(GameSession session, string name, FieldType type)
        {
            switch (type)
            {
                case FieldType.Boolean:
                    DialogueLua.SetVariable(name, session.World.GetFlag(name));
                    break;
                case FieldType.Number:
                    DialogueLua.SetVariable(name, session.World.GetNumber(name));
                    break;
                default:
                    DialogueLua.SetVariable(name, session.World.GetText(name));
                    break;
            }
        }

        private static void PullField(GameSession session, string name, FieldType type)
        {
            if (!DialogueLua.DoesVariableExist(name))
            {
                return;
            }

            var value = DialogueLua.GetVariable(name);
            switch (type)
            {
                case FieldType.Boolean:
                    session.World.SetFlag(name, value.AsBool);
                    break;
                case FieldType.Number:
                    session.World.SetNumber(name, value.AsInt);
                    break;
                default:
                    session.World.SetText(name, value.AsString ?? string.Empty);
                    break;
            }
        }
    }
}
#endif
