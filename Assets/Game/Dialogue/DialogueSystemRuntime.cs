#if DIALOGUE_SYSTEM_PRESENT
using Jitaku.Game.Bootstrap;
using PixelCrushers.DialogueSystem;
using UnityEngine;

namespace Jitaku.Game.Dialogue
{
    /// <summary>
    /// Live narrative runtime backed by Dialogue System for Unity. Drop this on GameSession
    /// (replacing StubDialogueRuntime) after importing articy XML. Hotspots call
    /// DialogueBridge.StartConversation by title — no other game code changes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DialogueBridge))]
    public sealed class DialogueSystemRuntime : MonoBehaviour, IDialogueRuntime
    {
        private DialogueVariableSync _variableSync;

        public bool IsConversationActive => DialogueManager.isConversationActive;

        private void Awake()
        {
            _variableSync = GetComponent<DialogueVariableSync>();
            if (_variableSync == null)
            {
                _variableSync = gameObject.AddComponent<DialogueVariableSync>();
            }
        }

        private void Start()
        {
            TryBindDialogueManager();
        }

        private void OnEnable() => TryBindDialogueManager();

        private void OnDisable()
        {
            if (DialogueManager.instance != null)
            {
                DialogueManager.instance.conversationEnded -= OnConversationEnded;
            }
        }

        private void TryBindDialogueManager()
        {
            if (DialogueManager.instance == null)
            {
                return;
            }

            DialogueManager.instance.conversationEnded -= OnConversationEnded;
            DialogueManager.instance.conversationEnded += OnConversationEnded;

            if (DialogueManager.instance.GetComponent<DialogueVoiceOverRelay>() == null)
            {
                DialogueManager.instance.gameObject.AddComponent<DialogueVoiceOverRelay>();
            }
        }

        public void StartConversation(string conversationTitle, Transform actor, Transform initiator)
        {
            if (string.IsNullOrWhiteSpace(conversationTitle))
            {
                return;
            }

            if (DialogueManager.instance == null)
            {
                Debug.LogError(
                    "[Jitaku] Dialogue Manager is missing from the scene. " +
                    "Add Tools → Pixel Crushers → Dialogue System → Dialogue Manager.");
                return;
            }

            _variableSync?.PushWorldStateToDialogue();

            Debug.Log($"[Jitaku] Starting conversation '{conversationTitle}'.");
            var conversant = initiator != null ? initiator : actor;
            DialogueManager.StartConversation(conversationTitle, conversant, actor);
        }

        public void StopConversation()
        {
            if (DialogueManager.isConversationActive)
            {
                DialogueManager.StopConversation();
            }
        }

        public void SetVariable(string variableName, string value)
        {
            DialogueLua.SetVariable(variableName, value ?? string.Empty);
            GameSession.Instance?.World.SetText(variableName, value ?? string.Empty);
        }

        public string GetVariable(string variableName, string fallback = "")
        {
            if (DialogueManager.masterDatabase != null && DialogueLua.DoesVariableExist(variableName))
            {
                return DialogueLua.GetVariable(variableName).AsString;
            }

            return GameSession.Instance?.World.GetText(variableName, fallback) ?? fallback;
        }

        public void SetVariable(string variableName, bool value)
        {
            DialogueLua.SetVariable(variableName, value);
            GameSession.Instance?.World.SetFlag(variableName, value);
        }

        public bool GetBoolVariable(string variableName, bool fallback = false)
        {
            if (DialogueManager.masterDatabase != null && DialogueLua.DoesVariableExist(variableName))
            {
                return DialogueLua.GetVariable(variableName).AsBool;
            }

            return GameSession.Instance?.World.GetFlag(variableName, fallback) ?? fallback;
        }

        private void OnConversationEnded(Transform actor)
        {
            _variableSync?.PullDialogueToWorldState();
        }
    }

    /// <summary>
    /// Lives on the Dialogue Manager so it receives OnConversationLine broadcasts.
    /// </summary>
    public sealed class DialogueVoiceOverRelay : MonoBehaviour
    {
        public void OnConversationLine(Subtitle subtitle)
        {
            if (subtitle?.dialogueEntry == null || string.IsNullOrWhiteSpace(subtitle.dialogueEntry.DialogueText))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(subtitle.entrytag))
            {
                return;
            }

            VoiceOverService.Instance?.Play(subtitle.entrytag);
        }
    }
}
#endif
