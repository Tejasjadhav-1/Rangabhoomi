using UnityEngine;

/// <summary>
/// Drives the player Animator locomotion parameters, jump trigger, and weapon grip/combat states
/// by observing PlayerMotor and WeaponController events. Completely optional to weapon/movement logic.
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
    [SerializeField] private string upperBodyLayerName = "UpperBodyCombat";
    [SerializeField] private string weaponGripLayerName = "WeaponGrip";

    [Header("Smoothing")]
    [SerializeField] private float speedDampTime = 0.1f;

    [Tooltip("Prevents 1-frame grounded flicker right at jump takeoff.")]
    [SerializeField] private float jumpGroundedGrace = 0.15f;

    [Tooltip("Seconds after releasing attack to hold the aim stance so recoil finishes cleanly before turning back.")]
    [SerializeField] private float recoilStanceHoldTime = 0.65f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveYHash = Animator.StringToHash("MoveY");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int IsTwoHandedHash = Animator.StringToHash("IsTwoHanded");
    private static readonly int EquippedHandHash = Animator.StringToHash("EquippedHand");
    private static readonly int IsAimStanceHash = Animator.StringToHash("IsAimStance");

    private CharacterController characterController;
    private int upperBodyLayerIndex = -1;
    private int weaponGripLayerIndex = -1;
    private float jumpGraceTimer = 0f;
    private float recoilStanceTimer = 0f;
    private bool hasMoveXParam;
    private bool hasMoveYParam;
    private bool hasTwoHandedParam;
    private bool hasEquippedHandParam;
    private bool hasAimStanceParam;

    private BaseWeapon subscribedWeapon;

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

        CacheAnimatorMetadata();
    }

    private void OnEnable()
    {
        if (weaponController != null)
        {
            weaponController.OnWeaponEquipped += HandleWeaponEquipped;
            weaponController.OnWeaponUnequipped += HandleWeaponUnequipped;
        }
        if (playerMotor != null)
            playerMotor.OnJumped += HandleJumped;
    }

    private void OnDisable()
    {
        if (weaponController != null)
        {
            weaponController.OnWeaponEquipped -= HandleWeaponEquipped;
            weaponController.OnWeaponUnequipped -= HandleWeaponUnequipped;
        }
        if (playerMotor != null)
            playerMotor.OnJumped -= HandleJumped;

        UnsubscribeWeaponEvents();
    }

    private void Start()
    {
        CacheAnimatorMetadata();
        if (weaponController != null && weaponController.HasWeaponEquipped)
            HandleWeaponEquipped(weaponController.CurrentWeapon, weaponController.ActiveHand);
        else
            HandleWeaponUnequipped();
    }

    private void Update()
    {
        if (animator == null || animator.runtimeAnimatorController == null || characterController == null)
            return;

        if (jumpGraceTimer > 0f)
            jumpGraceTimer -= Time.deltaTime;
        if (recoilStanceTimer > 0f)
            recoilStanceTimer -= Time.deltaTime;

        Vector3 vel = characterController.velocity;
        Vector3 horizontalVel = new Vector3(vel.x, 0f, vel.z);
        float horizontalSpeed = horizontalVel.magnitude;
        float normalizedSpeed = NormalizeSpeed(horizontalSpeed);

        animator.SetFloat(SpeedHash, normalizedSpeed, speedDampTime, Time.deltaTime);

        if (hasMoveXParam || hasMoveYParam)
        {
            Vector2 localMove = NormalizeLocalMove(horizontalVel, horizontalSpeed);
            if (hasMoveXParam)
                animator.SetFloat(MoveXHash, localMove.x, speedDampTime, Time.deltaTime);
            if (hasMoveYParam)
                animator.SetFloat(MoveYHash, localMove.y, speedDampTime, Time.deltaTime);
        }

        animator.SetBool(IsGroundedHash, characterController.isGrounded && jumpGraceTimer <= 0f);
        UpdateAimStance();
    }

    private void HandleJumped()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        jumpGraceTimer = jumpGroundedGrace;
        animator.SetBool(IsGroundedHash, false);
        animator.SetTrigger(JumpHash);
    }

    private float GetWalkSpeed()
    {
        return playerMovement != null && playerMovement.MoveSpeed > 0.01f
            ? playerMovement.MoveSpeed
            : 5f;
    }

    private float NormalizeSpeed(float horizontalSpeed)
    {
        if (horizontalSpeed <= 0.05f) return 0f;

        float walk = GetWalkSpeed();
        float sprint = playerMovement != null && playerMovement.SprintSpeed > walk
            ? playerMovement.SprintSpeed
            : walk * 1.8f;

        if (horizontalSpeed <= walk)
            return Mathf.Lerp(0f, 0.5f, horizontalSpeed / walk);

        return Mathf.Lerp(0.5f, 1f, (horizontalSpeed - walk) / (sprint - walk));
    }

    private Vector2 NormalizeLocalMove(Vector3 horizontalVel, float horizontalSpeed)
    {
        if (horizontalSpeed <= 0.05f) return Vector2.zero;

        Vector3 localVel = transform.InverseTransformDirection(horizontalVel);
        float walk = GetWalkSpeed();
        Vector2 normalized = new Vector2(localVel.x / walk, localVel.z / walk);
        return Vector2.ClampMagnitude(normalized, 1f);
    }

    private void CacheAnimatorMetadata()
    {
        upperBodyLayerIndex = -1;
        weaponGripLayerIndex = -1;
        hasMoveXParam = false;
        hasMoveYParam = false;
        hasTwoHandedParam = false;
        hasEquippedHandParam = false;
        hasAimStanceParam = false;

        if (animator == null || animator.runtimeAnimatorController == null)
            return;

        upperBodyLayerIndex = animator.GetLayerIndex(upperBodyLayerName);
        weaponGripLayerIndex = animator.GetLayerIndex(weaponGripLayerName);

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.nameHash == MoveXHash && param.type == AnimatorControllerParameterType.Float)
                hasMoveXParam = true;
            else if (param.nameHash == MoveYHash && param.type == AnimatorControllerParameterType.Float)
                hasMoveYParam = true;
            else if (param.nameHash == IsTwoHandedHash && param.type == AnimatorControllerParameterType.Bool)
                hasTwoHandedParam = true;
            else if (param.nameHash == EquippedHandHash && param.type == AnimatorControllerParameterType.Int)
                hasEquippedHandParam = true;
            else if (param.nameHash == IsAimStanceHash && param.type == AnimatorControllerParameterType.Bool)
                hasAimStanceParam = true;
        }
    }

    private void HandleWeaponEquipped(BaseWeapon weapon, WeaponHand resolvedHand)
    {
        SubscribeWeaponEvents(weapon);

        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (weaponGripLayerIndex < 0 && upperBodyLayerIndex < 0)
            CacheAnimatorMetadata();

        recoilStanceTimer = 0f;
        SetWeaponChargeBool(false);
        UpdateAimStance();

        if (upperBodyLayerIndex >= 0)
            animator.SetLayerWeight(upperBodyLayerIndex, 1f);

        if (weaponGripLayerIndex >= 0)
            animator.SetLayerWeight(weaponGripLayerIndex, resolvedHand == WeaponHand.LeftHand ? 1f : 0f);

        if (hasTwoHandedParam)
            animator.SetBool(IsTwoHandedHash, weapon != null && weapon.IsTwoHanded);

        if (hasEquippedHandParam)
            animator.SetInteger(EquippedHandHash, resolvedHand == WeaponHand.LeftHand ? 1 : 2);

        string trigger = weapon != null && weapon.WeaponData != null ? weapon.WeaponData.equipAnimTrigger : null;
        if (!string.IsNullOrEmpty(trigger) && HasParameter(trigger, AnimatorControllerParameterType.Trigger))
            animator.SetTrigger(trigger);
    }

    private void HandleWeaponUnequipped()
    {
        recoilStanceTimer = 0f;
        SetWeaponChargeBool(false);
        UnsubscribeWeaponEvents();
        UpdateAimStance();

        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (weaponGripLayerIndex < 0 && upperBodyLayerIndex < 0)
            CacheAnimatorMetadata();

        if (upperBodyLayerIndex >= 0)
            animator.SetLayerWeight(upperBodyLayerIndex, 0f);

        if (weaponGripLayerIndex >= 0)
            animator.SetLayerWeight(weaponGripLayerIndex, 0f);

        if (hasTwoHandedParam)
            animator.SetBool(IsTwoHandedHash, false);

        if (hasEquippedHandParam)
            animator.SetInteger(EquippedHandHash, 0);
    }

    private void SubscribeWeaponEvents(BaseWeapon weapon)
    {
        if (subscribedWeapon == weapon) return;
        UnsubscribeWeaponEvents();

        subscribedWeapon = weapon;
        if (subscribedWeapon == null) return;

        subscribedWeapon.OnChargeStarted += HandleChargeStarted;
        subscribedWeapon.OnAttackReleased += HandleAttackReleased;
        subscribedWeapon.OnChargeCancelled += HandleChargeCancelled;
    }

    private void UnsubscribeWeaponEvents()
    {
        if (subscribedWeapon == null) return;

        subscribedWeapon.OnChargeStarted -= HandleChargeStarted;
        subscribedWeapon.OnAttackReleased -= HandleAttackReleased;
        subscribedWeapon.OnChargeCancelled -= HandleChargeCancelled;
        subscribedWeapon = null;
    }

    private void HandleChargeStarted()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        string releaseTrig = subscribedWeapon?.WeaponData?.releaseAnimTrigger;
        if (!string.IsNullOrEmpty(releaseTrig) && HasParameter(releaseTrig, AnimatorControllerParameterType.Trigger))
            animator.ResetTrigger(releaseTrig);

        recoilStanceTimer = 0f;
        SetWeaponChargeBool(true);
        UpdateAimStance();
    }

    private void HandleAttackReleased()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        recoilStanceTimer = recoilStanceHoldTime;
        SetWeaponChargeBool(false);
        UpdateAimStance();

        string releaseTrig = subscribedWeapon?.WeaponData?.releaseAnimTrigger;
        if (!string.IsNullOrEmpty(releaseTrig) && HasParameter(releaseTrig, AnimatorControllerParameterType.Trigger))
            animator.SetTrigger(releaseTrig);
    }

    private void HandleChargeCancelled()
    {
        recoilStanceTimer = 0f;
        SetWeaponChargeBool(false);
        UpdateAimStance();
    }

    private void UpdateAimStance()
    {
        if (!hasAimStanceParam || animator == null || animator.runtimeAnimatorController == null)
            return;

        bool charging = subscribedWeapon != null && subscribedWeapon.IsAimingOrCharging;
        animator.SetBool(IsAimStanceHash, charging || recoilStanceTimer > 0f);
    }

    private void SetWeaponChargeBool(bool charging)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        string boolName = subscribedWeapon?.WeaponData?.chargeAnimBool;
        if (string.IsNullOrEmpty(boolName))
            boolName = "IsCharging";

        if (HasParameter(boolName, AnimatorControllerParameterType.Bool))
            animator.SetBool(boolName, charging);
    }

    private bool HasParameter(string paramName, AnimatorControllerParameterType type)
    {
        if (animator == null) return false;
        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName && param.type == type)
                return true;
        }
        return false;
    }
}
