using System;
using System.Collections.Generic;
using Jitaku.Rules.Core;
using UnityEngine;

namespace Jitaku.Game.Dialogue
{
    [Serializable]
    public class StubLine
    {
        public string speaker = "Narrator";

        [TextArea(2, 5)]
        public string text = string.Empty;

        [Header("Optional skill check")]
        public bool requiresSkillCheck;
        public Skill skill = Skill.Persuasion;
        public int difficultyClass = 12;

        [TextArea(2, 5)]
        [Tooltip("Shown instead of the line above when the check fails.")]
        public string failureText = string.Empty;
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

        public string Title => string.IsNullOrWhiteSpace(title) ? name : title;
        public IReadOnlyList<StubLine> Lines => lines;
    }
}
