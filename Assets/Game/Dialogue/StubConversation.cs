using System;
using System.Collections.Generic;
using Jitaku.Rules.Core;
using UnityEngine;

namespace Jitaku.Game.Dialogue
{
    [Serializable]
    public class StubChoice
    {
        [TextArea(1, 3)]
        public string prompt = string.Empty;

        [Header("Optional skill check")]
        public bool requiresSkillCheck;
        public Skill skill = Skill.Persuasion;
        public int difficultyClass = 12;

        [Header("What the other person says after you pick this")]
        public string replySpeaker = "Watchman";

        [TextArea(2, 5)]
        public string successText = string.Empty;

        [TextArea(2, 5)]
        public string failureText = string.Empty;

        [Tooltip("If ticked, the conversation ends after this reply. Otherwise it continues to the next line.")]
        public bool endsConversation = true;
    }

    [Serializable]
    public class StubLine
    {
        public string speaker = "Narrator";

        [TextArea(2, 5)]
        public string text = string.Empty;

        [Tooltip("Player replies. Leave empty to show a Continue button instead.")]
        public List<StubChoice> choices = new List<StubChoice>();
    }

    /// <summary>
    /// Throwaway dialogue for pre-articy prototyping. Real conversations are authored in
    /// articy and imported into Dialogue System; these exist only to keep the project
    /// playable before that pipeline is live. Nothing here should survive to ship.
    /// </summary>
    [CreateAssetMenu(menuName = "Jitaku/Stub Conversation (prototyping only)", fileName = "NewStubConversation")]
    public class StubConversation : ScriptableObject
    {
        [SerializeField] private string title = "Untitled";
        [SerializeField] private List<StubLine> lines = new List<StubLine>();

        public string Title => string.IsNullOrWhiteSpace(title) || title == "Untitled" ? name : title;
        public IReadOnlyList<StubLine> Lines => lines;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(title) || title == "Untitled")
            {
                title = name;
            }
        }
    }
}
