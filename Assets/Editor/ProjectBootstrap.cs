using UnityEditor;
using UnityEngine;

namespace Jitaku.Editor
{
    /// <summary>
    /// Enforces the two project settings that make Unity scenes and prefabs survive
    /// version control: text serialization and visible .meta files. Doing this in code
    /// rather than by hand means a fresh clone, or a settings file lost to a merge,
    /// repairs itself the next time the editor loads.
    /// </summary>
    [InitializeOnLoad]
    internal static class ProjectBootstrap
    {
        private const string VisibleMetaFiles = "Visible Meta Files";

        static ProjectBootstrap()
        {
            var changed = false;

            if (EditorSettings.serializationMode != SerializationMode.ForceText)
            {
                EditorSettings.serializationMode = SerializationMode.ForceText;
                changed = true;
                Debug.Log("[Jitaku] Asset serialization set to Force Text so scenes and prefabs diff and merge.");
            }

            if (VersionControlSettings.mode != VisibleMetaFiles)
            {
                VersionControlSettings.mode = VisibleMetaFiles;
                changed = true;
                Debug.Log("[Jitaku] Version control mode set to Visible Meta Files.");
            }

            if (changed)
            {
                AssetDatabase.SaveAssets();
            }
        }
    }
}
