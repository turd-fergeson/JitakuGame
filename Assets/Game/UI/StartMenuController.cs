using UnityEngine;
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
        [SerializeField] private Sprite loadingBackground;
        [SerializeField] private string startSceneName = "Location_dockyard";
        [SerializeField, TextArea(3, 6)]
        private string loadingFlavorText =
            "Loxodonta is a chiefdom built entirely without walls, as its tribespeople believe that the wild is not something you should ever be separated from.";

        private GameObject _buttons;
        private Image _backgroundImage;

        private void Awake()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            GameMenuUi.EnsureEventSystem();
            BuildUi();
        }

        public void StartGame()
        {
            if (string.IsNullOrWhiteSpace(startSceneName))
            {
                Debug.LogError("[Jitaku] Start menu has no start scene name.");
                return;
            }

            if (LoadingScreenController.IsLoading)
            {
                return;
            }

            if (_buttons != null)
            {
                _buttons.SetActive(false);
            }

            if (_backgroundImage != null && loadingBackground != null)
            {
                _backgroundImage.sprite = loadingBackground;
            }

            LoadingScreenController.Load(startSceneName, loadingBackground, loadingFlavorText);
        }

        public void OpenSettings()
        {
        }

        private void BuildUi()
        {
            var canvas = GameMenuUi.CreateCanvas(transform, 0);

            var backgroundGo = GameMenuUi.CreateUi("Background", canvas.transform);
            GameMenuUi.StretchFull(backgroundGo.GetComponent<RectTransform>());

            var image = backgroundGo.AddComponent<Image>();
            image.sprite = background;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;

            _backgroundImage = image;

            var panel = GameMenuUi.CreateUi("Buttons", canvas.transform);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(72f, 0f);
            rect.sizeDelta = new Vector2(360f, 160f);

            _buttons = panel;

            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(0, 0, 0, 0);

            GameMenuUi.AddMenuButton(panel.transform, "Start", StartGame);
            GameMenuUi.AddMenuButton(panel.transform, "Settings", OpenSettings);
        }
    }
}
