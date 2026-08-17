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
    /// Loads from Assets/Audio/VO/Resources/VO/&lt;entrytag&gt;.wav. Fine for a vertical slice;
    /// move to Addressables before the script grows past a few hundred lines, because
    /// everything under a Resources folder is loaded into memory at startup.
    /// </summary>
    public class ResourcesVoiceOverResolver : IVoiceOverResolver
    {
        private const string Folder = "VO/";

        public AudioClip Resolve(string entrytag) =>
            string.IsNullOrWhiteSpace(entrytag) ? null : Resources.Load<AudioClip>(Folder + entrytag);
    }

    /// <summary>
    /// Plays voiceover by entrytag. Dialogue System does this automatically once installed
    /// (filename matches the line's entrytag, so no per-line wiring); this service covers
    /// the stub runtime and any bespoke playback such as barks.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class VoiceOverService : MonoBehaviour
    {
        [SerializeField] private bool warnOnMissingClip = true;

        private AudioSource _source;
        private IVoiceOverResolver _resolver;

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
            _resolver = new ResourcesVoiceOverResolver();
        }

        private void OnDestroy()
        {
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
            var clip = _resolver?.Resolve(entrytag);

            if (clip == null)
            {
                if (warnOnMissingClip && !string.IsNullOrWhiteSpace(entrytag))
                {
                    Debug.Log($"[Jitaku] No VO clip for entrytag '{entrytag}' yet.");
                }

                return 0f;
            }

            _source.Stop();
            _source.clip = clip;
            _source.Play();
            return clip.length;
        }

        public void Stop() => _source.Stop();
    }
}
