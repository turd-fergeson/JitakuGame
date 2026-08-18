using System;
using System.Collections.Generic;
using Jitaku.Rules.Core;
using UnityEngine;

namespace Jitaku.Game.Data
{
    [Serializable]
    public class HotspotDefinition
    {
        [Tooltip("Stable id. Referenced by articy and by save data, so never rename it casually.")]
        public string hotspotId = string.Empty;

        public string displayName = "Hotspot";
        public Vector3 worldPosition;
        public float interactionRadius = 1.5f;

        [Tooltip("Articy/Dialogue System conversation title started on interaction.")]
        public string conversationTitle = string.Empty;

        [Header("Passive reactivity (optional)")]
        [Tooltip("When set, the world volunteers information if the party's passive score meets the DC.")]
        public bool usePassiveCheck;
        public Skill passiveSkill = Skill.Perception;
        public int passiveDifficultyClass = 12;
        public string passiveConversationTitle = string.Empty;
    }

    /// <summary>
    /// An overworld location. Deliberately grid-free: composition is whatever reads well,
    /// and movement runs on a NavMesh baked over the blockout. Only combat arenas
    /// (CombatArenaDefinition) care about cells.
    /// </summary>
    [CreateAssetMenu(menuName = "Jitaku/Location Definition", fileName = "NewLocation")]
    public class LocationDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string locationId = string.Empty;
        [SerializeField] private string displayName = "Unnamed location";
        [SerializeField] private string sceneName = string.Empty;

        [Header("Art")]
        [Tooltip("Painted isometric backdrop, if this location is 2D art rather than a blockout.")]
        [SerializeField] private Texture2D backgroundArt;

        [Tooltip("3D blockout or set dressing prefab, if this location is built in ProBuilder.")]
        [SerializeField] private GameObject blockoutPrefab;

        [Header("Camera framing")]
        [SerializeField] private Vector3 cameraPosition = new Vector3(10f, 10f, -10f);
        [SerializeField] private Vector3 cameraEuler = new Vector3(30f, -45f, 0f);
        [SerializeField] private float orthographicSize = 8f;

        [Header("Audio")]
        [SerializeField] private AudioClip ambientLoop;
        [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.5f;

        [Header("Content")]
        [SerializeField] private Vector3 playerSpawn = Vector3.zero;
        [SerializeField] private List<HotspotDefinition> hotspots = new List<HotspotDefinition>();

        [Tooltip("Encounters that can trigger here. Story state decides whether they actually do.")]
        [SerializeField] private List<EncounterDefinition> possibleEncounters = new List<EncounterDefinition>();

        public string LocationId => string.IsNullOrWhiteSpace(locationId) ? name : locationId;
        public string DisplayName => displayName;
        public string SceneName => sceneName;
        public Texture2D BackgroundArt => backgroundArt;
        public GameObject BlockoutPrefab => blockoutPrefab;
        public Vector3 CameraPosition => cameraPosition;
        public Quaternion CameraRotation => Quaternion.Euler(cameraEuler);
        public float OrthographicSize => orthographicSize;
        public AudioClip AmbientLoop => ambientLoop;
        public float AmbientVolume => ambientVolume;
        public Vector3 PlayerSpawn => playerSpawn;
        public IReadOnlyList<HotspotDefinition> Hotspots => hotspots;
        public IReadOnlyList<EncounterDefinition> PossibleEncounters => possibleEncounters;

        private void OnValidate()
        {
            for (var i = 0; i < hotspots.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(hotspots[i].hotspotId))
                {
                    hotspots[i].hotspotId = $"{LocationId}_hotspot_{i:00}";
                }
            }
        }
    }
}
