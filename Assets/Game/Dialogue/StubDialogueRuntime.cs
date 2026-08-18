using System;
using System.Collections.Generic;
using UnityEngine;

namespace Jitaku.Game.Dialogue
{
    /// <summary>
    /// A placeholder narrative runtime so exploration, checks, and encounters can be built
    /// and playtested before Dialogue System for Unity is installed.
    ///
    /// It plays StubConversation assets and waits for the player to pick a reply. Once
    /// articy and Dialogue System are in place, delete the stub conversations and drop
    /// DialogueSystemRuntime onto the same GameObject - no calling code changes.
    /// </summary>
    public class StubDialogueRuntime : MonoBehaviour, IDialogueRuntime
    {
        [SerializeField] private List<StubConversation> conversations = new List<StubConversation>();

        private readonly Dictionary<string, string> _variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private StubConversation _active;
        private int _lineIndex;
        private bool _waitingOnReplyAdvance;
        private bool _endAfterAdvance;

        public bool IsConversationActive => _active != null;

        public event Action<DialogueBeat> BeatShown;

        public event Action ConversationEnded;

        public void StartConversation(string conversationTitle, Transform actor, Transform initiator)
        {
            if (IsConversationActive)
            {
                return;
            }

            var conversation = FindConversation(conversationTitle);
            if (conversation == null)
            {
                Debug.LogWarning(
                    $"[Jitaku] Stub runtime has no conversation titled '{conversationTitle}'. " +
                    "Add a StubConversation asset to this component's Conversations list.");
                return;
            }

            if (conversation.Lines.Count == 0)
            {
                Debug.LogWarning($"[Jitaku] Conversation '{conversationTitle}' has no lines.");
                return;
            }

            _active = conversation;
            _lineIndex = 0;
            _waitingOnReplyAdvance = false;
            _endAfterAdvance = false;
            ShowCurrentLine();
        }

        public void Choose(int choiceIndex)
        {
            if (!IsConversationActive || _waitingOnReplyAdvance)
            {
                return;
            }

            var line = _active.Lines[_lineIndex];
            if (line.choices == null || choiceIndex < 0 || choiceIndex >= line.choices.Count)
            {
                return;
            }

            var choice = line.choices[choiceIndex];
            var passed = true;
            Jitaku.Rules.Core.CheckOutcome check = null;

            if (choice.requiresSkillCheck && DialogueBridge.Instance != null)
            {
                check = DialogueBridge.Instance.RollSkillCheck(choice.skill.ToString(), choice.difficultyClass);
                passed = check != null && check.Success;
            }

            var reply = passed || string.IsNullOrWhiteSpace(choice.failureText)
                ? choice.successText
                : choice.failureText;

            var speaker = string.IsNullOrWhiteSpace(choice.replySpeaker) ? line.speaker : choice.replySpeaker;

            _waitingOnReplyAdvance = true;
            _endAfterAdvance = choice.endsConversation || _lineIndex >= _active.Lines.Count - 1;

            BeatShown?.Invoke(new DialogueBeat
            {
                Speaker = speaker,
                Text = string.IsNullOrWhiteSpace(reply) ? (passed ? "Success." : "Failure.") : reply,
                Check = check,
                ShowContinue = true
            });
        }

        public void Advance()
        {
            if (!IsConversationActive)
            {
                return;
            }

            if (_waitingOnReplyAdvance)
            {
                _waitingOnReplyAdvance = false;
                if (_endAfterAdvance)
                {
                    EndConversation();
                    return;
                }

                _lineIndex++;
                if (_lineIndex >= _active.Lines.Count)
                {
                    EndConversation();
                    return;
                }

                ShowCurrentLine();
                return;
            }

            var line = _active.Lines[_lineIndex];
            if (line.choices != null && line.choices.Count > 0)
            {
                return;
            }

            _lineIndex++;
            if (_lineIndex >= _active.Lines.Count)
            {
                EndConversation();
                return;
            }

            ShowCurrentLine();
        }

        public void StopConversation()
        {
            if (!IsConversationActive)
            {
                return;
            }

            EndConversation();
        }

        private void ShowCurrentLine()
        {
            var line = _active.Lines[_lineIndex];
            var hasChoices = line.choices != null && line.choices.Count > 0;

            BeatShown?.Invoke(new DialogueBeat
            {
                Speaker = line.speaker,
                Text = line.text,
                Choices = hasChoices ? line.choices : Array.Empty<StubChoice>(),
                ShowContinue = !hasChoices
            });
        }

        private void EndConversation()
        {
            _active = null;
            _waitingOnReplyAdvance = false;
            _endAfterAdvance = false;
            ConversationEnded?.Invoke();
        }

        private StubConversation FindConversation(string conversationTitle)
        {
            return conversations.Find(c => Matches(c, conversationTitle));
        }

        private static bool Matches(StubConversation conversation, string conversationTitle)
        {
            if (conversation == null || string.IsNullOrWhiteSpace(conversationTitle))
            {
                return false;
            }

            return string.Equals(conversation.Title, conversationTitle, StringComparison.OrdinalIgnoreCase)
                || string.Equals(conversation.name, conversationTitle, StringComparison.OrdinalIgnoreCase);
        }

        public void SetVariable(string variableName, string value) => _variables[variableName] = value ?? string.Empty;

        public string GetVariable(string variableName, string fallback = "") =>
            _variables.TryGetValue(variableName, out var value) ? value : fallback;

        public void SetVariable(string variableName, bool value) =>
            _variables[variableName] = value ? "true" : "false";

        public bool GetBoolVariable(string variableName, bool fallback = false) =>
            _variables.TryGetValue(variableName, out var value)
                ? string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                : fallback;
    }
}
