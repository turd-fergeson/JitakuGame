using UnityEngine;

namespace Jitaku.Game.Exploration
{
    /// <summary>
    /// Must live on the same object as the Animator. Mixamo hip/root translation
    /// is discarded so a looping walk cannot snap the mesh backwards.
    /// </summary>
    public class DiscardAnimatorRootMotion : MonoBehaviour
    {
        private void OnAnimatorMove()
        {
        }
    }
}
