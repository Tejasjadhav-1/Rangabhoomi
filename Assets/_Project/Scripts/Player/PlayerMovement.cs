using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float sprintSpeed = 9f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float aimRotationSpeed = 20f;
    [Tooltip("Extra yaw angle (degrees) while aiming so the player rotates slightly on Y toward the crosshair.")]
    [SerializeField] private float aimYawOffset = 5f;
    [Tooltip("Seconds after releasing aim before character turns away when moving.")]
    [SerializeField] private float postAimLockTime = 0.35f;

    public float MoveSpeed => moveSpeed;
    public float SprintSpeed => sprintSpeed;

    private PlayerMotor playerMotor;
    private PlayerInput playerInput;
    private WeaponController weaponController;
    private Transform cameraTransform;
    private float aimLockTimer;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        playerMotor = GetComponent<PlayerMotor>();
        weaponController = GetComponent<WeaponController>();
        cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        bool jumpPressed = ReadJumpInput();

        Vector2 moveInput = ReadMoveInput();

        bool isSprinting = ReadSprintInput();

        Vector3 moveDirection = CalculateMoveDirection(moveInput);

        bool isAiming = weaponController != null
                     && weaponController.CurrentWeapon != null
                     && weaponController.CurrentWeapon.IsAimingOrCharging;

        if (isAiming)
            aimLockTimer = postAimLockTime;
        else if (aimLockTimer > 0f)
            aimLockTimer -= Time.deltaTime;

        if (isAiming || aimLockTimer > 0f)
            RotateTowardsCamera();
        else
            RotateTowards(moveDirection);

        float currentSpeed = isSprinting && !isAiming ? sprintSpeed : moveSpeed; 

        playerMotor.ProcessMovement(moveDirection * currentSpeed, jumpPressed);

    }

    private void RotateTowardsCamera()
    {
        if (cameraTransform == null) return;

        Vector3 camForward = cameraTransform.forward;
        camForward.y = 0f;
        if (camForward.sqrMagnitude <= 0.001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(camForward.normalized) * Quaternion.Euler(0f, aimYawOffset, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, aimRotationSpeed * Time.deltaTime);
    }

    private void RotateTowards(Vector3 moveDirection)
    {
        if (moveDirection.sqrMagnitude <= 0.001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private Vector2 ReadMoveInput()
    {
        
        return playerInput.actions["Move"].ReadValue<Vector2>();
    }
    private bool ReadSprintInput()
    {
        return playerInput.actions["Sprint"].IsPressed();
    }

    private bool ReadJumpInput()
    {
        return playerInput.actions["Jump"].IsPressed();
    }

    private Vector3 CalculateMoveDirection(Vector2 moveInput)
    {
        Vector3 flatForward = cameraTransform.forward;
        Vector3 flatRight = cameraTransform.right;

        flatForward.y = 0f;
        flatRight.y = 0f;

        Vector3 direction = (flatForward.normalized * moveInput.y) + (flatRight.normalized * moveInput.x);

        return direction.normalized;
    }

}
