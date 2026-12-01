using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Switches between First-Person and Third-Person camera modes at runtime.
///
/// Hierarchy expected:
///   Player (root)
///     ├── AimPoint              ← eye-level stable aim transform
///     ├── FPSCameraRig          ← empty at eye pos
///     │    └── Main Camera
///     │         └── WeaponHolder  ← bow / FPS arms live here
///     ├── TPSWeaponSocket       ← empty placed at carry position (chest/hand)
///     └── Body                  ← player visible mesh (hidden in FPS)
///
/// TPSCameraController is on the Player root.
/// Press [V] to toggle.
/// </summary>
public class CameraModeSwitcher : MonoBehaviour
{
    // ── Rigs ──────────────────────────────────────────────────────────────────
    [Header("Rigs")]
    [Tooltip("Empty transform at FPS eye position (parent of Main Camera).")]
    [SerializeField] private Transform fpsRig;

    // ── Components ────────────────────────────────────────────────────────────
    [Header("Components")]
    [SerializeField] private CameraLook          cameraLook;
    [SerializeField] private TPSCameraController tpsController;

    // ── Player Body ───────────────────────────────────────────────────────────
    [Header("Player Body")]
    [Tooltip("Renderers to hide in FPS, show in TPS.")]
    [SerializeField] private Renderer[] bodyRenderers;

    // ── Weapon ────────────────────────────────────────────────────────────────
    [Header("Weapon Reparenting")]
    [Tooltip("The WeaponHolder (or weapon root) that is currently a child of the camera.")]
    [SerializeField] private Transform weaponHolder;

    [Tooltip("Where the weapon sits in TPS mode (empty child of Player at carry position, e.g. 0.5, 1.2, 0.3).")]
    [SerializeField] private Transform tpsWeaponSocket;

    [Tooltip("Local position of weapon in TPS socket.")]
    [SerializeField] private Vector3 tpsWeaponLocalPos = new Vector3(0.4f, 1.1f, 0.3f);

    [Tooltip("Local rotation of weapon in TPS socket (Euler degrees).")]
    [SerializeField] private Vector3 tpsWeaponLocalRot = new Vector3(0f, 0f, 0f);

    [Header("TPS Weapon Root (optional)")]
    [Tooltip("Separate TPS holstered weapon model to show in TPS. Leave empty if reusing the same weapon.")]
    [SerializeField] private GameObject tpsWeaponRoot;

    // ── Toggle Input ──────────────────────────────────────────────────────────
    [Header("Toggle Input")]
    [SerializeField] private Key switchKey     = Key.V;
    [SerializeField] private float switchCooldown = 0.3f;

    // ── State ─────────────────────────────────────────────────────────────────
    private Camera    mainCam;
    private bool      isFPS              = true;
    private float     lastSwitchTime     = -999f;

    // Saved FPS weapon parent so we can restore it
    private Transform weaponFpsParent;
    private Vector3   weaponFpsLocalPos;
    private Quaternion weaponFpsLocalRot;

    public bool IsFPS => isFPS;

    // ── Init ──────────────────────────────────────────────────────────────────
    private void Awake()
    {
        mainCam = Camera.main;

        if (cameraLook    == null) cameraLook    = GetComponentInChildren<CameraLook>();
        if (tpsController == null) tpsController = GetComponent<TPSCameraController>();

        tpsController?.SetCamera(mainCam.transform);

        // Store the weapon's FPS parent & local transform so we can restore it
        if (weaponHolder != null)
        {
            weaponFpsParent   = weaponHolder.parent;
            weaponFpsLocalPos = weaponHolder.localPosition;
            weaponFpsLocalRot = weaponHolder.localRotation;
        }

        // Auto-create TPS socket if none assigned
        if (tpsWeaponSocket == null)
        {
            var socketGo = new GameObject("TPSWeaponSocket");
            socketGo.transform.SetParent(transform);
            socketGo.transform.localPosition = tpsWeaponLocalPos;
            socketGo.transform.localRotation = Quaternion.Euler(tpsWeaponLocalRot);
            tpsWeaponSocket = socketGo.transform;
        }

        ApplyFPS(instant: true);
    }

    // ── Update ────────────────────────────────────────────────────────────────
    private void Update()
    {
        if (Time.time - lastSwitchTime < switchCooldown) return;

        if (Keyboard.current != null && Keyboard.current[switchKey].wasPressedThisFrame)
            Switch();
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void Switch()
    {
        lastSwitchTime = Time.time;
        isFPS = !isFPS;

        if (isFPS) ApplyFPS();
        else       ApplyTPS();
    }

    // ── FPS mode ──────────────────────────────────────────────────────────────
    private void ApplyFPS(bool instant = false)
    {
        // 1. Camera back to FPS rig
        mainCam.transform.SetParent(fpsRig);
        mainCam.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

        // 2. Re-parent weapon back to its original FPS parent (the camera)
        if (weaponHolder != null && weaponFpsParent != null)
        {
            weaponHolder.SetParent(weaponFpsParent);
            weaponHolder.localPosition = weaponFpsLocalPos;
            weaponHolder.localRotation = weaponFpsLocalRot;
            weaponHolder.gameObject.SetActive(true);
        }

        // 3. Hide separate TPS model if present
        if (tpsWeaponRoot != null) tpsWeaponRoot.SetActive(false);

        // 4. Enable FPS look
        if (cameraLook    != null) cameraLook.enabled    = true;

        // 5. Disable TPS controller
        if (tpsController != null) tpsController.Deactivate();

        // 6. Hide body mesh
        SetBodyVisibility(false);

        // 7. Culling mask — show FPSWeapon layer
        int fpsLayer = LayerMask.NameToLayer("FPSWeapon");
        if (fpsLayer >= 0)
            mainCam.cullingMask |= (1 << fpsLayer);
    }

    // ── TPS mode ──────────────────────────────────────────────────────────────
    private void ApplyTPS()
    {
        // 1. Detach camera from FPS rig
        mainCam.transform.SetParent(null);

        // 2. Re-parent weapon to TPS socket (stays on player body, not on camera)
        if (weaponHolder != null && tpsWeaponSocket != null)
        {
            weaponHolder.SetParent(tpsWeaponSocket);
            weaponHolder.localPosition = Vector3.zero;
            weaponHolder.localRotation = Quaternion.identity;
            weaponHolder.gameObject.SetActive(true);   // keep visible in TPS
        }

        // 3. Show separate TPS model if present
        if (tpsWeaponRoot != null) tpsWeaponRoot.SetActive(true);

        // 4. Disable FPS look
        if (cameraLook    != null) cameraLook.enabled    = false;

        // 5. Enable TPS controller
        if (tpsController != null)
        {
            tpsController.SyncYawFromPlayer();
            tpsController.Activate();
        }

        // 6. Show body mesh
        SetBodyVisibility(true);

        // 7. Culling mask — hide FPSWeapon layer
        int fpsLayer = LayerMask.NameToLayer("FPSWeapon");
        if (fpsLayer >= 0)
            mainCam.cullingMask &= ~(1 << fpsLayer);
    }

    private void SetBodyVisibility(bool visible)
    {
        if (bodyRenderers == null) return;
        foreach (var r in bodyRenderers)
            if (r != null) r.enabled = visible;
    }
}
