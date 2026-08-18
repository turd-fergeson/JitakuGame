using System.Collections.Generic;
using Jitaku.Game.Bootstrap;
using Jitaku.Game.Data;
using Jitaku.Rules.Encounters;
using UnityEngine;

namespace Jitaku.Game.Exploration
{
    /// <summary>
    /// Applies a LocationDefinition to the scene it sits in, and owns the one call that
    /// starts a fight. Encounters are triggered from story state, never from walking into
    /// a trigger volume, which is what keeps the narrative in charge of the tactical layer.
    /// </summary>
    [DisallowMultipleComponent]
    public class LocationRuntime : MonoBehaviour
    {
        [SerializeField] private LocationDefinition definition;
        [SerializeField] private Camera isometricCamera;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private Transform playerRoot;

        public LocationDefinition Definition => definition;

        private void OnEnable()
        {
            if (!Application.isPlaying || definition == null)
            {
                return;
            }

            ApplyCamera();
        }

        private void Start()
        {
            if (definition == null)
            {
                Debug.LogError("[Jitaku] LocationRuntime has no LocationDefinition assigned.", this);
                return;
            }

            if (!Application.isPlaying)
            {
                return;
            }

            ApplyAmbientAudio();
            PlacePlayer();

            var session = GameSession.Instance;
            if (session != null)
            {
                session.CurrentLocationId = definition.LocationId;
                session.World.MarkVisited(definition.LocationId);
            }
        }

        private void ApplyCamera()
        {
            if (isometricCamera == null)
            {
                isometricCamera = Camera.main;
            }

            if (isometricCamera == null)
            {
                return;
            }

            isometricCamera.orthographic = true;
            isometricCamera.orthographicSize = definition.OrthographicSize;
            isometricCamera.transform.SetPositionAndRotation(definition.CameraPosition, definition.CameraRotation);
        }

        private void ApplyAmbientAudio()
        {
            if (ambientSource == null || definition.AmbientLoop == null)
            {
                return;
            }

            ambientSource.clip = definition.AmbientLoop;
            ambientSource.volume = definition.AmbientVolume;
            ambientSource.loop = true;
            ambientSource.Play();
        }

        private void PlacePlayer()
        {
            // Returning from a save or an arena should not teleport the party back to the
            // entrance, so the authored spawn only applies on a first visit.
            var session = GameSession.Instance;
            var firstVisit = session == null || !session.World.HasVisited(definition.LocationId);

            if (playerRoot != null && firstVisit)
            {
                playerRoot.position = definition.PlayerSpawn;
            }
        }

        /// <summary>
        /// Hands off to the arena. Surprise and formation are decided by whatever happened
        /// in dialogue, so a good Insight check really does mean a better opening position.
        /// </summary>
        public void TriggerEncounter(
            EncounterDefinition encounter,
            StartingFormation formation = StartingFormation.Standard,
            IEnumerable<string> surprised = null)
        {
            if (encounter == null)
            {
                Debug.LogError("[Jitaku] TriggerEncounter called with no encounter.", this);
                return;
            }

            if (encounter.Arena == null || string.IsNullOrWhiteSpace(encounter.Arena.SceneName))
            {
                Debug.LogError($"[Jitaku] Encounter '{encounter.EncounterId}' has no arena scene.", this);
                return;
            }

            var session = GameSession.Instance;
            var transition = EncounterTransition.Instance;

            if (session == null || transition == null)
            {
                Debug.LogError("[Jitaku] A GameSession and an EncounterTransition must be in the scene to start combat.");
                return;
            }

            var request = encounter.BuildRequest(
                session.BuildPartySpecs(),
                definition != null ? definition.LocationId : string.Empty,
                formation,
                surprised);

            transition.Begin(request, encounter.Arena.SceneName);
        }
    }
}
