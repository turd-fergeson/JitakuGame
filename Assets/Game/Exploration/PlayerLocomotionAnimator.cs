using UnityEngine;
using UnityEngine.AI;

namespace Jitaku.Game.Exploration
{
    /// <summary>
    /// NavMeshAgent owns position. The mesh child owns facing. Never rotate or
    /// zero-velocity the agent transform — that teleports the capsule in Unity.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class PlayerLocomotionAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private float turnDegreesPerSecond = 540f;
        [SerializeField] private float turnInPlaceAngle = 35f;

        private NavMeshAgent _agent;
        private Transform _visual;
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.updateRotation = false;
            _agent.updateUpAxis = true;
            _agent.autoBraking = true;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            _agent.acceleration = 80f;

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>(true);
            }

            if (animator != null)
            {
                animator.applyRootMotion = false;
                _visual = animator.transform;
            }
        }

        private void Update()
        {
            if (animator == null || _agent == null)
            {
                return;
            }

            var moving = _agent.hasPath && !_agent.pathPending
                && _agent.remainingDistance > _agent.stoppingDistance;

            if (!moving)
            {
                _agent.isStopped = false;
                animator.SetFloat(SpeedHash, 0f);
                return;
            }

            var planar = _agent.desiredVelocity;
            planar.y = 0f;
            if (planar.sqrMagnitude < 0.0001f)
            {
                planar = _agent.steeringTarget - transform.position;
                planar.y = 0f;
            }

            if (planar.sqrMagnitude < 0.0001f)
            {
                animator.SetFloat(SpeedHash, 0f);
                return;
            }

            var targetRotation = Quaternion.LookRotation(planar);
            var visual = _visual != null ? _visual : transform;
            var angle = Quaternion.Angle(visual.rotation, targetRotation);

            if (angle > turnInPlaceAngle)
            {
                _agent.isStopped = true;
                visual.rotation = Quaternion.RotateTowards(
                    visual.rotation,
                    targetRotation,
                    turnDegreesPerSecond * Time.deltaTime);
                animator.SetFloat(SpeedHash, 0f);
                return;
            }

            _agent.isStopped = false;
            visual.rotation = Quaternion.RotateTowards(
                visual.rotation,
                targetRotation,
                turnDegreesPerSecond * Time.deltaTime);
            animator.SetFloat(SpeedHash, 1f);
        }
    }
}
