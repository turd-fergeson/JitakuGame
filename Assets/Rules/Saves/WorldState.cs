using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Jitaku.Rules.Saves
{
    public enum QuestState
    {
        Unknown,
        Active,
        Success,
        Failure
    }

    /// <summary>
    /// The narrative flag store. Mirrors the articy global variable namespace so a
    /// condition written in articy and a condition checked in C# read the same value.
    ///
    /// Object state is keyed by GUID, never by scene object name, so renaming or moving
    /// a GameObject can never silently invalidate a save file.
    /// </summary>
    public sealed class WorldState
    {
        private readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _numbers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _text = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, QuestState> _quests = new Dictionary<string, QuestState>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Guid, bool> _consumedObjects = new Dictionary<Guid, bool>();
        private readonly HashSet<string> _visitedLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public bool GetFlag(string key, bool fallback = false) =>
            _flags.TryGetValue(Normalize(key), out var value) ? value : fallback;

        public void SetFlag(string key, bool value) => _flags[Normalize(key)] = value;

        public int GetNumber(string key, int fallback = 0) =>
            _numbers.TryGetValue(Normalize(key), out var value) ? value : fallback;

        public void SetNumber(string key, int value) => _numbers[Normalize(key)] = value;

        public int AddToNumber(string key, int delta)
        {
            var updated = GetNumber(key) + delta;
            SetNumber(key, updated);
            return updated;
        }

        public string GetText(string key, string fallback = "") =>
            _text.TryGetValue(Normalize(key), out var value) ? value : fallback;

        public void SetText(string key, string value) => _text[Normalize(key)] = value ?? string.Empty;

        public QuestState GetQuest(string questId) =>
            _quests.TryGetValue(Normalize(questId), out var state) ? state : QuestState.Unknown;

        public void SetQuest(string questId, QuestState state) => _quests[Normalize(questId)] = state;

        public bool IsObjectConsumed(Guid objectId) =>
            _consumedObjects.TryGetValue(objectId, out var consumed) && consumed;

        public void MarkObjectConsumed(Guid objectId) => _consumedObjects[objectId] = true;

        public bool HasVisited(string locationId) => _visitedLocations.Contains(Normalize(locationId));

        public void MarkVisited(string locationId) => _visitedLocations.Add(Normalize(locationId));

        public WorldStateSnapshot ToSnapshot() => new WorldStateSnapshot
        {
            Flags = _flags.OrderBy(p => p.Key).Select(p => new KeyValueEntry { Key = p.Key, Value = p.Value ? "true" : "false" }).ToList(),
            Numbers = _numbers.OrderBy(p => p.Key).Select(p => new KeyValueEntry { Key = p.Key, Value = p.Value.ToString(CultureInfo.InvariantCulture) }).ToList(),
            Text = _text.OrderBy(p => p.Key).Select(p => new KeyValueEntry { Key = p.Key, Value = p.Value }).ToList(),
            Quests = _quests.OrderBy(p => p.Key).Select(p => new KeyValueEntry { Key = p.Key, Value = p.Value.ToString() }).ToList(),
            ConsumedObjectIds = _consumedObjects.Where(p => p.Value).Select(p => p.Key.ToString()).OrderBy(s => s).ToList(),
            VisitedLocationIds = _visitedLocations.OrderBy(s => s).ToList()
        };

        public static WorldState FromSnapshot(WorldStateSnapshot snapshot)
        {
            var state = new WorldState();
            if (snapshot == null)
            {
                return state;
            }

            foreach (var entry in snapshot.Flags ?? new List<KeyValueEntry>())
            {
                state.SetFlag(entry.Key, string.Equals(entry.Value, "true", StringComparison.OrdinalIgnoreCase));
            }

            foreach (var entry in snapshot.Numbers ?? new List<KeyValueEntry>())
            {
                if (int.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                {
                    state.SetNumber(entry.Key, number);
                }
            }

            foreach (var entry in snapshot.Text ?? new List<KeyValueEntry>())
            {
                state.SetText(entry.Key, entry.Value);
            }

            foreach (var entry in snapshot.Quests ?? new List<KeyValueEntry>())
            {
                if (Enum.TryParse(entry.Value, out QuestState quest))
                {
                    state.SetQuest(entry.Key, quest);
                }
            }

            foreach (var id in snapshot.ConsumedObjectIds ?? new List<string>())
            {
                if (Guid.TryParse(id, out var guid))
                {
                    state.MarkObjectConsumed(guid);
                }
            }

            foreach (var id in snapshot.VisitedLocationIds ?? new List<string>())
            {
                state.MarkVisited(id);
            }

            return state;
        }

        private static string Normalize(string key) =>
            string.IsNullOrWhiteSpace(key) ? throw new ArgumentException("State key is required.", nameof(key)) : key.Trim();
    }

    public sealed class KeyValueEntry
    {
        public string Key { get; set; }
        public string Value { get; set; }
    }

    public sealed class WorldStateSnapshot
    {
        public List<KeyValueEntry> Flags { get; set; } = new List<KeyValueEntry>();
        public List<KeyValueEntry> Numbers { get; set; } = new List<KeyValueEntry>();
        public List<KeyValueEntry> Text { get; set; } = new List<KeyValueEntry>();
        public List<KeyValueEntry> Quests { get; set; } = new List<KeyValueEntry>();
        public List<string> ConsumedObjectIds { get; set; } = new List<string>();
        public List<string> VisitedLocationIds { get; set; } = new List<string>();

        public string ToCanonicalString()
        {
            string Join(List<KeyValueEntry> entries) => string.Join(",",
                (entries ?? new List<KeyValueEntry>()).OrderBy(e => e.Key).Select(e => $"{e.Key}={e.Value}"));

            return string.Join("|",
                Join(Flags), Join(Numbers), Join(Text), Join(Quests),
                string.Join(",", (ConsumedObjectIds ?? new List<string>()).OrderBy(s => s)),
                string.Join(",", (VisitedLocationIds ?? new List<string>()).OrderBy(s => s)));
        }
    }
}
