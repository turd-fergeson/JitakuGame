using UnityEngine;

namespace Jitaku.Game.Dialogue
{
    /// <summary>
    /// The narrative runtime. Dialogue System for Unity implements this once the asset is
    /// installed; StubDialogueRuntime stands in until then so the game is playable from
    /// day one. Nothing outside this folder knows which implementation is live.
    /// </summary>
    public interface IDialogueRuntime
    {
        bool IsConversationActive { get; }

        void StartConversation(string conversationTitle, Transform actor, Transform initiator);

        void StopConversation();

        void SetVariable(string variableName, string value);

        string GetVariable(string variableName, string fallback = "");

        void SetVariable(string variableName, bool value);

        bool GetBoolVariable(string variableName, bool fallback = false);
    }
}
