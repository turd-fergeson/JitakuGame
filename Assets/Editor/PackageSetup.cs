using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Jitaku.Editor
{
    /// <summary>
    /// Installs the packages the project depends on. Deliberately requests names without
    /// versions so Unity resolves whatever is compatible with the editor in use, rather than
    /// pinning versions that may not exist for this editor version.
    /// </summary>
    public static class PackageSetup
    {
        /// <summary>
        /// ProBuilder 6.1.0 and 6.1.1 break scene view rendering on import, so the minimum is
        /// stated explicitly and checked after install.
        /// </summary>
        private const string ProBuilder = "com.unity.probuilder";

        private static readonly string[] Required =
        {
            ProBuilder,
            "com.unity.ai.navigation",
            "com.unity.addressables",
            "com.unity.nuget.newtonsoft-json",
            "com.unity.test-framework",
        };

        private static ListRequest _list;
        private static AddAndRemoveRequest _add;

        [MenuItem("Jitaku/Install Required Packages", priority = 100)]
        public static void InstallRequiredPackages()
        {
            if (_list != null || _add != null)
            {
                Debug.Log("[PackageSetup] Already working. Watch the console.");
                return;
            }

            Debug.Log("[PackageSetup] Checking installed packages...");
            _list = Client.List(offlineMode: false, includeIndirectDependencies: false);
            EditorApplication.update += PollList;
        }

        private static void PollList()
        {
            if (_list == null || !_list.IsCompleted)
            {
                return;
            }

            EditorApplication.update -= PollList;

            if (_list.Status != StatusCode.Success)
            {
                Debug.LogError($"[PackageSetup] Could not list packages: {_list.Error?.message}");
                _list = null;
                return;
            }

            var installed = new HashSet<string>(_list.Result.Select(p => p.name));
            _list = null;

            var missing = Required.Where(name => !installed.Contains(name)).ToArray();
            if (missing.Length == 0)
            {
                Debug.Log("[PackageSetup] All required packages are already installed.");
                WarnAboutProBuilderVersion();
                return;
            }

            Debug.Log($"[PackageSetup] Installing: {string.Join(", ", missing)}");
            _add = Client.AddAndRemove(missing);
            EditorApplication.update += PollAdd;
        }

        private static void PollAdd()
        {
            if (_add == null || !_add.IsCompleted)
            {
                return;
            }

            EditorApplication.update -= PollAdd;

            if (_add.Status == StatusCode.Success)
            {
                Debug.Log(
                    "[PackageSetup] Done. NEWTONSOFT_JSON and ADDRESSABLES version defines will "
                    + "switch on after the reload.");
                WarnAboutProBuilderVersion();
            }
            else
            {
                Debug.LogError(
                    $"[PackageSetup] Install failed: {_add.Error?.message}\n"
                    + "Add them by name in Window > Package Manager instead.");
            }

            _add = null;
        }

        private static void WarnAboutProBuilderVersion()
        {
            var info = PackageInfo.FindForAssetPath("Packages/" + ProBuilder);
            if (info == null)
            {
                return;
            }

            if (info.version.StartsWith("6.1.0") || info.version.StartsWith("6.1.1"))
            {
                Debug.LogWarning(
                    $"[PackageSetup] ProBuilder {info.version} breaks scene view rendering on "
                    + "import. Update to 6.1.2 or later in Package Manager.");
            }
        }
    }
}
