using System;
using System.Collections;
using System.Collections.Generic;
using Jitaku.Rules.Encounters;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Jitaku.Game.Bootstrap
{
    /// <summary>
    /// The only bridge between the overworld and a combat arena. The arena is loaded
    /// additively and the overworld is deactivated rather than unloaded, so world state
    /// survives the round trip untouched and the return is instant.
    ///
    /// The handoff itself is just an EncounterRequest in and an EncounterResult out.
    /// </summary>
    [DisallowMultipleComponent]
    public class EncounterTransition : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float initiativeCardSeconds = 1.2f;

        private readonly List<GameObject> _deactivatedWorldObjects = new List<GameObject>();
        private string _arenaSceneName;
        private Scene _worldScene;

        public static EncounterTransition Instance { get; private set; }

        /// <summary>Set before the arena scene loads; the arena's runner picks it up on Start.</summary>
        public static EncounterRequest PendingRequest { get; private set; }

        public static EncounterResult LastResult { get; private set; }

        public bool InCombat { get; private set; }

        public event Action<EncounterRequest> EncounterStarting;
        public event Action<EncounterResult> EncounterFinished;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Begin(EncounterRequest request, string arenaSceneName)
        {
            if (InCombat)
            {
                Debug.LogWarning("[Jitaku] An encounter is already running; ignoring the new request.");
                return;
            }

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (string.IsNullOrWhiteSpace(arenaSceneName))
            {
                Debug.LogError($"[Jitaku] Encounter '{request.EncounterId}' has no arena scene to load.");
                return;
            }

            StartCoroutine(BeginRoutine(request, arenaSceneName));
        }

        private IEnumerator BeginRoutine(EncounterRequest request, string arenaSceneName)
        {
            InCombat = true;
            PendingRequest = request;
            _arenaSceneName = arenaSceneName;
            _worldScene = SceneManager.GetActiveScene();

            EncounterStarting?.Invoke(request);

            if (initiativeCardSeconds > 0f)
            {
                yield return new WaitForSeconds(initiativeCardSeconds);
            }

            var load = SceneManager.LoadSceneAsync(arenaSceneName, LoadSceneMode.Additive);
            if (load == null)
            {
                Debug.LogError($"[Jitaku] Arena scene '{arenaSceneName}' is missing from the build settings.");
                InCombat = false;
                yield break;
            }

            while (!load.isDone)
            {
                yield return null;
            }

            DeactivateWorld();

            var arenaScene = SceneManager.GetSceneByName(arenaSceneName);
            if (arenaScene.IsValid())
            {
                SceneManager.SetActiveScene(arenaScene);
            }
        }

        /// <summary>Called by the arena's EncounterRunner when the fight resolves.</summary>
        public void Complete(EncounterResult result)
        {
            if (!InCombat)
            {
                return;
            }

            StartCoroutine(CompleteRoutine(result));
        }

        private IEnumerator CompleteRoutine(EncounterResult result)
        {
            LastResult = result;

            if (GameSession.Instance != null)
            {
                GameSession.Instance.ApplyEncounterResult(result);
            }

            if (!string.IsNullOrWhiteSpace(_arenaSceneName))
            {
                var arenaScene = SceneManager.GetSceneByName(_arenaSceneName);
                if (arenaScene.IsValid() && arenaScene.isLoaded)
                {
                    var unload = SceneManager.UnloadSceneAsync(arenaScene);
                    while (unload != null && !unload.isDone)
                    {
                        yield return null;
                    }
                }
            }

            if (_worldScene.IsValid() && _worldScene.isLoaded)
            {
                SceneManager.SetActiveScene(_worldScene);
            }

            ReactivateWorld();

            PendingRequest = null;
            _arenaSceneName = null;
            InCombat = false;

            EncounterFinished?.Invoke(result);
        }

        private void DeactivateWorld()
        {
            _deactivatedWorldObjects.Clear();

            if (!_worldScene.IsValid() || !_worldScene.isLoaded)
            {
                return;
            }

            foreach (var root in _worldScene.GetRootGameObjects())
            {
                if (root == gameObject || !root.activeSelf)
                {
                    continue;
                }

                root.SetActive(false);
                _deactivatedWorldObjects.Add(root);
            }
        }

        private void ReactivateWorld()
        {
            foreach (var root in _deactivatedWorldObjects)
            {
                if (root != null)
                {
                    root.SetActive(true);
                }
            }

            _deactivatedWorldObjects.Clear();
        }
    }
}
