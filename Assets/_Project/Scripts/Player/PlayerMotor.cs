using System;
using UnityEngine;

public class PlayerMotor : MonoBehaviour
{
    [SerializeField] private float gravity = 20f;
    [SerializeField] private float jumpHeight = 2f;

    [Header("Air Movement")]
    [SerializeField] private float airControl = 0.5f;
    private float verticalVelocity = 0f;
    private CharacterController  controller;

    public event Action OnJumped;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        return;
    }
    public void ProcessMovement(Vector3 direction, bool jumpPressed)
    {
        HandleVerticalMovement(jumpPressed);

        Vector3 horizontalMovement = ApplyAirControl(direction);

        Vector3 finalMovement = new Vector3(horizontalMovement.x, verticalVelocity, horizontalMovement.z);

        controller.Move(finalMovement * Time.deltaTime);
    }

    private void HandleVerticalMovement(bool jumpPressed)
    {
        if (controller.isGrounded)
        {
            verticalVelocity = -1f;

            if (jumpPressed)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * 2f * gravity);
                OnJumped?.Invoke();
            }
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }
    }

    private Vector3 ApplyAirControl(Vector3 direction)
    {
        if (!controller.isGrounded)
        {
            direction *= airControl;
        }

        return direction;
    }
}
