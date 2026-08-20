using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Jitaku.Game.UI
{
    /// <summary>
    /// Full-screen map overlay. Stays on the title scene until the destination is ready,
    /// then lets the load finish. Scene loads wait a frame so the overlay can actually draw.
    /// </summary>
    public class LoadingScreenController : MonoBehaviour
    {
        private const float MinVisibleSeconds = 2f;
        private const float BarCatchUpPerSecond = 1.15f;
        private const float TrackWidth = 720f;
        private const float TrackHeight = 18f;
        private const float TrackPadding = 3f;

        private RectTransform _fillRect;
        private float _fillMaxWidth;
        private string _sceneName;
        private Sprite _whiteSprite;

        public static bool IsLoading { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsLoading = false;
        }

        public static void Load(string sceneName, Sprite background, string flavorText)
        {
            if (IsLoading)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError("[Jitaku] Loading screen has no scene name.");
                return;
            }

            IsLoading = true;
            var go = new GameObject("LoadingScreen");
            var loader = go.AddComponent<LoadingScreenController>();
            loader.Begin(sceneName, background, flavorText);
        }

        private void Begin(string sceneName, Sprite background, string flavorText)
        {
            _sceneName = sceneName;
            BuildUi(background, flavorText);
            StartCoroutine(LoadRoutine());
        }

        private void OnDestroy()
        {
            IsLoading = false;
        }

        private IEnumerator LoadRoutine()
        {
            Debug.Log($"[Jitaku] Loading '{_sceneName}'.");
            yield return null;
            yield return new WaitForEndOfFrame();

            var shownAt = Time.unscaledTime;
            var op = SceneManager.LoadSceneAsync(_sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError($"[Jitaku] Could not start loading '{_sceneName}'. Is it in Build Settings?");
                IsLoading = false;
                Destroy(gameObject);
                yield break;
            }

            op.allowSceneActivation = false;

            var display = 0f;
            SetProgress(0f);

            while (true)
            {
                var actual = op.progress >= 0.9f ? 1f : op.progress / 0.9f;
                display = Mathf.MoveTowards(display, actual, Time.unscaledDeltaTime * BarCatchUpPerSecond);
                SetProgress(display);

                var loaded = op.progress >= 0.9f;
                var barFull = display >= 0.995f;
                var minTime = Time.unscaledTime - shownAt >= MinVisibleSeconds;
                if (loaded && barFull && minTime)
                {
                    break;
                }

                yield return null;
            }

            SetProgress(1f);
            op.allowSceneActivation = true;
            while (!op.isDone)
            {
                yield return null;
            }
        }

        private void SetProgress(float normalized)
        {
            if (_fillRect == null)
            {
                return;
            }

            var size = _fillRect.sizeDelta;
            size.x = _fillMaxWidth * Mathf.Clamp01(normalized);
            _fillRect.sizeDelta = size;
        }

        private void BuildUi(Sprite background, string flavorText)
        {
            _whiteSprite = Sprite.Create(
                Texture2D.whiteTexture,
                new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                new Vector2(0.5f, 0.5f),
                4f);

            var canvas = GameMenuUi.CreateCanvas(transform, 1000);

            var backgroundGo = GameMenuUi.CreateUi("Background", canvas.transform);
            GameMenuUi.StretchFull(backgroundGo.GetComponent<RectTransform>());
            var bg = backgroundGo.AddComponent<Image>();
            bg.sprite = background;
            bg.color = background != null ? Color.white : new Color(0.02f, 0.05f, 0.1f, 1f);
            bg.preserveAspect = true;
            bg.raycastTarget = true;

            if (background == null)
            {
                Debug.LogError("[Jitaku] Loading screen has no background sprite assigned on StartMenu.");
            }

            var plate = GameMenuUi.CreateUi("FlavorPlate", canvas.transform);
            var plateRect = plate.GetComponent<RectTransform>();
            plateRect.anchorMin = new Vector2(0.5f, 0f);
            plateRect.anchorMax = new Vector2(0.5f, 0f);
            plateRect.pivot = new Vector2(0.5f, 0f);
            plateRect.anchoredPosition = new Vector2(0f, 108f);
            plateRect.sizeDelta = new Vector2(980f, 92f);
            var plateImage = plate.AddComponent<Image>();
            plateImage.sprite = _whiteSprite;
            plateImage.color = new Color(0f, 0f, 0f, 0.62f);

            var flavorGo = GameMenuUi.CreateUi("Flavor", plate.transform);
            GameMenuUi.StretchFull(flavorGo.GetComponent<RectTransform>());
            var flavorPad = flavorGo.GetComponent<RectTransform>();
            flavorPad.offsetMin = new Vector2(24f, 10f);
            flavorPad.offsetMax = new Vector2(-24f, -10f);

            var flavor = flavorGo.AddComponent<Text>();
            flavor.font = GameMenuUi.MenuFont();
            flavor.text = flavorText ?? string.Empty;
            flavor.fontSize = 22;
            flavor.alignment = TextAnchor.MiddleCenter;
            flavor.color = Color.white;
            flavor.horizontalOverflow = HorizontalWrapMode.Wrap;
            flavor.verticalOverflow = VerticalWrapMode.Overflow;
            flavor.raycastTarget = false;

            var outline = flavorGo.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 1f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
            outline.useGraphicAlpha = true;

            var shadow = flavorGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
            shadow.effectDistance = new Vector2(3f, -3f);
            shadow.useGraphicAlpha = true;

            var track = GameMenuUi.CreateUi("ProgressTrack", canvas.transform);
            var trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0.5f, 0f);
            trackRect.anchorMax = new Vector2(0.5f, 0f);
            trackRect.pivot = new Vector2(0.5f, 0f);
            trackRect.anchoredPosition = new Vector2(0f, 72f);
            trackRect.sizeDelta = new Vector2(TrackWidth, TrackHeight);

            var trackImage = track.AddComponent<Image>();
            trackImage.sprite = _whiteSprite;
            trackImage.color = new Color(0.05f, 0.08f, 0.12f, 0.88f);

            var fillGo = GameMenuUi.CreateUi("Fill", track.transform);
            _fillRect = fillGo.GetComponent<RectTransform>();
            _fillRect.anchorMin = new Vector2(0f, 0f);
            _fillRect.anchorMax = new Vector2(0f, 1f);
            _fillRect.pivot = new Vector2(0f, 0.5f);
            _fillRect.anchoredPosition = new Vector2(TrackPadding, 0f);
            _fillMaxWidth = TrackWidth - TrackPadding * 2f;
            _fillRect.sizeDelta = new Vector2(0f, -TrackPadding * 2f);

            var fill = fillGo.AddComponent<Image>();
            fill.sprite = _whiteSprite;
            fill.color = GameMenuUi.LabelColor;
            fill.raycastTarget = false;
        }
    }
}
