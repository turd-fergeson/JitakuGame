using System.Collections.Generic;
using Jitaku.Rules.Core;

namespace Jitaku.Game.Dialogue
{
    /// <summary>One screen of dialogue: an NPC line, optional player choices, optional roll.</summary>
    public sealed class DialogueBeat
    {
        public string Speaker { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public CheckOutcome Check { get; set; }
        public IReadOnlyList<StubChoice> Choices { get; set; } = System.Array.Empty<StubChoice>();
        public bool ShowContinue { get; set; }
    }
}
