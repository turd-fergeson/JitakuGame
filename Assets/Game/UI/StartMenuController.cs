using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Jitaku.Game.UI
{
    /// <summary>
    /// Title screen: full-screen splash, Start loads the current overworld scene,
    /// Settings is a stub until that panel exists.
    /// </summary>
    public class StartMenuController : MonoBehaviour
    {
        [SerializeField] private Sprite background;
        [SerializeField] private string startSceneName = "Location_dockyard";

        private static readonly Color ButtonFace = new Color(0.08f, 0.06f, 0.05f, 0.82f);
        private static readonly Color LabelColor = new Color(0.93f, 0.86f, 0.68f, 1f);

        private void Awake()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            EnsureEventSystem();
            BuildUi();
        }

        public void StartGame()
        {
            if (string.IsNullOrWhiteSpace(startSceneName))
            {
                Debug.LogError("[Jitaku] Start menu has no start scene name.");
                return;
            }

            SceneManager.LoadScene(startSceneName);
        }

        public void OpenSettings()
        {
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            BuildBackground(canvasGo.transform);
            BuildButtons(canvasGo.transform);
        }

        private void BuildBackground(Transform parent)
        {
            var go = CreateUi("Background", parent);
            var rect = go.GetComponent<RectTransform>();
            StretchFull(rect);

            var image = go.AddComponent<Image>();
            image.sprite = background;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private void BuildButtons(Transform parent)
        {
            var panel = CreateUi("Buttons", parent);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 72f);
            rect.sizeDelta = new Vector2(420f, 160f);

            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(0, 0, 0, 0);

            AddMenuButton(panel.transform, "Start", StartGame);
            AddMenuButton(panel.transform, "Settings", OpenSettings);
        }

        private static void AddMenuButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateUi(label + "Button", parent);
            var image = go.AddComponent<Image>();
            image.color = ButtonFace;

            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = 58f;
            layout.preferredHeight = 58f;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.2f, 1.05f, 1f);
            colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            colors.selectedColor = new Color(1.35f, 1.2f, 1.05f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            var labelGo = CreateUi("Label", go.transform);
            StretchFull(labelGo.GetComponent<RectTransform>());

            var text = labelGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                        ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = label;
            text.fontSize = 34;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = LabelColor;
            text.raycastTarget = false;

            var outline = labelGo.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.25f, -1.25f);
        }

        private static GameObject CreateUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }
    }
}
