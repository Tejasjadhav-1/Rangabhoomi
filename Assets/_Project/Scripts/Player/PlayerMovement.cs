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

    public float MoveSpeed => moveSpeed;
    public float SprintSpeed => sprintSpeed;


    private PlayerMotor playerMotor;
    private PlayerInput playerInput;
    private Transform cameraTransform;

    private void Awake()
    {
        
        playerInput = GetComponent<PlayerInput>();
        playerMotor = GetComponent<PlayerMotor>();
        cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        bool jumpPressed = ReadJumpInput();

        Vector2 moveInput = ReadMoveInput();

        bool isSprinting = ReadSprintInput();

        Vector3 moveDirection = CalculateMoveDirection(moveInput);

        RotateTowards(moveDirection);

        float currentSpeed = isSprinting ? sprintSpeed : moveSpeed; 

        playerMotor.ProcessMovement(moveDirection * currentSpeed, jumpPressed);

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
