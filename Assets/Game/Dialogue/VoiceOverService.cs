using UnityEngine;

namespace Jitaku.Game.Dialogue
{
    /// <summary>
    /// Resolves a line's entrytag to its recorded clip. Swapping this for an Addressables
    /// implementation is the one change needed when VO outgrows Resources - see
    /// docs/design/vo-pipeline.md.
    /// </summary>
    public interface IVoiceOverResolver
    {
        AudioClip Resolve(string entrytag);
    }

    /// <summary>
    /// Loads clips from any Resources folder by entrytag filename.
    /// </summary>
    public class ResourcesVoiceOverResolver : IVoiceOverResolver
    {
        private const string Folder = "VO/";

        public AudioClip Resolve(string entrytag)
        {
            if (string.IsNullOrWhiteSpace(entrytag))
            {
                return null;
            }

            return Resources.Load<AudioClip>(entrytag) ?? Resources.Load<AudioClip>(Folder + entrytag);
        }
    }

    /// <summary>
    /// Plays voiceover by entrytag when a spoken dialogue line starts.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class VoiceOverService : MonoBehaviour
    {
        [SerializeField] private bool warnOnMissingClip = true;

        private AudioSource _source;
        private IVoiceOverResolver _resolver;
        private bool _bound;
        private string _lastPlayed;
        private int _lastPlayedFrame = -1;

        public static VoiceOverService Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.mute = false;
            _source.volume = 1f;
            _resolver = new ResourcesVoiceOverResolver();

            if (FindFirstObjectByType<AudioListener>() == null && Camera.main != null)
            {
                Camera.main.gameObject.AddComponent<AudioListener>();
                Debug.Log("[Jitaku] Added AudioListener to Main Camera so VO can be heard.");
            }
        }

        private void Start()
        {
            var probe = _resolver.Resolve("conv_dockyard_watchman_3");
            Debug.Log(probe != null
                ? "[Jitaku] VO clip conv_dockyard_watchman_3 is imported and loadable."
                : "[Jitaku] VO clip conv_dockyard_watchman_3 was not found in Resources. Select the wav in Project and click Reimport.");
            TryBind();
        }

        private void Update()
        {
            if (!_bound)
            {
                TryBind();
            }
        }

        private void OnDestroy()
        {
            Unbind();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void UseResolver(IVoiceOverResolver resolver)
        {
            if (resolver != null)
            {
                _resolver = resolver;
            }
        }

        /// <summary>Returns the clip length in seconds, or 0 when there is no recording yet.</summary>
        public float Play(string entrytag)
        {
            if (string.IsNullOrWhiteSpace(entrytag))
            {
                return 0f;
            }

            if (_lastPlayedFrame == Time.frameCount && _lastPlayed == entrytag)
            {
                return _source != null && _source.clip != null ? _source.clip.length : 0f;
            }

            var clip = _resolver?.Resolve(entrytag);
            _lastPlayed = entrytag;
            _lastPlayedFrame = Time.frameCount;

            if (clip == null)
            {
                if (warnOnMissingClip)
                {
                    Debug.Log($"[Jitaku] No VO clip for entrytag '{entrytag}' yet.");
                }

                return 0f;
            }

            if (_source == null)
            {
                Debug.LogError("[Jitaku] VoiceOverService has no AudioSource.");
                return 0f;
            }

            _source.Stop();
            _source.clip = clip;
            _source.spatialBlend = 0f;
            _source.Play();
            Debug.Log($"[Jitaku] Playing VO '{entrytag}' ({clip.length:0.0}s).");
            return clip.length;
        }

        public void Stop() => _source.Stop();

        private void TryBind()
        {
#if DIALOGUE_SYSTEM_PRESENT
            if (_bound || PixelCrushers.DialogueSystem.DialogueManager.instance == null)
            {
                return;
            }

            var manager = PixelCrushers.DialogueSystem.DialogueManager.instance;
            manager.conversationLinePrepared -= OnDialogueLine;
            manager.conversationLinePrepared += OnDialogueLine;
            _bound = true;
            Debug.Log("[Jitaku] Voiceover is hooked to dialogue lines.");
#endif
        }

        private void Unbind()
        {
#if DIALOGUE_SYSTEM_PRESENT
            if (!_bound || PixelCrushers.DialogueSystem.DialogueManager.instance == null)
            {
                return;
            }

            PixelCrushers.DialogueSystem.DialogueManager.instance.conversationLinePrepared -= OnDialogueLine;
            _bound = false;
#endif
        }

#if DIALOGUE_SYSTEM_PRESENT
        private void OnDialogueLine(PixelCrushers.DialogueSystem.Subtitle subtitle)
        {
            if (subtitle?.dialogueEntry == null || string.IsNullOrWhiteSpace(subtitle.dialogueEntry.DialogueText))
            {
                return;
            }

            var tag = subtitle.entrytag;
            if (string.IsNullOrWhiteSpace(tag))
            {
                Debug.Log("[Jitaku] Spoken line had no entrytag; cannot play VO.");
                return;
            }

            Play(tag);
        }
#endif
    }
}
