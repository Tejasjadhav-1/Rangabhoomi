using UnityEngine;
using UnityEngine.AI;

namespace Rangabhoomi.Enemy
{
    public enum AIState
    {
        Patrol,
        Investigate,
        Chase,
        Attack
    }

    /// <summary>
    /// Handles enemy Patrol, Chase, and Attack behavior using Unity AI Navigation.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyAI : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Detection & Combat")]
        [SerializeField] private float detectionRange = 18f;
        [SerializeField, Range(10f, 360f)] private float fieldOfViewAngle = 110f;
        [SerializeField] private float eyeHeight = 1.6f;
        [SerializeField] private float loseSightDelay = 3f;
        [SerializeField] private LayerMask obstructionMask = ~0;
        [SerializeField] private float attackRange = 2.2f;
        [SerializeField] private float attackDamage = 10f;
        [SerializeField] private float attackCooldown = 1.25f;

        [Header("Movement & Patrol")]
        [SerializeField] private float patrolSpeed = 2.5f;
        [SerializeField] private float investigateSpeed = 3.8f;
        [SerializeField] private float chaseSpeed = 4.5f;
        [SerializeField] private float patrolRadius = 10f;
        [SerializeField] private float patrolWaitTime = 1.5f;
        [SerializeField] private bool randomPatrolOrder = true;
        [SerializeField] private Transform[] patrolPoints;

        [Header("Investigation")]
        [SerializeField] private float investigationScatterRadius = 5f;
        [SerializeField] private float investigateSearchRadius = 4f;
        [SerializeField] private float investigateDuration = 6f;

        private NavMeshAgent agent;
        private IDamageable targetDamageable;
        private Vector3 spawnPosition;
        private int patrolIndex;
        private float patrolWaitTimer;
        private float lastAttackTime = -999f;
        private float timeSinceLastSeen;
        private Vector3 investigatePoint;
        private float investigateTimer;
        private float investigateSpotWaitTimer;

        public AIState CurrentState { get; private set; } = AIState.Patrol;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            spawnPosition = transform.position;
        }

        private void Start()
        {
            if (target == null)
            {
                var player = FindAnyObjectByType<PlayerMovement>();
                if (player != null)
                {
                    target = player.transform;
                }
                else
                {
                    var playerGo = GameObject.FindGameObjectWithTag("Player");
                    if (playerGo != null) target = playerGo.transform;
                }
            }

            if (target != null)
            {
                targetDamageable = target.GetComponent<IDamageable>() ?? target.GetComponentInParent<IDamageable>();
            }

            EnterPatrol();
        }

        private void Update()
        {
            if (Time.timeScale == 0f || agent == null || !agent.isOnNavMesh)
                return;

            switch (CurrentState)
            {
                case AIState.Patrol:
                    UpdatePatrol();
                    break;
                case AIState.Investigate:
                    UpdateInvestigate();
                    break;
                case AIState.Chase:
                    UpdateChase();
                    break;
                case AIState.Attack:
                    UpdateAttack();
                    break;
            }
        }

        /// <summary>
        /// Alerts the enemy to investigate the rough area where an attack originated.
        /// </summary>
        public void AlertFromDamage()
        {
            if (CurrentState == AIState.Chase || CurrentState == AIState.Attack)
                return;

            Vector3 approxOrigin = target != null ? target.position : transform.position;
            Vector2 scatter = Random.insideUnitCircle * investigationScatterRadius;
            Vector3 roughPoint = approxOrigin + new Vector3(scatter.x, 0f, scatter.y);

            if (NavMesh.SamplePosition(roughPoint, out NavMeshHit hit, investigationScatterRadius + 3f, NavMesh.AllAreas))
            {
                investigatePoint = hit.position;
            }
            else
            {
                investigatePoint = approxOrigin;
            }

            CurrentState = AIState.Investigate;
            investigateTimer = 0f;
            investigateSpotWaitTimer = 0f;

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = investigateSpeed;
                agent.stoppingDistance = 0.5f;
                agent.SetDestination(investigatePoint);
            }
        }

        private void UpdateInvestigate()
        {
            if (CanSeeTarget())
            {
                timeSinceLastSeen = 0f;
                CurrentState = AIState.Chase;
                agent.speed = chaseSpeed;
                agent.stoppingDistance = Mathf.Max(0.5f, attackRange * 0.85f);
                return;
            }

            investigateTimer += Time.deltaTime;
            if (investigateTimer >= investigateDuration)
            {
                EnterPatrol();
                return;
            }

            if (!agent.pathPending && agent.remainingDistance <= 0.75f)
            {
                transform.Rotate(Vector3.up, Mathf.Sin(Time.time * 2.5f) * 60f * Time.deltaTime);
                investigateSpotWaitTimer += Time.deltaTime;
                if (investigateSpotWaitTimer >= 1f)
                {
                    investigateSpotWaitTimer = 0f;
                    Vector2 offset = Random.insideUnitCircle * investigateSearchRadius;
                    Vector3 searchPos = investigatePoint + new Vector3(offset.x, 0f, offset.y);
                    if (NavMesh.SamplePosition(searchPos, out NavMeshHit hit, investigateSearchRadius, NavMesh.AllAreas))
                    {
                        agent.SetDestination(hit.position);
                    }
                }
            }
        }

        private void EnterPatrol()
        {
            CurrentState = AIState.Patrol;
            agent.isStopped = false;
            agent.speed = patrolSpeed;
            agent.stoppingDistance = 0.25f;
            MoveToNextPatrolPoint();
        }

        private void UpdatePatrol()
        {
            if (CanSeeTarget())
            {
                timeSinceLastSeen = 0f;
                CurrentState = AIState.Chase;
                agent.speed = chaseSpeed;
                agent.stoppingDistance = Mathf.Max(0.5f, attackRange * 0.85f);
                return;
            }

            if (!agent.pathPending && agent.remainingDistance <= 0.5f)
            {
                patrolWaitTimer += Time.deltaTime;
                if (patrolWaitTimer >= patrolWaitTime)
                {
                    patrolWaitTimer = 0f;
                    MoveToNextPatrolPoint();
                }
            }
        }

        private void UpdateChase()
        {
            if (target == null)
            {
                EnterPatrol();
                return;
            }

            float distance = Vector3.Distance(transform.position, target.position);
            if (CanSeeTarget())
            {
                timeSinceLastSeen = 0f;
            }
            else
            {
                timeSinceLastSeen += Time.deltaTime;
                if (distance > detectionRange * 1.3f || timeSinceLastSeen >= loseSightDelay)
                {
                    EnterPatrol();
                    return;
                }
            }

            if (distance <= attackRange)
            {
                CurrentState = AIState.Attack;
                agent.isStopped = true;
                return;
            }

            agent.isStopped = false;
            Vector3 dest = target.position;
            if (NavMesh.SamplePosition(dest, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                dest = hit.position;
            }
            agent.SetDestination(dest);
        }

        private void UpdateAttack()
        {
            if (target == null)
            {
                EnterPatrol();
                return;
            }

            float distance = Vector3.Distance(transform.position, target.position);
            if (distance > attackRange * 1.15f)
            {
                CurrentState = AIState.Chase;
                agent.isStopped = false;
                return;
            }

            FaceTarget(target.position);

            if (Time.time - lastAttackTime >= attackCooldown)
            {
                lastAttackTime = Time.time;
                targetDamageable?.TakeDamage(attackDamage);
            }
        }

        private void MoveToNextPatrolPoint()
        {
            if (patrolPoints != null && patrolPoints.Length > 0)
            {
                int nextIndex = patrolIndex;
                if (randomPatrolOrder && patrolPoints.Length > 1)
                {
                    nextIndex = Random.Range(0, patrolPoints.Length);
                    if (nextIndex == patrolIndex)
                        nextIndex = (patrolIndex + 1) % patrolPoints.Length;
                }
                else
                {
                    nextIndex = (patrolIndex + 1) % patrolPoints.Length;
                }

                patrolIndex = nextIndex;
                Transform point = patrolPoints[patrolIndex];
                if (point != null)
                {
                    agent.SetDestination(point.position);
                    return;
                }
            }

            Vector3 randomOffset = Random.insideUnitSphere * patrolRadius;
            randomOffset.y = 0f;
            if (NavMesh.SamplePosition(spawnPosition + randomOffset, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }

        private bool CanSeeTarget()
        {
            if (target == null) return false;

            Vector3 eyePos = transform.position + Vector3.up * eyeHeight;
            Vector3 targetPos = target.position + Vector3.up * (eyeHeight * 0.5f);
            Vector3 toTarget = targetPos - eyePos;
            float distance = toTarget.magnitude;

            if (distance > detectionRange) return false;

            Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);
            if (flatDir.sqrMagnitude > 0.0001f)
            {
                float angle = Vector3.Angle(transform.forward, flatDir.normalized);
                if (angle > fieldOfViewAngle * 0.5f) return false;
            }

            if (Physics.Raycast(eyePos, toTarget.normalized, out RaycastHit hit, distance, obstructionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform != target && !hit.transform.IsChildOf(target))
                    return false;
            }

            return true;
        }

        private void FaceTarget(Vector3 targetPos)
        {
            Vector3 direction = targetPos - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion lookRot = Quaternion.LookRotation(direction.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 10f);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Vector3 origin = transform.position + Vector3.up * 0.1f;
            float halfFov = fieldOfViewAngle * 0.5f;

            Color coneColor = CurrentState == AIState.Patrol
                ? new Color(1f, 0.75f, 0.15f, 0.15f)
                : new Color(1f, 0.2f, 0.2f, 0.22f);
            Color wireColor = CurrentState == AIState.Patrol
                ? new Color(1f, 0.75f, 0.15f, 0.85f)
                : new Color(1f, 0.25f, 0.25f, 0.95f);

            Vector3 leftDir = Quaternion.Euler(0f, -halfFov, 0f) * transform.forward;

            UnityEditor.Handles.color = coneColor;
            UnityEditor.Handles.DrawSolidArc(origin, Vector3.up, leftDir, fieldOfViewAngle, detectionRange);

            UnityEditor.Handles.color = wireColor;
            UnityEditor.Handles.DrawWireArc(origin, Vector3.up, leftDir, fieldOfViewAngle, detectionRange);

            Gizmos.color = wireColor;
            Gizmos.DrawLine(origin, origin + leftDir * detectionRange);
            Vector3 rightDir = Quaternion.Euler(0f, halfFov, 0f) * transform.forward;
            Gizmos.DrawLine(origin, origin + rightDir * detectionRange);

            UnityEditor.Handles.color = new Color(1f, 0.35f, 0.2f, 0.8f);
            UnityEditor.Handles.DrawWireDisc(origin, Vector3.up, attackRange);

            if (CurrentState == AIState.Investigate)
            {
                UnityEditor.Handles.color = new Color(0.2f, 0.85f, 1f, 0.9f);
                UnityEditor.Handles.DrawWireDisc(investigatePoint + Vector3.up * 0.1f, Vector3.up, investigateSearchRadius);
                Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.7f);
                Gizmos.DrawLine(origin, investigatePoint + Vector3.up * 0.1f);
            }
        }
#endif
    }
}
