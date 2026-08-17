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
            if (!InputEnabled || isometricCamera == null)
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

            if (interactableMask.value != 0
                && Physics.Raycast(ray, out var interactableHit, maxRayDistance, interactableMask))
            {
                var hotspot = interactableHit.collider.GetComponentInParent<InteractionHotspot>();
                if (hotspot != null)
                {
                    ApproachHotspot(hotspot);
                    return;
                }
            }

            if (Physics.Raycast(ray, out var groundHit, maxRayDistance, walkableMask))
            {
                _pendingHotspot = null;
                MoveTo(groundHit.point);
            }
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

        private bool IsWithinRange(InteractionHotspot hotspot)
        {
            var distance = Vector3.Distance(transform.position, hotspot.transform.position);
            return distance <= Mathf.Max(hotspot.InteractionRadius, _agent.stoppingDistance + 0.1f);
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
