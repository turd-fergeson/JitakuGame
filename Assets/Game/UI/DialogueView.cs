using Jitaku.Game.Dialogue;
using Jitaku.Rules.Core;
using UnityEngine;

namespace Jitaku.Game.UI
{
    /// <summary>
    /// On-screen dialogue panel for the stub runtime: speaker, line, player replies, and
    /// the roll arithmetic. IMGUI so it needs no canvas prefab. Shipping UI replaces this.
    /// </summary>
    public class DialogueView : MonoBehaviour
    {
        private StubDialogueRuntime _runtime;
        private DialogueBeat _beat;
        private GUIStyle _box;
        private GUIStyle _speaker;
        private GUIStyle _body;
        private GUIStyle _roll;
        private GUIStyle _button;
        private bool _stylesReady;

        private void OnEnable()
        {
            Bind(FindRuntime());
        }

        private void OnDisable()
        {
            Bind(null);
        }

        private void Update()
        {
            if (_runtime == null)
            {
                Bind(FindRuntime());
            }
        }

        private StubDialogueRuntime FindRuntime()
        {
            return GetComponent<StubDialogueRuntime>()
                   ?? DialogueBridge.Instance?.GetComponent<StubDialogueRuntime>()
                   ?? FindFirstObjectByType<StubDialogueRuntime>();
        }

        private void Bind(StubDialogueRuntime runtime)
        {
            if (_runtime == runtime)
            {
                return;
            }

            if (_runtime != null)
            {
                _runtime.BeatShown -= OnBeat;
                _runtime.ConversationEnded -= OnEnded;
            }

            _runtime = runtime;

            if (_runtime != null)
            {
                _runtime.BeatShown += OnBeat;
                _runtime.ConversationEnded += OnEnded;
            }
        }

        private void OnBeat(DialogueBeat beat) => _beat = beat;

        private void OnEnded() => _beat = null;

        private void EnsureStyles()
        {
            if (_stylesReady)
            {
                return;
            }

            _box = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(18, 18, 16, 16)
            };
            _speaker = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                richText = true,
                wordWrap = true
            };
            _body = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                richText = true,
                wordWrap = true
            };
            _roll = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                richText = true,
                wordWrap = true
            };
            _button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true,
                padding = new RectOffset(12, 12, 10, 10)
            };
            _stylesReady = true;
        }

        private void OnGUI()
        {
            if (_beat == null)
            {
                return;
            }

            EnsureStyles();
            GUI.skin.label.richText = true;

            var width = Mathf.Min(720f, Screen.width - 40f);
            var height = Mathf.Min(360f, Screen.height * 0.42f);
            var area = new Rect((Screen.width - width) * 0.5f, Screen.height - height - 24f, width, height);

            GUILayout.BeginArea(area, _box);
            GUILayout.Label(_beat.Speaker, _speaker);
            GUILayout.Space(6);
            GUILayout.Label(_beat.Text, _body);

            if (_beat.Check != null)
            {
                GUILayout.Space(10);
                var colour = _beat.Check.Success ? "#8fe388" : "#e88a8a";
                var verdict = _beat.Check.Success ? "SUCCESS" : "FAILURE";
                GUILayout.Label($"<color={colour}>{verdict}  —  {_beat.Check.Explain()}</color>", _roll);
            }

            GUILayout.FlexibleSpace();

            if (_beat.Choices != null)
            {
                for (var i = 0; i < _beat.Choices.Count; i++)
                {
                    var choice = _beat.Choices[i];
                    var label = choice.prompt;
                    if (choice.requiresSkillCheck)
                    {
                        label += $" ({choice.skill} Check)";
                    }

                    if (GUILayout.Button(label, _button, GUILayout.MinHeight(36)))
                    {
                        _runtime.Choose(i);
                    }

                    GUILayout.Space(4);
                }
            }

            if (_beat.ShowContinue && GUILayout.Button("Continue", _button, GUILayout.MinHeight(36)))
            {
                _runtime.Advance();
            }

            GUILayout.EndArea();
        }
    }
}
