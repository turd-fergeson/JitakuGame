using System;
using UnityEngine;

namespace Jitaku.Game.Bootstrap
{
    /// <summary>
    /// A stable identity for anything in a scene whose state must survive a save.
    /// Generated once and never regenerated, so renaming or reparenting the GameObject
    /// cannot invalidate a save file - the failure mode that name-keyed saves die from.
    /// </summary>
    [DisallowMultipleComponent]
    public class PersistentId : MonoBehaviour
    {
        [SerializeField, HideInInspector] private string persistentId = string.Empty;

        public string Id => persistentId;

        public Guid Guid => Guid.TryParse(persistentId, out var guid) ? guid : Guid.Empty;

        private void Awake() => EnsureId();

        private void OnValidate() => EnsureId();

        private void EnsureId()
        {
            if (!string.IsNullOrWhiteSpace(persistentId) && Guid.TryParse(persistentId, out _))
            {
                return;
            }

            persistentId = Guid.NewGuid().ToString();

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
        }
    }
}
