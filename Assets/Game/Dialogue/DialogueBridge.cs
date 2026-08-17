using System;
using Jitaku.Game.Bootstrap;
using Jitaku.Rules.Core;
using UnityEngine;

namespace Jitaku.Game.Dialogue
{
    /// <summary>
    /// The seam between authored narrative and the 5e rules.
    ///
    /// Writers never touch C#: a line in articy asks for "Persuasion DC 15" and this
    /// resolves it against the real character sheet, publishes the arithmetic for the UI,
    /// and hands back a boolean the conversation can branch on.
    /// </summary>
    [DisallowMultipleComponent]
    public class DialogueBridge : MonoBehaviour
    {
        [SerializeField] private bool logChecksToConsole = true;

        private IDialogueRuntime _runtime;

        public static DialogueBridge Instance { get; private set; }

        /// <summary>Raised for every check made from dialogue, so the UI can animate the roll.</summary>
        public event Action<CheckOutcome> CheckResolved;

        public IDialogueRuntime Runtime => _runtime;

        public bool IsConversationActive => _runtime != null && _runtime.IsConversationActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _runtime = ResolveRuntime();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private IDialogueRuntime ResolveRuntime()
        {
            var existing = GetComponent<IDialogueRuntime>();
            if (existing != null)
            {
                return existing;
            }

            Debug.Log("[Jitaku] No dialogue runtime component found; using the stub runtime.");
            return gameObject.AddComponent<StubDialogueRuntime>();
        }

        public void StartConversation(string conversationTitle, Transform actor, Transform initiator = null)
        {
            if (string.IsNullOrWhiteSpace(conversationTitle))
            {
                return;
            }

            _runtime?.StartConversation(conversationTitle, actor, initiator);
        }

        /// <summary>
        /// Rolls a skill check for dialogue. Returns true on success.
        /// Exposed to articy's expresso via the Lua registration below.
        /// </summary>
        public bool SkillCheck(string skillName, int difficultyClass, string characterName = null)
        {
            if (!TryParseSkill(skillName, out var skill))
            {
                return false;
            }

            var session = GameSession.Instance;
            if (session == null)
            {
                Debug.LogError("[Jitaku] Skill check requested with no GameSession in the scene.");
                return false;
            }

            var outcome = session.SkillCheck(skill, difficultyClass, characterName);
            if (outcome == null)
            {
                return false;
            }

            if (logChecksToConsole)
            {
                Debug.Log($"[Jitaku] {outcome.Explain()}");
            }

            CheckResolved?.Invoke(outcome);
            return outcome.Success;
        }

        /// <summary>Passive check: no roll, no dialogue interruption, just "do you notice".</summary>
        public bool PassiveCheck(string skillName, int difficultyClass, string characterName = null)
        {
            if (!TryParseSkill(skillName, out var skill))
            {
                return false;
            }

            var session = GameSession.Instance;
            return session != null && session.PassiveCheck(skill, difficultyClass, characterName);
        }

        public int PassiveScore(string skillName, string characterName = null)
        {
            var session = GameSession.Instance;
            if (session == null || !TryParseSkill(skillName, out var skill))
            {
                return 0;
            }

            var sheet = session.FindMember(characterName);
            return sheet == null ? 0 : Checks.PassiveScore(sheet, skill);
        }

        public void SetFlag(string key, bool value) => GameSession.Instance?.World.SetFlag(key, value);

        public bool GetFlag(string key) => GameSession.Instance?.World.GetFlag(key) ?? false;

        private static bool TryParseSkill(string skillName, out Skill skill)
        {
            if (Enum.TryParse(skillName?.Replace(" ", string.Empty), true, out skill))
            {
                return true;
            }

            Debug.LogError($"[Jitaku] '{skillName}' is not a known skill. Check the spelling in articy.");
            return false;
        }

#if DIALOGUE_SYSTEM_PRESENT
        private void OnEnable() => RegisterLuaFunctions();

        private void OnDisable() => UnregisterLuaFunctions();

        /// <summary>
        /// Makes the rules callable from articy expresso / Dialogue System Lua:
        ///   SkillCheck("Persuasion", 15)
        ///   PassiveCheck("Insight", 14)
        /// Registered here so the writing side never needs a programmer.
        /// </summary>
        private void RegisterLuaFunctions()
        {
            PixelCrushers.DialogueSystem.Lua.RegisterFunction(
                "SkillCheck",
                this,
                PixelCrushers.DialogueSystem.SymbolExtensions.GetMethodInfo(() => LuaSkillCheck(string.Empty, 0d)));
            PixelCrushers.DialogueSystem.Lua.RegisterFunction(
                "PassiveCheck",
                this,
                PixelCrushers.DialogueSystem.SymbolExtensions.GetMethodInfo(() => LuaPassiveCheck(string.Empty, 0d)));
            PixelCrushers.DialogueSystem.Lua.RegisterFunction(
                "PassiveScore",
                this,
                PixelCrushers.DialogueSystem.SymbolExtensions.GetMethodInfo(() => LuaPassiveScore(string.Empty)));
        }

        private void UnregisterLuaFunctions()
        {
            PixelCrushers.DialogueSystem.Lua.UnregisterFunction("SkillCheck");
            PixelCrushers.DialogueSystem.Lua.UnregisterFunction("PassiveCheck");
            PixelCrushers.DialogueSystem.Lua.UnregisterFunction("PassiveScore");
        }

        // Lua hands numbers over as double, so these thin wrappers do the conversion.
        public bool LuaSkillCheck(string skillName, double difficultyClass) =>
            SkillCheck(skillName, (int)difficultyClass);

        public bool LuaPassiveCheck(string skillName, double difficultyClass) =>
            PassiveCheck(skillName, (int)difficultyClass);

        public double LuaPassiveScore(string skillName) => PassiveScore(skillName);
#endif
    }
}
