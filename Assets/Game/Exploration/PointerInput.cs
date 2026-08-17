using UnityEngine;

namespace Jitaku.Game.Exploration
{
    /// <summary>
    /// Minimal pointer reader. Uses the legacy input manager, which requires
    /// Project Settings -> Player -> Active Input Handling set to "Both"
    /// (see docs/SETUP.md). Isolated here so swapping to the Input System later
    /// touches one file instead of every controller.
    /// </summary>
    public static class PointerInput
    {
        private static bool _warned;

        public static bool TryGetClick(out Vector3 screenPosition)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0))
            {
                screenPosition = Input.mousePosition;
                return true;
            }

            screenPosition = Vector3.zero;
            return false;
#else
            screenPosition = Vector3.zero;

            if (!_warned)
            {
                _warned = true;
                Debug.LogError(
                    "[Jitaku] Legacy input is disabled. Set Project Settings -> Player -> " +
                    "Active Input Handling to \"Both\", or replace PointerInput with an Input System implementation.");
            }

            return false;
#endif
        }
    }
}
