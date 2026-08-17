using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Jitaku.Game.Dialogue
{
    /// <summary>
    /// A placeholder narrative runtime so exploration, checks, and encounters can be built
    /// and playtested before Dialogue System for Unity is installed.
    ///
    /// It plays StubConversation assets and nothing else. Once articy and Dialogue System
    /// are in place, delete the stub conversations and drop DialogueSystemRuntime onto the
    /// same GameObject - no calling code changes.
    /// </summary>
    public class StubDialogueRuntime : MonoBehaviour, IDialogueRuntime
    {
        [SerializeField] private List<StubConversation> conversations = new List<StubConversation>();
        [SerializeField] private float secondsPerLine = 2.5f;

        private readonly Dictionary<string, string> _variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private Coroutine _playback;

        public bool IsConversationActive => _playback != null;

        /// <summary>Raised per line so a UI panel can display it. Speaker first, then text.</summary>
        public event Action<string, string> LineShown;

        public event Action ConversationEnded;

        public void StartConversation(string conversationTitle, Transform actor, Transform initiator)
        {
            if (IsConversationActive)
            {
                return;
            }

            var conversation = conversations.Find(c =>
                c != null && string.Equals(c.Title, conversationTitle, StringComparison.OrdinalIgnoreCase));

            if (conversation == null)
            {
                Debug.LogWarning(
                    $"[Jitaku] Stub runtime has no conversation titled '{conversationTitle}'. " +
                    "Add a StubConversation asset, or install Dialogue System and import from articy.");
                return;
            }

            _playback = StartCoroutine(PlayRoutine(conversation));
        }

        public void StopConversation()
        {
            if (_playback != null)
            {
                StopCoroutine(_playback);
                _playback = null;
                ConversationEnded?.Invoke();
            }
        }

        private IEnumerator PlayRoutine(StubConversation conversation)
        {
            foreach (var line in conversation.Lines)
            {
                var passed = true;

                if (line.requiresSkillCheck && DialogueBridge.Instance != null)
                {
                    passed = DialogueBridge.Instance.SkillCheck(line.skill.ToString(), line.difficultyClass);
                }

                var text = line.requiresSkillCheck && !passed && !string.IsNullOrWhiteSpace(line.failureText)
                    ? line.failureText
                    : line.text;

                Debug.Log($"[{line.speaker}] {text}");
                LineShown?.Invoke(line.speaker, text);

                yield return new WaitForSeconds(secondsPerLine);
            }

            _playback = null;
            ConversationEnded?.Invoke();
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
