using UnityEngine;

namespace Jitaku.Game.Data
{
    /// <summary>
    /// Imported SRD reference text - conditions, and anything else the game needs to quote
    /// accurately in a tooltip or codex entry rather than paraphrase from memory.
    /// </summary>
    [CreateAssetMenu(menuName = "Jitaku/SRD Reference Entry", fileName = "NewReferenceEntry")]
    public class SrdReferenceEntry : ScriptableObject
    {
        [SerializeField] private string slug = string.Empty;
        [SerializeField] private string displayName = string.Empty;
        [SerializeField] private string category = string.Empty;
        [SerializeField, TextArea(4, 20)] private string body = string.Empty;

        public string Slug => slug;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Category => category;
        public string Body => body;

        public void Apply(string entrySlug, string entryName, string entryBody, string entryCategory)
        {
            slug = entrySlug;
            displayName = entryName;
            body = entryBody;
            category = entryCategory;
        }
    }
}
