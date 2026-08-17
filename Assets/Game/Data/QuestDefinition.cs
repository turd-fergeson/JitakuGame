using System;
using System.Collections.Generic;
using UnityEngine;

namespace Jitaku.Game.Data
{
    [Serializable]
    public class QuestStep
    {
        [Tooltip("World state flag that marks this step done. Set from articy or from C#.")]
        public string completionFlag = string.Empty;

        [TextArea(1, 3)]
        public string description = string.Empty;

        [Tooltip("Hidden steps stay out of the journal until their flag is set - use for secrets.")]
        public bool hiddenUntilComplete;
    }

    /// <summary>
    /// A journal entry. Quest progress is not stored here: it lives in WorldState, keyed by
    /// the same flag and quest ids articy uses. This asset is only presentation, so a quest
    /// can be rewritten without invalidating a save.
    /// </summary>
    [CreateAssetMenu(menuName = "Jitaku/Quest", fileName = "NewQuest")]
    public class QuestDefinition : ScriptableObject
    {
        [SerializeField] private string questId = string.Empty;
        [SerializeField] private string title = "Untitled quest";

        [SerializeField, TextArea(2, 6)] private string summary = string.Empty;

        [Tooltip("Shown in the journal only once the quest is active.")]
        [SerializeField] private List<QuestStep> steps = new List<QuestStep>();

        public string QuestId => string.IsNullOrWhiteSpace(questId) ? name : questId;
        public string Title => title;
        public string Summary => summary;
        public IReadOnlyList<QuestStep> Steps => steps;
    }
}
