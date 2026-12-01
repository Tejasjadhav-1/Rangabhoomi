using UnityEngine;

/// <summary>
/// Drives the player Animator locomotion parameters, jump trigger, and toggles the WeaponGrip
/// override layer depending on whether a weapon is currently equipped.
/// Attach to the Player root (alongside CharacterController).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerAnimationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private WeaponController weaponController;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerMotor playerMotor;

    [Header("Animator Layers")]
    [SerializeField] private string weaponGripLayerName = "WeaponGrip";

    [Header("Smoothing")]
    [SerializeField] private float speedDampTime = 0.1f;

    [Tooltip("Prevents 1-frame grounded flicker right at jump takeoff.")]
    [SerializeField] private float jumpGroundedGrace = 0.15f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

    private CharacterController characterController;
    private int weaponGripLayerIndex = -1;
    private float jumpGraceTimer = 0f;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (weaponController == null)
            weaponController = GetComponent<WeaponController>();
        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();
        if (playerMotor == null)
            playerMotor = GetComponent<PlayerMotor>();

        CacheGripLayerIndex();
    }

    private void OnEnable()
    {
        if (weaponController != null)
            weaponController.OnWeaponChanged += HandleWeaponChanged;
        if (playerMotor != null)
            playerMotor.OnJumped += HandleJumped;
    }

    private void OnDisable()
    {
        if (weaponController != null)
            weaponController.OnWeaponChanged -= HandleWeaponChanged;
        if (playerMotor != null)
            playerMotor.OnJumped -= HandleJumped;
    }

    private void Start()
    {
        CacheGripLayerIndex();
        if (weaponController != null)
            ApplyWeaponGripWeight(ShouldApplyLeftGrip(weaponController.CurrentWeapon));
    }

    private void Update()
    {
        if (animator == null || animator.runtimeAnimatorController == null || characterController == null)
            return;

        if (jumpGraceTimer > 0f)
            jumpGraceTimer -= Time.deltaTime;

        Vector3 vel = characterController.velocity;
        float horizontalSpeed = new Vector2(vel.x, vel.z).magnitude;
        float normalizedSpeed = NormalizeSpeed(horizontalSpeed);

        animator.SetFloat(SpeedHash, normalizedSpeed, speedDampTime, Time.deltaTime);
        animator.SetBool(IsGroundedHash, characterController.isGrounded && jumpGraceTimer <= 0f);
    }

    private void HandleJumped()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        jumpGraceTimer = jumpGroundedGrace;
        animator.SetBool(IsGroundedHash, false);
        animator.SetTrigger(JumpHash);
    }

    private float NormalizeSpeed(float horizontalSpeed)
    {
        if (horizontalSpeed <= 0.05f) return 0f;

        float walk = playerMovement != null && playerMovement.MoveSpeed > 0.01f
            ? playerMovement.MoveSpeed
            : 5f;
        float sprint = playerMovement != null && playerMovement.SprintSpeed > walk
            ? playerMovement.SprintSpeed
            : walk * 1.8f;

        if (horizontalSpeed <= walk)
            return Mathf.Lerp(0f, 0.5f, horizontalSpeed / walk);

        return Mathf.Lerp(0.5f, 1f, (horizontalSpeed - walk) / (sprint - walk));
    }

    private void CacheGripLayerIndex()
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            weaponGripLayerIndex = animator.GetLayerIndex(weaponGripLayerName);
        else
            weaponGripLayerIndex = -1;
    }

    private void HandleWeaponChanged(BaseWeapon weapon)
    {
        ApplyWeaponGripWeight(ShouldApplyLeftGrip(weapon));
    }

    private static bool ShouldApplyLeftGrip(BaseWeapon weapon)
    {
        return weapon != null && weapon.EquipHand == WeaponHand.LeftHand;
    }

    private void ApplyWeaponGripWeight(bool hasWeapon)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (weaponGripLayerIndex < 0)
            CacheGripLayerIndex();

        if (weaponGripLayerIndex >= 0)
            animator.SetLayerWeight(weaponGripLayerIndex, hasWeapon ? 1f : 0f);
    }
}
