using UnityEditor;
using UnityEngine;

namespace Jitaku.Editor
{
    /// <summary>
    /// Mixamo locomotion clips store forward travel on RootT / hips. Unity click-to-move
    /// needs that travel zeroed or the loop yanks the mesh backward each cycle.
    /// </summary>
    public class MixamoInPlacePostprocessor : AssetPostprocessor
    {
        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            var path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Art/Characters/"))
            {
                return;
            }

            if (!path.EndsWith("Walking.fbx") && !path.EndsWith("Breathing Idle.fbx"))
            {
                return;
            }

            FlattenTravel(clip);
        }

        private static void FlattenTravel(AnimationClip clip)
        {
            var bindings = AnimationUtility.GetCurveBindings(clip);
            foreach (var binding in bindings)
            {
                if (!IsTravelCurve(binding))
                {
                    continue;
                }

                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                if (curve == null || curve.length == 0)
                {
                    continue;
                }

                var keys = curve.keys;
                for (var i = 0; i < keys.Length; i++)
                {
                    keys[i].value = 0f;
                    keys[i].inTangent = 0f;
                    keys[i].outTangent = 0f;
                }

                curve.keys = keys;
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }
        }

        private static bool IsTravelCurve(EditorCurveBinding binding)
        {
            var property = binding.propertyName;
            if (property == "RootT.x" || property == "RootT.z"
                || property == "MotionT.x" || property == "MotionT.z")
            {
                return true;
            }

            if (property != "m_LocalPosition.x" && property != "m_LocalPosition.z")
            {
                return false;
            }

            var bone = binding.path;
            return string.IsNullOrEmpty(bone)
                || bone.EndsWith("Hips")
                || bone.EndsWith("hips");
        }
    }
}
