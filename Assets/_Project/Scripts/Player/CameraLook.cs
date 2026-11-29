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

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        playerInput = GetComponentInParent<PlayerInput>();

        if(playerInput == null )
        {
            Debug.LogError("PlayerInput component not found");
        }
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
        //Horizontal Rotation
        playerBody.Rotate(Vector3.up * mouseX * mouseSensitivity / sensitivityDivider);

        //Vertical Rotation
        xRotation += (mouseY * mouseSensitivity / sensitivityDivider);
        xRotation = Mathf.Clamp(xRotation, minVerticalAngle, maxVerticalAngle);

        transform.localRotation = Quaternion.Euler(-xRotation, 0f, 0f);
    }

}
