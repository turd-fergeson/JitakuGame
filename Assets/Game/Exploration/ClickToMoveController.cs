using Jitaku.Game.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Jitaku.Game.Exploration
{
    /// <summary>
    /// Click-to-move for overworld exploration. Runs on a NavMesh baked over the
    /// location's invisible collision geometry, so no grid is involved anywhere - that
    /// constraint belongs only to combat arenas.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ClickToMoveController : MonoBehaviour
    {
        [SerializeField] private Camera isometricCamera;
        [SerializeField] private LayerMask walkableMask = ~0;
        [SerializeField] private LayerMask interactableMask;
        [SerializeField] private float maxRayDistance = 200f;
        [SerializeField] private GameObject moveMarker;

        private NavMeshAgent _agent;
        private InteractionHotspot _pendingHotspot;

        public bool InputEnabled { get; set; } = true;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();

            if (isometricCamera == null)
            {
                isometricCamera = Camera.main;
            }
        }

        private void Update()
        {
            if (!InputEnabled || isometricCamera == null || PauseMenuController.IsOpen)
            {
                return;
            }

            if (Jitaku.Game.Dialogue.DialogueBridge.Instance != null
                && Jitaku.Game.Dialogue.DialogueBridge.Instance.IsConversationActive)
            {
                return;
            }

            if (PointerInput.TryGetClick(out var screenPosition))
            {
                HandleClick(screenPosition);
            }

            TickPendingInteraction();
        }

        private void HandleClick(Vector3 screenPosition)
        {
            var ray = isometricCamera.ScreenPointToRay(screenPosition);
            var hits = Physics.RaycastAll(ray, maxRayDistance, walkableMask, QueryTriggerInteraction.Collide);

            InteractionHotspot closestHotspot = null;
            var closestHotspotDistance = float.MaxValue;
            var foundGround = false;
            var groundPoint = Vector3.zero;
            var groundDistance = float.MaxValue;

            foreach (var hit in hits)
            {
                // The player capsule (and Uriel's mesh, if it has a collider) sits in
                // front of the ground in the iso camera. Count those hits as the floor
                // and the agent walks to himself instead of the click.
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                var hotspot = hit.collider.GetComponentInParent<InteractionHotspot>();
                if (hotspot != null)
                {
                    if (hit.distance < closestHotspotDistance)
                    {
                        closestHotspot = hotspot;
                        closestHotspotDistance = hit.distance;
                    }

                    continue;
                }

                if (hit.distance < groundDistance)
                {
                    foundGround = true;
                    groundDistance = hit.distance;
                    groundPoint = hit.point;
                }
            }

            if (closestHotspot != null)
            {
                ApproachHotspot(closestHotspot);
                return;
            }

            if (!foundGround)
            {
                return;
            }

            _pendingHotspot = null;
            MoveTo(groundPoint);
        }

        private bool IsWithinRange(InteractionHotspot hotspot)
        {
            var distance = Vector3.Distance(transform.position, hotspot.transform.position);
            return distance <= Mathf.Max(hotspot.InteractionRadius, _agent.stoppingDistance + 0.1f);
        }

        private void ApproachHotspot(InteractionHotspot hotspot)
        {
            _pendingHotspot = hotspot;

            if (IsWithinRange(hotspot))
            {
                Interact();
                return;
            }

            MoveTo(hotspot.transform.position);
        }

        private void TickPendingInteraction()
        {
            if (_pendingHotspot == null || _agent.pathPending)
            {
                return;
            }

            if (IsWithinRange(_pendingHotspot))
            {
                Interact();
            }
        }

        private void Interact()
        {
            var hotspot = _pendingHotspot;
            _pendingHotspot = null;

            _agent.ResetPath();
            hotspot.Interact(transform);
        }

        private void MoveTo(Vector3 worldPoint)
        {
            if (!NavMesh.SamplePosition(worldPoint, out var hit, 2f, NavMesh.AllAreas))
            {
                return;
            }

            _agent.SetDestination(hit.position);

            if (moveMarker != null)
            {
                moveMarker.transform.position = hit.position;
                moveMarker.SetActive(true);
            }
        }
    }
}
