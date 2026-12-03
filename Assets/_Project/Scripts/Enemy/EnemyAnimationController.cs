using UnityEngine;
using UnityEngine.AI;

namespace Rangabhoomi.Enemy
{
    /// <summary>
    /// Modular animation driver for enemies. Observes NavMeshAgent (and optionally EnemyAI)
    /// to update Animator parameters. Can be removed without affecting AI, navigation, or health.
    /// </summary>
    public class EnemyAnimationController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private EnemyAI enemyAI;

        [Header("Locomotion Settings")]
        [SerializeField] private float moveThreshold = 0.1f;
        [SerializeField] private float speedDampTime = 0.1f;
        [Tooltip("Reference movement speed where crawl animation plays at 1.0x speed.")]
        [SerializeField] private float referenceMoveSpeed = 3.5f;
        [SerializeField] private float minPlaybackSpeed = 0.65f;
        [SerializeField] private float maxPlaybackSpeed = 1.6f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int CrawlSpeedHash = Animator.StringToHash("CrawlSpeed");
        private static readonly int IsChasingHash = Animator.StringToHash("IsChasing");

        private bool hasSpeedParam;
        private bool hasIsMovingParam;
        private bool hasCrawlSpeedParam;
        private bool hasIsChasingParam;

        private void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (agent == null)
                agent = GetComponent<NavMeshAgent>();
            if (enemyAI == null)
                enemyAI = GetComponent<EnemyAI>();

            CacheParameters();
        }

        private void Start()
        {
            CacheParameters();
        }

        private void Update()
        {
            if (animator == null || animator.runtimeAnimatorController == null || agent == null)
                return;

            float speed = agent.velocity.magnitude;
            bool isMoving = speed > moveThreshold;

            if (hasSpeedParam)
                animator.SetFloat(SpeedHash, speed, speedDampTime, Time.deltaTime);

            if (hasIsMovingParam)
                animator.SetBool(IsMovingHash, isMoving);

            if (hasCrawlSpeedParam)
            {
                float normalizedRate = referenceMoveSpeed > 0.01f
                    ? Mathf.Clamp(speed / referenceMoveSpeed, minPlaybackSpeed, maxPlaybackSpeed)
                    : 1f;
                animator.SetFloat(CrawlSpeedHash, isMoving ? normalizedRate : 1f);
            }

            if (hasIsChasingParam && enemyAI != null)
            {
                bool chasing = enemyAI.CurrentState == AIState.Chase || enemyAI.CurrentState == AIState.Attack;
                animator.SetBool(IsChasingHash, chasing);
            }
        }

        private void CacheParameters()
        {
            hasSpeedParam = false;
            hasIsMovingParam = false;
            hasCrawlSpeedParam = false;
            hasIsChasingParam = false;

            if (animator == null || animator.runtimeAnimatorController == null)
                return;

            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.nameHash == SpeedHash && param.type == AnimatorControllerParameterType.Float)
                    hasSpeedParam = true;
                else if (param.nameHash == IsMovingHash && param.type == AnimatorControllerParameterType.Bool)
                    hasIsMovingParam = true;
                else if (param.nameHash == CrawlSpeedHash && param.type == AnimatorControllerParameterType.Float)
                    hasCrawlSpeedParam = true;
                else if (param.nameHash == IsChasingHash && param.type == AnimatorControllerParameterType.Bool)
                    hasIsChasingParam = true;
            }
        }
    }
}
