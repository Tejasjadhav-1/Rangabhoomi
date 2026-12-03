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
        [Tooltip("Player transform to detect and chase. Auto-finds PlayerMovement or 'Player' tag if left empty.")]
        [SerializeField] private Transform target;

        [Header("Detection & Combat")]
        [Tooltip("Maximum sight distance (meters) within which the enemy can spot the target.")]
        [SerializeField] private float detectionRange = 18f;
        [Tooltip("Vision cone angle in degrees (centered in front of the enemy; 360 = all-around vision).")]
        [SerializeField, Range(10f, 360f)] private float fieldOfViewAngle = 110f;
        [Tooltip("Height above enemy feet where sight raycasts originate (also used for target aim height).")]
        [SerializeField] private float eyeHeight = 1.6f;
        [Tooltip("Seconds the enemy keeps chasing after losing line-of-sight before returning to patrol.")]
        [SerializeField] private float loseSightDelay = 3f;
        [Tooltip("Physics layers included in line-of-sight raycasts (must include BOTH walls/obstacles AND the Target's layer).")]
        [SerializeField] private LayerMask obstructionMask = ~0;
        [Tooltip("Distance (meters) at which the enemy stops chasing and begins melee attacking.")]
        [SerializeField] private float attackRange = 2.2f;
        [Tooltip("Health damage dealt to the target per attack hit.")]
        [SerializeField] private float attackDamage = 10f;
        [Tooltip("Minimum seconds between consecutive attacks.")]
        [SerializeField] private float attackCooldown = 1.25f;

        [Header("Movement & Patrol")]
        [Tooltip("NavMeshAgent speed while patrolling.")]
        [SerializeField] private float patrolSpeed = 2.5f;
        [Tooltip("NavMeshAgent speed while moving to investigate a hit/sound.")]
        [SerializeField] private float investigateSpeed = 3.8f;
        [Tooltip("NavMeshAgent speed while actively chasing a spotted target.")]
        [SerializeField] private float chaseSpeed = 4.5f;
        [Tooltip("Random wander radius around spawn position if Patrol Points array is empty.")]
        [SerializeField] private float patrolRadius = 10f;
        [Tooltip("Minimum seconds spent idling at each patrol point before picking the next point.")]
        [SerializeField] private float minPatrolWaitTime = 1f;
        [Tooltip("Maximum seconds spent idling at each patrol point before picking the next point.")]
        [SerializeField] private float maxPatrolWaitTime = 4f;
        [Tooltip("If true, picks a random waypoint each time; if false, visits Patrol Points in sequence.")]
        [SerializeField] private bool randomPatrolOrder = true;
        [Tooltip("Optional list of scene waypoints to patrol between. Uses random wander around spawn if empty.")]
        [SerializeField] private Transform[] patrolPoints;

        [Header("Investigation")]
        [Tooltip("Random inaccuracy radius around the attacker's position when hit from afar.")]
        [SerializeField] private float investigationScatterRadius = 5f;
        [Tooltip("Radius around the suspected spot that the enemy searches while investigating.")]
        [SerializeField] private float investigateSearchRadius = 4f;
        [Tooltip("Total seconds spent searching the suspected area before giving up and returning to patrol.")]
        [SerializeField] private float investigateDuration = 6f;

        private NavMeshAgent agent;
        private IDamageable targetDamageable;
        private Vector3 spawnPosition;
        private int patrolIndex;
        private float patrolWaitTimer;
        private float currentPatrolWaitTime;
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

        private void OnValidate()
        {
            minPatrolWaitTime = Mathf.Max(0f, minPatrolWaitTime);
            maxPatrolWaitTime = Mathf.Max(minPatrolWaitTime, maxPatrolWaitTime);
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
            patrolWaitTimer = 0f;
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
                if (patrolWaitTimer >= currentPatrolWaitTime)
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
            RollPatrolWaitTime();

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

        private void RollPatrolWaitTime()
        {
            float min = Mathf.Min(minPatrolWaitTime, maxPatrolWaitTime);
            float max = Mathf.Max(minPatrolWaitTime, maxPatrolWaitTime);
            currentPatrolWaitTime = Random.Range(min, max);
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
