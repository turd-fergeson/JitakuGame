using System.IO;
using Jitaku.Game.Bootstrap;
using Jitaku.Game.Combat;
using Jitaku.Game.Data;
using Jitaku.Game.Dialogue;
using Jitaku.Game.Exploration;
using Jitaku.Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Jitaku.Editor
{
    /// <summary>
    /// Scaffolds an overworld location: the definition asset, the scene, an orthographic
    /// camera, a NavMesh-driven player, the persistent session objects, and empty hotspots.
    ///
    /// The point is that adding the twentieth location costs the same as the second. Note
    /// there is no grid anywhere in here - overworld composition is unconstrained, and only
    /// combat arenas are cell-aligned.
    /// </summary>
    public class LocationSceneTool : EditorWindow
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string DataFolder = "Assets/Data/Locations";

        private string _locationId = "location_dockyard";
        private string _displayName = "The Dockyard";
        private int _hotspotCount = 3;
        private bool _addGroundPlane = true;
        private float _groundSize = 30f;

        [MenuItem("Jitaku/Location Tool", priority = 10)]
        public static void Open() => GetWindow<LocationSceneTool>("Location Tool");

        [MenuItem("Jitaku/Add Placeholder Body to Selected Hotspot", priority = 11)]
        public static void AddPlaceholderBodyToSelection()
        {
            var hotspot = Selection.activeGameObject?.GetComponent<InteractionHotspot>();
            if (hotspot == null)
            {
                EditorUtility.DisplayDialog(
                    "No hotspot selected",
                    "Select a Hotspot in the Hierarchy first (Hotspots > Hotspot_00), then run this again.",
                    "OK");
                return;
            }

            if (hotspot.transform.Find("Placeholder") != null)
            {
                EditorUtility.DisplayDialog(
                    "Already has a body",
                    $"{hotspot.name} already has a Placeholder child.",
                    "OK");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(hotspot.gameObject, "Add hotspot placeholder");
            AddPlaceholderBody(hotspot.transform);
            EditorSceneManager.MarkSceneDirty(hotspot.gameObject.scene);
        }

        [MenuItem("Jitaku/Add Placeholder Body to Selected Hotspot", true)]
        private static bool AddPlaceholderBodyToSelectionValidate() =>
            Selection.activeGameObject != null;

        private void OnGUI()
        {
            EditorGUILayout.LabelField("New overworld location", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Creates a LocationDefinition and a matching scene. Overworld locations have no grid: " +
                "movement runs on a NavMesh baked over the blockout.",
                MessageType.Info);

            _locationId = EditorGUILayout.TextField("Location id", _locationId);
            _displayName = EditorGUILayout.TextField("Display name", _displayName);
            _hotspotCount = EditorGUILayout.IntSlider("Empty hotspots", _hotspotCount, 0, 12);
            _addGroundPlane = EditorGUILayout.Toggle("Add placeholder ground", _addGroundPlane);

            using (new EditorGUI.DisabledScope(!_addGroundPlane))
            {
                _groundSize = EditorGUILayout.Slider("Ground size", _groundSize, 5f, 100f);
            }

            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_locationId)))
            {
                if (GUILayout.Button("Create location", GUILayout.Height(30)))
                {
                    Create();
                }
            }
        }

        private void Create()
        {
            var sceneName = SceneNameFor(_locationId);
            var scenePath = Path.Combine(ScenesFolder, sceneName + ".unity").Replace('\\', '/');

            if (File.Exists(scenePath)
                && !EditorUtility.DisplayDialog("Scene exists", $"{scenePath} already exists. Overwrite it?", "Overwrite", "Cancel"))
            {
                return;
            }

            var definition = CreateDefinitionAsset(sceneName);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = BuildCamera();
            var player = BuildPlayer(camera);
            BuildSessionObjects();

            if (_addGroundPlane)
            {
                BuildGround();
            }

            var hotspotRoot = new GameObject("Hotspots");
            for (var i = 0; i < _hotspotCount; i++)
            {
                BuildHotspot(hotspotRoot.transform, i);
            }

            var runtime = new GameObject("LocationRuntime").AddComponent<LocationRuntime>();
            AssignSerialized(runtime, "definition", definition);
            AssignSerialized(runtime, "isometricCamera", camera);
            AssignSerialized(runtime, "playerRoot", player.transform);

            var ambient = new GameObject("Ambience").AddComponent<AudioSource>();
            ambient.loop = true;
            ambient.playOnAwake = false;
            AssignSerialized(runtime, "ambientSource", ambient);

            Directory.CreateDirectory(ScenesFolder);
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();

            Debug.Log(
                $"[Jitaku] Created {scenePath} and its LocationDefinition.\n" +
                "Next: add a NavMeshSurface to the ground (AI Navigation package) and bake, " +
                "then add the scene to Build Settings.");

            Selection.activeObject = definition;
        }

        private LocationDefinition CreateDefinitionAsset(string sceneName)
        {
            Directory.CreateDirectory(DataFolder);

            var definition = CreateInstance<LocationDefinition>();
            var path = AssetDatabase.GenerateUniqueAssetPath($"{DataFolder}/{_locationId}.asset");

            AssetDatabase.CreateAsset(definition, path);

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("locationId").stringValue = _locationId;
            serialized.FindProperty("displayName").stringValue = _displayName;
            serialized.FindProperty("sceneName").stringValue = sceneName;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<LocationDefinition>(path);
        }

        private static Camera BuildCamera()
        {
            var camera = new GameObject("IsometricCamera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.transform.SetPositionAndRotation(new Vector3(10f, 10f, -10f), Quaternion.Euler(30f, -45f, 0f));
            camera.tag = "MainCamera";
            camera.gameObject.AddComponent<AudioListener>();

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            return camera;
        }

        private static GameObject BuildPlayer(Camera camera)
        {
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.position = new Vector3(0f, 1f, 0f);

            var agent = player.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 2f;
            agent.speed = 3.5f;
            agent.angularSpeed = 720f;
            agent.acceleration = 30f;
            agent.stoppingDistance = 0.2f;

            var controller = player.AddComponent<ClickToMoveController>();
            AssignSerialized(controller, "isometricCamera", camera);

            return player;
        }

        private static void BuildSessionObjects()
        {
            var session = new GameObject("GameSession");
            session.AddComponent<GameSession>();
            session.AddComponent<EncounterTransition>();
            session.AddComponent<DialogueBridge>();
            session.AddComponent<StubDialogueRuntime>();
            session.AddComponent<DialogueView>();
            session.AddComponent<RollReadout>();

            var voice = new GameObject("VoiceOver");
            voice.AddComponent<AudioSource>();
            voice.AddComponent<VoiceOverService>();
            voice.transform.SetParent(session.transform);
        }

        private void BuildGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground (placeholder - replace with blockout or painted art)";
            ground.transform.localScale = new Vector3(_groundSize / 10f, 1f, _groundSize / 10f);
        }

        private void BuildHotspot(Transform parent, int index)
        {
            var hotspot = new GameObject($"Hotspot_{index:00}");
            hotspot.transform.SetParent(parent);
            hotspot.transform.position = new Vector3(index * 3f - 3f, 0f, 4f);

            var collider = hotspot.AddComponent<SphereCollider>();
            collider.radius = 0.75f;
            collider.isTrigger = true;

            AddPlaceholderBody(hotspot.transform);

            hotspot.AddComponent<PersistentId>();
            var component = hotspot.AddComponent<InteractionHotspot>();
            AssignSerialized(component, "hotspotId", $"{_locationId}_hotspot_{index:00}");
        }

        private static void AddPlaceholderBody(Transform parent)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Placeholder";
            body.transform.SetParent(parent, worldPositionStays: false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(0.7f, 1f, 0.7f);

            var bodyCollider = body.GetComponent<Collider>();
            if (bodyCollider != null)
            {
                bodyCollider.isTrigger = true;
            }
        }

        /// <summary>
        /// Ids already carry their kind, so "location_dockyard" becomes "Location_dockyard"
        /// rather than "Location_location_dockyard".
        /// </summary>
        private static string SceneNameFor(string locationId)
        {
            const string prefix = "location_";
            var bare = locationId.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)
                ? locationId.Substring(prefix.Length)
                : locationId;

            return $"Location_{bare}";
        }

        private static void AssignSerialized(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);

            if (property == null)
            {
                Debug.LogWarning($"[Jitaku] '{propertyName}' not found on {target.GetType().Name}.");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // A silently unassigned reference costs more to diagnose in the inspector than it
            // does to check here.
            if (new SerializedObject(target).FindProperty(propertyName).objectReferenceValue == null
                && value != null)
            {
                Debug.LogError(
                    $"[Jitaku] Failed to assign '{propertyName}' on {target.GetType().Name}; "
                    + $"set it to '{value.name}' by hand in the inspector.", target);
            }
        }

        private static void AssignSerialized(Object target, string propertyName, string value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);

            if (property == null)
            {
                Debug.LogWarning($"[Jitaku] '{propertyName}' not found on {target.GetType().Name}.");
                return;
            }

            property.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
