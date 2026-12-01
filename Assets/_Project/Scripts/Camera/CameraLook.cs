using UnityEngine;
using UnityEngine.InputSystem;

public class CameraLook : MonoBehaviour
{
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float minVerticalAngle = -90f;
    [SerializeField] private float maxVerticalAngle = 90f;
    [SerializeField] private Transform playerBody;

    private float xRotation = 0f;
    private float sensitivityDivider = 100f;
    private PlayerInput playerInput;

    /// <summary>Current base look rotation (pitch only). Read by CameraHeadbob.</summary>
    public Quaternion BaseLookRotation { get; private set; } = Quaternion.identity;

    public float MouseSensitivity
    {
        get => mouseSensitivity;
        set => mouseSensitivity = value;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        mouseSensitivity = GameSettings.FpsSensitivity;
        GameSettings.OnSensitivityChanged += SyncSensitivity;

        playerInput = GetComponentInParent<PlayerInput>();

        if (playerInput == null)
            Debug.LogError("PlayerInput component not found");
    }

    private void OnDestroy()
    {
        GameSettings.OnSensitivityChanged -= SyncSensitivity;
    }

    private void SyncSensitivity()
    {
        mouseSensitivity = GameSettings.FpsSensitivity;
    }

    private void Update()
    {
        Vector2 mouseDelta = ReadMouseInput();
        RotateCamera(mouseDelta.x, mouseDelta.y);
    }

    private Vector2 ReadMouseInput()
    {
        return playerInput.actions["Look"].ReadValue<Vector2>();
    }

    private void RotateCamera(float mouseX, float mouseY)
    {
        // Horizontal rotation
        playerBody.Rotate(Vector3.up * mouseX * mouseSensitivity / sensitivityDivider);

        // Vertical rotation
        xRotation += mouseY * mouseSensitivity / sensitivityDivider;
        xRotation = Mathf.Clamp(xRotation, minVerticalAngle, maxVerticalAngle);

        BaseLookRotation = Quaternion.Euler(-xRotation, 0f, 0f);

        if (AimPoint.Transform != null)
            AimPoint.Transform.localRotation = Quaternion.Euler(-xRotation, 0f, 0f);

        transform.localRotation = BaseLookRotation;
    }
}
