using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Over-the-shoulder TPS camera that orbits around the player.
/// Reads the same Look input as CameraLook so mouse feel is identical.
/// Attach to the Player root (same as PlayerInput).
/// </summary>
public class TPSCameraController : MonoBehaviour
{
    // ── References ───────────────────────────────────────────────────────────
    [Header("References")]
    [Tooltip("The pivot point the camera orbits around (usually Player root or hip bone).")]
    [SerializeField] private Transform pivotTarget;
    [Tooltip("The main camera Transform — auto-found from Camera.main if left empty.")]
    [SerializeField] private Transform cameraTransform;

    // ── Orbit settings ────────────────────────────────────────────────────────
    [Header("Orbit Settings")]
    [SerializeField] private float mouseSensitivity  = 8f;
    [SerializeField] private float minVerticalAngle  = -30f;
    [SerializeField] private float maxVerticalAngle  = 60f;
    [SerializeField] private float sensitivityDivider = 100f;
    [Tooltip("If false, the character rotates toward movement direction instead of locking to camera yaw.")]
    [SerializeField] private bool rotatePlayerWithCamera = false;

    // ── Distance ──────────────────────────────────────────────────────────────
    [Header("Distance")]
    [SerializeField] private float defaultDistance   = 3.5f;
    [SerializeField] private float minDistance       = 0.4f;
    [SerializeField] private float cameraCollisionRadius = 0.25f;
    [SerializeField] private float wallPadding       = 0.12f;
    [Tooltip("Pull camera in immediately when geometry blocks the view so it never clips for a frame.")]
    [SerializeField] private bool instantPullIn      = true;
    [Tooltip("How fast camera pulls in when instantPullIn is disabled.")]
    [SerializeField] private float collisionPullSpeed = 20f;
    [Tooltip("How fast camera eases back out after clearing a wall.")]
    [SerializeField] private float collisionRecoverSpeed = 10f;
    [SerializeField] private LayerMask collisionMask = ~0;

    // ── Shoulder offset ───────────────────────────────────────────────────────
    [Header("Shoulder Offset")]
    [Tooltip("Right shoulder offset so the camera sits over the right shoulder.")]
    [SerializeField] private float shoulderOffsetX   = 0.6f;
    [Tooltip("Height above pivot.")]
    [SerializeField] private float shoulderOffsetY   = 1.4f;

    // ── Smoothing ─────────────────────────────────────────────────────────────
    [Header("Smoothing")]
    [Tooltip("0 = locked to player with zero strafe drift (recommended). >0 = soft follow lag.")]
    [SerializeField] private float positionSmoothing = 0f;

    // ── State ─────────────────────────────────────────────────────────────────
    private float yaw;
    private float pitch;
    private float currentDistance;
    private PlayerInput playerInput;
    private readonly RaycastHit[] collisionHits = new RaycastHit[8];

    public bool IsActive { get; private set; }

    public float MouseSensitivity
    {
        get => mouseSensitivity;
        set => mouseSensitivity = value;
    }

    // ── Init ──────────────────────────────────────────────────────────────────
    private void Awake()
    {
        playerInput     = GetComponent<PlayerInput>();
        currentDistance = defaultDistance;
        if (pivotTarget == null) pivotTarget = transform;
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        yaw = transform.eulerAngles.y;

        mouseSensitivity = GameSettings.TpsSensitivity;
        GameSettings.OnSensitivityChanged += SyncSensitivity;
    }

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        // If no CameraModeSwitcher is present (TPS-only setup), start active and lock cursor.
        if (GetComponent<CameraModeSwitcher>() == null)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Activate();
        }
    }

    private void OnDestroy()
    {
        GameSettings.OnSensitivityChanged -= SyncSensitivity;
    }

    private void SyncSensitivity()
    {
        mouseSensitivity = GameSettings.TpsSensitivity;
    }

    public void SetCamera(Transform cam) => cameraTransform = cam;

    // ── Enable / Disable ──────────────────────────────────────────────────────
    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate() => IsActive = false;

    // ── Update ────────────────────────────────────────────────────────────────
    private void LateUpdate()
    {
        if (!IsActive || cameraTransform == null || playerInput == null) return;

        // ── Mouse input ───────────────────────────────────────────────────────
        Vector2 look = playerInput.actions["Look"].ReadValue<Vector2>();
        yaw   += look.x * mouseSensitivity / sensitivityDivider;
        pitch -= look.y * mouseSensitivity / sensitivityDivider;
        pitch  = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);

        // ── Optionally lock player body to camera yaw ─────────────────────────
        Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
        if (rotatePlayerWithCamera)
            transform.rotation = yawRot;

        // ── Desired camera position (behind + right shoulder relative to orbit yaw) ─
        Quaternion orbitRot = Quaternion.Euler(pitch, yaw, 0f);

        // ── Update AimPoint to match camera aim in world space ────────────────
        if (AimPoint.Transform != null)
            AimPoint.Transform.rotation = orbitRot;

        Vector3 anchorPos   = pivotTarget.position + Vector3.up * shoulderOffsetY;
        Vector3 rightOffset = (yawRot * Vector3.right) * shoulderOffsetX;

        // Pull shoulder pivot inward if a wall is directly beside the character
        float shoulderDist = Mathf.Abs(shoulderOffsetX);
        if (shoulderDist > 0.01f && CastClosestNonSelf(anchorPos, cameraCollisionRadius, rightOffset.normalized, shoulderDist, out float shoulderHitDist))
        {
            shoulderDist = Mathf.Max(0f, shoulderHitDist - wallPadding);
        }
        Vector3 pivotPos = anchorPos + (shoulderDist > 0.001f ? rightOffset.normalized * shoulderDist : Vector3.zero);

        // Check for geometry between safe pivot and desired camera pos
        float safeMinDist    = Mathf.Min(minDistance, defaultDistance);
        float targetDistance = defaultDistance;
        Vector3 backDir      = (orbitRot * Vector3.back).normalized;

        if (CastClosestNonSelf(pivotPos, cameraCollisionRadius, backDir, defaultDistance, out float backHitDist))
        {
            targetDistance = Mathf.Clamp(backHitDist - wallPadding, safeMinDist, defaultDistance);
        }

        if (targetDistance < currentDistance)
        {
            currentDistance = instantPullIn
                ? targetDistance
                : Mathf.Lerp(currentDistance, targetDistance, Time.deltaTime * collisionPullSpeed);
        }
        else
        {
            currentDistance = Mathf.Lerp(currentDistance, targetDistance, Time.deltaTime * collisionRecoverSpeed);
        }

        Vector3 targetCamPos = pivotPos + backDir * currentDistance;

        // ── Apply position & rotation ─────────────────────────────────────────
        // Rotation always uses orbitRot directly (never LookAt on a lagged position),
        // preventing strafing (A/D) from skewing the aim crosshair.
        cameraTransform.position = positionSmoothing > 0f
            ? Vector3.Lerp(cameraTransform.position, targetCamPos, Time.deltaTime * positionSmoothing)
            : targetCamPos;
        cameraTransform.rotation = orbitRot;
    }

    private bool CastClosestNonSelf(Vector3 origin, float radius, Vector3 direction, float maxDistance, out float closestDistance)
    {
        closestDistance = float.MaxValue;
        int mask = collisionMask.value == 0 ? ~0 : collisionMask.value;
        int count = Physics.SphereCastNonAlloc(origin, radius, direction, collisionHits, maxDistance, mask, QueryTriggerInteraction.Ignore);

        bool found = false;
        for (int i = 0; i < count; i++)
        {
            Collider col = collisionHits[i].collider;
            if (col == null) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

            if (collisionHits[i].distance < closestDistance)
            {
                closestDistance = collisionHits[i].distance;
                found = true;
            }
        }
        return found;
    }

    /// <summary>Sync the yaw to the player's current facing when switching to TPS.</summary>
    public void SyncYawFromPlayer() => yaw = transform.eulerAngles.y;
}
