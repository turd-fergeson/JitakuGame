using System.IO;
using Jitaku.Game.Combat;
using Jitaku.Game.Data;
using Jitaku.Rules.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jitaku.Editor
{
    /// <summary>
    /// Scaffolds a combat arena: the definition asset, a grid-aligned scene, spawn zones,
    /// and a runner with the debug console attached so the fight is playable immediately.
    ///
    /// One cell is 5 feet. The scene's floor is snapped to that grid, so ProBuilder blockout
    /// on top of it stays aligned as long as grid snapping matches the cell size.
    /// </summary>
    public class ArenaSceneTool : EditorWindow
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string DataFolder = "Assets/Data/Arenas";

        private string _arenaId = "arena_dockyard";
        private string _displayName = "Dockyard";
        private string _biomeTag = "dockyard";
        private int _width = 12;
        private int _height = 12;
        private float _cellWorldSize = 1f;
        private int _partySlots = 4;
        private int _enemySlots = 4;

        [MenuItem("Jitaku/Arena Tool", priority = 11)]
        public static void Open() => GetWindow<ArenaSceneTool>("Arena Tool");

        private void OnGUI()
        {
            EditorGUILayout.LabelField("New combat arena", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "One cell is 5 ft. Set the scene view grid snap to the cell size before blocking out " +
                "geometry, and the arena stays aligned for free.",
                MessageType.Info);

            _arenaId = EditorGUILayout.TextField("Arena id", _arenaId);
            _displayName = EditorGUILayout.TextField("Display name", _displayName);
            _biomeTag = EditorGUILayout.TextField("Biome tag", _biomeTag);

            EditorGUILayout.Space();
            _width = EditorGUILayout.IntSlider("Width (cells)", _width, 4, 40);
            _height = EditorGUILayout.IntSlider("Height (cells)", _height, 4, 40);
            _cellWorldSize = EditorGUILayout.Slider("World units per cell", _cellWorldSize, 0.25f, 4f);

            EditorGUILayout.Space();
            _partySlots = EditorGUILayout.IntSlider("Party spawn slots", _partySlots, 1, 8);
            _enemySlots = EditorGUILayout.IntSlider("Enemy spawn slots", _enemySlots, 1, 12);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(
                $"Playable area: {_width * GridPosition.FeetPerCell} ft x {_height * GridPosition.FeetPerCell} ft",
                EditorStyles.miniLabel);

            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_arenaId)))
            {
                if (GUILayout.Button("Create arena", GUILayout.Height(30)))
                {
                    Create();
                }
            }
        }

        private void Create()
        {
            var sceneName = SceneNameFor(_arenaId);
            var scenePath = Path.Combine(ScenesFolder, sceneName + ".unity").Replace('\\', '/');

            if (File.Exists(scenePath)
                && !EditorUtility.DisplayDialog("Scene exists", $"{scenePath} already exists. Overwrite it?", "Overwrite", "Cancel"))
            {
                return;
            }

            var definition = CreateDefinitionAsset(sceneName);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = BuildCamera(definition);
            BuildFloor(definition);

            var gizmo = new GameObject("ArenaGrid").AddComponent<ArenaGridGizmo>();
            AssignSerialized(gizmo, "arena", definition);

            var runnerObject = new GameObject("EncounterRunner");
            var runner = runnerObject.AddComponent<EncounterRunner>();
            runnerObject.AddComponent<CombatDebugConsole>();
            AssignSerialized(runner, "arena", definition);
            AssignSerialized(runner, "arenaCamera", camera);

            Directory.CreateDirectory(ScenesFolder);
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();

            Debug.Log(
                $"[Jitaku] Created {scenePath}.\n" +
                "Next: assign debug party and enemy CharacterDefinitions on the EncounterRunner to play " +
                "the fight in isolation, block out cover with ProBuilder, then mark blocked and cover " +
                $"cells on {definition.name}. Remember to add the scene to Build Settings.");

            Selection.activeObject = definition;
        }

        private CombatArenaDefinition CreateDefinitionAsset(string sceneName)
        {
            Directory.CreateDirectory(DataFolder);

            var definition = CreateInstance<CombatArenaDefinition>();
            var path = AssetDatabase.GenerateUniqueAssetPath($"{DataFolder}/{_arenaId}.asset");
            AssetDatabase.CreateAsset(definition, path);

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("arenaId").stringValue = _arenaId;
            serialized.FindProperty("displayName").stringValue = _displayName;
            serialized.FindProperty("sceneName").stringValue = sceneName;
            serialized.FindProperty("biomeTag").stringValue = _biomeTag;
            serialized.FindProperty("width").intValue = _width;
            serialized.FindProperty("height").intValue = _height;
            serialized.FindProperty("cellWorldSize").floatValue = _cellWorldSize;

            WriteSpawnCells(serialized.FindProperty("partySpawns"), _partySlots, 1);
            WriteSpawnCells(serialized.FindProperty("enemySpawns"), _enemySlots, _height - 2);

            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();

            // Reload from disk. Assigning the in-memory instance created in this method can
            // serialise as None once the scene is saved.
            return AssetDatabase.LoadAssetAtPath<CombatArenaDefinition>(path);
        }

        private void WriteSpawnCells(SerializedProperty list, int count, int row)
        {
            list.ClearArray();

            for (var i = 0; i < count; i++)
            {
                list.InsertArrayElementAtIndex(i);
                list.GetArrayElementAtIndex(i).vector2IntValue = new Vector2Int(
                    Mathf.Clamp(1 + i, 0, _width - 1),
                    Mathf.Clamp(row, 0, _height - 1));
            }
        }

        private Camera BuildCamera(CombatArenaDefinition definition)
        {
            var camera = new GameObject("ArenaCamera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(_width, _height) * _cellWorldSize * 0.6f;
            camera.tag = "MainCamera";

            var centre = definition.CellToWorld(new GridPosition(_width / 2, _height / 2));
            camera.transform.SetPositionAndRotation(centre + definition.CameraOffset, definition.CameraRotation);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            return camera;
        }

        private void BuildFloor(CombatArenaDefinition definition)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ArenaFloor (replace with ProBuilder blockout)";

            var width = _width * _cellWorldSize;
            var depth = _height * _cellWorldSize;

            floor.transform.localScale = new Vector3(width, 0.1f, depth);
            floor.transform.position = definition.GridOrigin + new Vector3(width * 0.5f, -0.05f, depth * 0.5f);
        }

        /// <summary>
        /// Ids already carry their kind, so "arena_dockyard" becomes "Arena_dockyard" rather
        /// than "Arena_arena_dockyard".
        /// </summary>
        private static string SceneNameFor(string arenaId)
        {
            const string prefix = "arena_";
            var bare = arenaId.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)
                ? arenaId.Substring(prefix.Length)
                : arenaId;

            return $"Arena_{bare}";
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
    }
}
