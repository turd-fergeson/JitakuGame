using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Jitaku.Game.UI
{
    /// <summary>
    /// ESC pause overlay for gameplay scenes. Created automatically so new locations
    /// get it without a scene hookup. Hidden on the title screen.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private string mainMenuSceneName = "StartMenu";

        private GameObject _panel;

        public static PauseMenuController Instance { get; private set; }

        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            IsOpen = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (IsTitleScene(scene))
            {
                if (Instance != null)
                {
                    Instance.Close();
                    Destroy(Instance.gameObject);
                }

                return;
            }

            if (mode == LoadSceneMode.Additive || Instance != null)
            {
                return;
            }

            var go = new GameObject("PauseMenu");
            go.AddComponent<PauseMenuController>();
        }

        private static bool IsTitleScene(Scene scene)
        {
            return scene.name == "StartMenu"
                   || Object.FindAnyObjectByType<StartMenuController>() != null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            GameMenuUi.EnsureEventSystem();
            BuildUi();
            Close();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Close();
            }
        }

        private void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape) && !LoadingScreenController.IsLoading)
            {
                if (IsOpen)
                {
                    Close();
                }
                else
                {
                    Open();
                }
            }
#endif
        }

        public void Open()
        {
            IsOpen = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (_panel != null)
            {
                _panel.SetActive(true);
            }

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        public void Close()
        {
            IsOpen = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        public void GoToMainMenu()
        {
            var title = mainMenuSceneName;
            Close();
            DestroyPersistentObjects();
            SceneManager.LoadScene(title);
        }

        public void OpenSettings()
        {
        }

        private void BuildUi()
        {
            var canvas = GameMenuUi.CreateCanvas(transform, 500);
            _panel = canvas.gameObject;

            var dim = GameMenuUi.CreateUi("Dimmer", _panel.transform);
            GameMenuUi.StretchFull(dim.GetComponent<RectTransform>());
            var dimImage = dim.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.62f);
            dimImage.raycastTarget = true;

            var box = GameMenuUi.CreateUi("Panel", _panel.transform);
            var boxRect = box.GetComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.anchoredPosition = Vector2.zero;
            boxRect.sizeDelta = new Vector2(420f, 240f);

            var boxImage = box.AddComponent<Image>();
            boxImage.color = new Color(0.06f, 0.05f, 0.04f, 0.92f);

            var layout = box.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.padding = new RectOffset(28, 28, 24, 24);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var titleGo = GameMenuUi.CreateUi("Title", box.transform);
            var titleLayout = titleGo.AddComponent<LayoutElement>();
            titleLayout.minHeight = 48f;
            titleLayout.preferredHeight = 48f;
            var title = titleGo.AddComponent<Text>();
            title.font = GameMenuUi.MenuFont();
            title.text = "Paused";
            title.fontSize = 36;
            title.fontStyle = FontStyle.Bold;
            title.alignment = TextAnchor.MiddleCenter;
            title.color = GameMenuUi.LabelColor;
            title.raycastTarget = false;

            GameMenuUi.AddMenuButton(box.transform, "Main Menu", GoToMainMenu);
            GameMenuUi.AddMenuButton(box.transform, "Settings", OpenSettings);
        }

        private static void DestroyPersistentObjects()
        {
            var marker = new GameObject("__ClearPersistent");
            DontDestroyOnLoad(marker);
            foreach (var root in marker.scene.GetRootGameObjects())
            {
                if (root == marker)
                {
                    continue;
                }

                DestroyImmediate(root);
            }

            DestroyImmediate(marker);
        }
    }
}
