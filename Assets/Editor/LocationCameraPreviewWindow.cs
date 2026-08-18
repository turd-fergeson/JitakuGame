using Jitaku.Game.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Jitaku.Editor
{
    /// <summary>
    /// Lets the Scene view fly the location camera while the Game tab shows that view,
    /// without entering Play.
    /// </summary>
    public class LocationCameraPreviewWindow : EditorWindow
    {
        private bool _sceneViewDrivesCamera;
        private float _backdropPush = 3f;
        private bool _fitBackdropToView = true;

        [MenuItem("Jitaku/Location Camera Preview", priority = 12)]
        public static void Open() => GetWindow<LocationCameraPreviewWindow>("Location Camera");

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGui;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGui;
            _sceneViewDrivesCamera = false;
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "1. Drag the Game tab next to the Scene tab so you can see both.\n" +
                "2. Tick the box below.\n" +
                "3. Click in the Scene view: right-mouse to look, WASD to move, scroll to zoom.\n" +
                "4. Watch the Game tab — that is the real camera.\n" +
                "5. Click Save when it matches, or Play will snap back.",
                MessageType.Info);

            var drive = EditorGUILayout.ToggleLeft(
                "Scene view moves the camera",
                _sceneViewDrivesCamera);

            if (drive != _sceneViewDrivesCamera)
            {
                _sceneViewDrivesCamera = drive;
                if (_sceneViewDrivesCamera)
                {
                    AlignSceneViewToCamera();
                }

                SceneView.RepaintAll();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Painting", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "The painting cannot sit on the floor. The 3D capsule occupies that space and will clip through it. " +
                "Put it facing the camera, behind where people walk, then nudge the slider.",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            _backdropPush = EditorGUILayout.Slider("Push behind walkers", _backdropPush, 0.5f, 20f);
            _fitBackdropToView = EditorGUILayout.ToggleLeft("Fit painting to camera", _fitBackdropToView);
            var pushChanged = EditorGUI.EndChangeCheck();

            using (new EditorGUI.DisabledScope(FindLocationCamera() == null || FindBackdrop() == null))
            {
                if (GUILayout.Button("Put painting behind walkers", GUILayout.Height(28)) || pushChanged)
                {
                    PlaceBackdropBehindWalkers();
                }
            }

            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(FindLocationCamera() == null))
            {
                if (GUILayout.Button("Save camera to location", GUILayout.Height(28)))
                {
                    SaveCameraToLocation();
                }
            }

            if (FindLocationCamera() == null)
            {
                EditorGUILayout.HelpBox(
                    "Open Location_dockyard. No IsometricCamera in this scene.",
                    MessageType.Warning);
            }
        }

        private void OnSceneGui(SceneView sceneView)
        {
            if (!_sceneViewDrivesCamera)
            {
                return;
            }

            var camera = FindLocationCamera();
            if (camera == null)
            {
                return;
            }

            sceneView.orthographic = true;
            var view = sceneView.camera;
            camera.orthographic = true;
            camera.orthographicSize = view.orthographicSize;
            camera.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);
        }

        private static void AlignSceneViewToCamera()
        {
            var camera = FindLocationCamera();
            var sceneView = SceneView.lastActiveSceneView;
            if (camera == null || sceneView == null)
            {
                return;
            }

            sceneView.orthographic = true;
            sceneView.AlignViewToObject(camera.transform);
            sceneView.size = camera.orthographicSize;
            sceneView.Repaint();
        }

        private static void SaveCameraToLocation()
        {
            var camera = FindLocationCamera();
            var runtime = Object.FindAnyObjectByType<LocationRuntime>();
            if (camera == null || runtime == null || runtime.Definition == null)
            {
                EditorUtility.DisplayDialog(
                    "Location camera",
                    "Need IsometricCamera and LocationRuntime with a Location Definition in the open scene.",
                    "OK");
                return;
            }

            var serialized = new SerializedObject(runtime.Definition);
            serialized.FindProperty("cameraPosition").vector3Value = camera.transform.position;
            serialized.FindProperty("cameraEuler").vector3Value = camera.transform.eulerAngles;
            serialized.FindProperty("orthographicSize").floatValue = camera.orthographicSize;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(runtime.Definition);
            EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
            Debug.Log("[Jitaku] Saved location camera to " + runtime.Definition.name + ".");
        }

        private void PlaceBackdropBehindWalkers()
        {
            var camera = FindLocationCamera();
            var backdrop = FindBackdrop();
            if (camera == null || backdrop == null)
            {
                return;
            }

            Undo.RecordObject(backdrop.transform, "Place location backdrop");
            var cam = camera.transform;
            var distance = DistanceBehindWalkable(cam) + _backdropPush;
            backdrop.SetPositionAndRotation(
                cam.position + cam.forward * distance,
                Quaternion.LookRotation(-cam.forward, cam.up));

            if (_fitBackdropToView)
            {
                var aspect = camera.aspect > 0.1f ? camera.aspect : 16f / 9f;
                var height = camera.orthographicSize * 2f;
                backdrop.localScale = new Vector3(height * aspect, height, 1f);
            }

            EditorSceneManager.MarkSceneDirty(backdrop.gameObject.scene);
            SceneView.RepaintAll();
        }

        private static Transform FindBackdrop()
        {
            var named = GameObject.Find("LocationBackdrop");
            return named != null ? named.transform : null;
        }

        private static float DistanceBehindWalkable(Transform cam)
        {
            const float groundExtent = 15f;
            var maxAlong = 0f;
            var corners = new[]
            {
                new Vector3(-groundExtent, 0f, -groundExtent),
                new Vector3(groundExtent, 0f, -groundExtent),
                new Vector3(-groundExtent, 0f, groundExtent),
                new Vector3(groundExtent, 0f, groundExtent),
                new Vector3(0f, 2f, 0f)
            };

            for (var i = 0; i < corners.Length; i++)
            {
                maxAlong = Mathf.Max(maxAlong, Vector3.Dot(corners[i] - cam.position, cam.forward));
            }

            return Mathf.Max(8f, maxAlong);
        }

        private static Camera FindLocationCamera()
        {
            var named = GameObject.Find("IsometricCamera");
            if (named != null)
            {
                return named.GetComponent<Camera>();
            }

            return Camera.main;
        }
    }
}
