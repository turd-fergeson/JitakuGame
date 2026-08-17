using Jitaku.Game.Bootstrap;
using Jitaku.Game.Dialogue;
using Jitaku.Rules.Core;
using UnityEngine;

namespace Jitaku.Game.Exploration
{
    /// <summary>
    /// Something the player can click: an NPC, a door, a body, a ledger on a desk.
    /// Interaction always ends in a conversation, because in a dialogue-first game the
    /// conversation is where every branch, check, and consequence lives.
    /// </summary>
    public class InteractionHotspot : MonoBehaviour
    {
        [SerializeField] private string hotspotId = string.Empty;
        [SerializeField] private string displayName = "Hotspot";
        [SerializeField] private float interactionRadius = 1.5f;

        [Header("Conversation")]
        [Tooltip("Articy / Dialogue System conversation title.")]
        [SerializeField] private string conversationTitle = string.Empty;

        [Header("Passive reactivity")]
        [Tooltip("When the party's passive score meets the DC, the world speaks up unprompted.")]
        [SerializeField] private bool usePassiveCheck;
        [SerializeField] private Skill passiveSkill = Skill.Perception;
        [SerializeField] private int passiveDifficultyClass = 12;
        [SerializeField] private string passiveConversationTitle = string.Empty;

        [Header("One-shot")]
        [Tooltip("Consumed hotspots stay consumed across saves, keyed by PersistentId.")]
        [SerializeField] private bool consumeOnUse;

        private PersistentId _persistentId;
        private bool _passiveFired;

        public string HotspotId => string.IsNullOrWhiteSpace(hotspotId) ? name : hotspotId;
        public string DisplayName => displayName;
        public float InteractionRadius => interactionRadius;

        private void Awake()
        {
            _persistentId = GetComponent<PersistentId>();
        }

        private void Start()
        {
            if (IsConsumed())
            {
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (!usePassiveCheck || _passiveFired || string.IsNullOrWhiteSpace(passiveConversationTitle))
            {
                return;
            }

            var session = GameSession.Instance;
            if (session == null || !session.PartyPassiveCheck(passiveSkill, passiveDifficultyClass))
            {
                return;
            }

            _passiveFired = true;
            DialogueBridge.Instance?.StartConversation(passiveConversationTitle, transform);
        }

        public void Interact(Transform initiator)
        {
            if (string.IsNullOrWhiteSpace(conversationTitle))
            {
                Debug.LogWarning($"[Jitaku] Hotspot '{HotspotId}' has no conversation assigned.", this);
                return;
            }

            DialogueBridge.Instance?.StartConversation(conversationTitle, transform, initiator);

            if (!consumeOnUse)
            {
                return;
            }

            MarkConsumed();
            gameObject.SetActive(false);
        }

        private bool IsConsumed()
        {
            if (!consumeOnUse || _persistentId == null || GameSession.Instance == null)
            {
                return false;
            }

            return GameSession.Instance.World.IsObjectConsumed(_persistentId.Guid);
        }

        private void MarkConsumed()
        {
            if (_persistentId == null)
            {
                Debug.LogWarning(
                    $"[Jitaku] Hotspot '{HotspotId}' is one-shot but has no PersistentId, so its state cannot be saved.",
                    this);
                return;
            }

            GameSession.Instance?.World.MarkObjectConsumed(_persistentId.Guid);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
