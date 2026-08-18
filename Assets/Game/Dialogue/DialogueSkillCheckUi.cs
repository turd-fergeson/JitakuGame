#if DIALOGUE_SYSTEM_PRESENT
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Jitaku.Game.Exploration;
using Jitaku.Rules.Core;
using PixelCrushers.DialogueSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Jitaku.Game.Dialogue
{
    /// <summary>
    /// Labels player replies that lead to a SkillCheck, and shows the roll on a canvas
    /// above the Dialogue System UI so it cannot be clipped or skipped.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DialogueSkillCheckUi : MonoBehaviour
    {
        private static readonly Regex SkillCheckCall = new Regex(
            @"SkillCheck\s*\(\s*[""']([^""']+)[""']\s*,\s*(\d+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private bool _subscribed;
        private Canvas _canvas;
        private Text _label;
        private Image _background;
        private int _shownOnFrame = -1;

        private void OnEnable()
        {
            if (DialogueBridge.Instance != null)
            {
                DialogueBridge.Instance.CheckResolved += OnCheckResolved;
            }

            TrySubscribe();
        }

        private void Start() => TrySubscribe();

        private void OnDisable()
        {
            if (DialogueBridge.Instance != null)
            {
                DialogueBridge.Instance.CheckResolved -= OnCheckResolved;
            }

            Unsubscribe();
            HideOverlay();
        }

        private void Update()
        {
            if (!_subscribed)
            {
                TrySubscribe();
            }

            if (_canvas != null && _canvas.enabled && Time.frameCount > _shownOnFrame
                && PointerInput.TryGetClick(out _))
            {
                HideOverlay();
            }
        }

        private void TrySubscribe()
        {
            if (_subscribed || DialogueManager.instance == null)
            {
                return;
            }

            DialogueManager.instance.displaySettings.alertSettings.allowAlertsDuringConversations = true;
            DialogueManager.instance.conversationResponseMenuPrepared += OnResponseMenu;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed || DialogueManager.instance == null)
            {
                return;
            }

            DialogueManager.instance.conversationResponseMenuPrepared -= OnResponseMenu;
            _subscribed = false;
        }

        private void OnCheckResolved(CheckOutcome outcome)
        {
            if (outcome == null)
            {
                return;
            }

            ShowOverlay(outcome);
        }

        private static void OnResponseMenu(Response[] responses)
        {
            if (responses == null)
            {
                return;
            }

            for (var i = 0; i < responses.Length; i++)
            {
                var response = responses[i];
                if (response?.formattedText == null || response.destinationEntry == null)
                {
                    continue;
                }

                if (!TryFindSkillCheck(response.destinationEntry, out var skill, out _))
                {
                    continue;
                }

                var label = Skills.DisplayName(skill) + " Check";
                var text = response.formattedText.text ?? string.Empty;
                if (text.IndexOf(label, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                response.formattedText.text = text.TrimEnd() + " (" + label + ")";
            }
        }

        private void ShowOverlay(CheckOutcome outcome)
        {
            EnsureOverlay();

            var verdict = outcome.Success ? "SUCCESS" : "FAILURE";
            _label.text = verdict + "\n" + outcome.Explain();
            _label.color = outcome.Success
                ? new Color(0.56f, 0.89f, 0.53f)
                : new Color(0.91f, 0.54f, 0.54f);
            _background.color = new Color(0f, 0f, 0f, 0.82f);
            _canvas.enabled = true;
            _shownOnFrame = Time.frameCount;

            Debug.Log("[Jitaku] " + verdict + " — " + outcome.Explain());
        }

        private void HideOverlay()
        {
            if (_canvas != null)
            {
                _canvas.enabled = false;
            }
        }

        private void EnsureOverlay()
        {
            if (_canvas != null)
            {
                return;
            }

            var root = new GameObject("SkillCheckOverlay");
            root.transform.SetParent(transform, false);
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 10000;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            _background = panel.GetComponent<Image>();
            _background.raycastTarget = false;
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.15f, 0.58f);
            panelRect.anchorMax = new Vector2(0.85f, 0.78f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textGo.transform.SetParent(panel.transform, false);
            _label = textGo.GetComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_label.font == null)
            {
                _label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            _label.fontSize = 28;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.horizontalOverflow = HorizontalWrapMode.Wrap;
            _label.verticalOverflow = VerticalWrapMode.Overflow;
            _label.raycastTarget = false;
            _label.supportRichText = true;
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 12f);
            textRect.offsetMax = new Vector2(-16f, -12f);
        }

        private static bool TryFindSkillCheck(DialogueEntry entry, out Skill skill, out int difficultyClass)
        {
            skill = default;
            difficultyClass = 0;
            return TryFindSkillCheck(entry, out skill, out difficultyClass, new HashSet<int>(), 0);
        }

        private static bool TryFindSkillCheck(
            DialogueEntry entry,
            out Skill skill,
            out int difficultyClass,
            HashSet<int> seen,
            int depth)
        {
            skill = default;
            difficultyClass = 0;
            if (entry == null || depth > 8 || !seen.Add(entry.id))
            {
                return false;
            }

            if (TryParseSkillCheck(entry.conditionsString, out skill, out difficultyClass) ||
                TryParseSkillCheck(entry.Title, out skill, out difficultyClass))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(entry.DialogueText))
            {
                return false;
            }

            if (entry.outgoingLinks == null)
            {
                return false;
            }

            var database = DialogueManager.masterDatabase;
            if (database == null)
            {
                return false;
            }

            for (var i = 0; i < entry.outgoingLinks.Count; i++)
            {
                var next = database.GetDialogueEntry(entry.outgoingLinks[i]);
                if (TryFindSkillCheck(next, out skill, out difficultyClass, seen, depth + 1))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryParseSkillCheck(string source, out Skill skill, out int difficultyClass)
        {
            skill = default;
            difficultyClass = 0;
            if (string.IsNullOrWhiteSpace(source))
            {
                return false;
            }

            var match = SkillCheckCall.Match(source);
            if (!match.Success)
            {
                return false;
            }

            if (!int.TryParse(match.Groups[2].Value, out difficultyClass))
            {
                return false;
            }

            return System.Enum.TryParse(match.Groups[1].Value.Replace(" ", string.Empty), true, out skill);
        }
    }
}
#endif
