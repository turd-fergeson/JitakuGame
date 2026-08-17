using System.Collections.Generic;
using Jitaku.Game.Bootstrap;
using Jitaku.Rules.Core;
using UnityEngine;

namespace Jitaku.Game.UI
{
    /// <summary>
    /// Shows the arithmetic behind every roll - "Persuasion: d20(14) +1 CHA +2 Proficiency
    /// = 17 vs DC 15 - success". Seeing the maths is most of the pleasure of a 5e game, so
    /// this is wired to the rules layer directly rather than being reconstructed by the UI.
    ///
    /// IMGUI keeps it dependency-free; replace with the real presentation later.
    /// </summary>
    public class RollReadout : MonoBehaviour
    {
        private readonly List<Entry> _entries = new List<Entry>();

        [SerializeField] private float secondsOnScreen = 6f;
        [SerializeField] private int maxEntries = 5;

        private struct Entry
        {
            public string Text;
            public float ExpiresAt;
            public bool Success;
        }

        private void OnEnable()
        {
            if (GameSession.Instance != null)
            {
                GameSession.Instance.CheckResolved += Show;
            }
        }

        private void OnDisable()
        {
            if (GameSession.Instance != null)
            {
                GameSession.Instance.CheckResolved -= Show;
            }
        }

        public void Show(CheckOutcome outcome)
        {
            if (outcome == null)
            {
                return;
            }

            _entries.Add(new Entry
            {
                Text = outcome.Explain(),
                ExpiresAt = Time.time + secondsOnScreen,
                Success = outcome.Success
            });

            while (_entries.Count > maxEntries)
            {
                _entries.RemoveAt(0);
            }
        }

        private void Update()
        {
            for (var i = _entries.Count - 1; i >= 0; i--)
            {
                if (Time.time >= _entries[i].ExpiresAt)
                {
                    _entries.RemoveAt(i);
                }
            }
        }

        private void OnGUI()
        {
            if (_entries.Count == 0)
            {
                return;
            }

            GUI.skin.label.richText = true;

            const float width = 560f;
            var area = new Rect((Screen.width - width) * 0.5f, 20f, width, 26f * _entries.Count + 12f);

            GUILayout.BeginArea(area, GUI.skin.box);

            foreach (var entry in _entries)
            {
                var colour = entry.Success ? "#8fe388" : "#e88a8a";
                GUILayout.Label($"<color={colour}>{entry.Text}</color>");
            }

            GUILayout.EndArea();
        }
    }
}
