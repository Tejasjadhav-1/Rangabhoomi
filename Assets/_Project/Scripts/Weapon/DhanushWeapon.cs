using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class DhanushWeapon : BaseWeapon
{
    [Header("Input")]
    [SerializeField] private InputActionReference fireAction;

    [Header("Arrow Selected")]
    [SerializeField] private ArrowData selectedArrow;

    [Header("Arrow Visual")]
    [SerializeField] private GameObject nockedArrowVisual;

    [Header("Ammo")]
    [SerializeField] private int maxArrows = 10;
    private int currentArrows;

    [Header("Aim Settings")]
    [Tooltip("Leave empty — uses AimPoint.Instance automatically. Only assign if you have a special override.")]
    [SerializeField] private Transform aimOriginOverride;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float maxAimDistance = 100f;
    [SerializeField] private LayerMask aimLayer;

    [Header("Charge Settings")]
    [SerializeField] private float maxChargeTime = 2f;

    private bool isCharging;
    private bool isReloading;
    private float chargeStartTime;
    private float nextFireTime;
    private Coroutine reloadCoroutine;

    public override bool IsAimingOrCharging => isCharging;

    private void Start()
    {
        currentArrows = maxArrows;
        if (nockedArrowVisual != null)
            nockedArrowVisual.SetActive(false);
    }

    private void OnEnable()
    {
        if (fireAction == null)
        {
            Debug.Log("Fire Action not assigned");
            return;
        }

        fireAction.action.performed += StartCharging;
        fireAction.action.canceled  += ReleaseFire;
        fireAction.action.Enable();

        // Resume remaining cooldown if disabled mid-reload (e.g. unequipping or pausing).
        float remainingCooldown = nextFireTime - Time.time;
        if (remainingCooldown > 0f)
        {
            reloadCoroutine = StartCoroutine(ReloadRoutine(remainingCooldown));
        }
        else
        {
            isReloading = false;
        }
    }

    private void OnDisable()
    {
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }

        bool wasCharging = isCharging;
        isReloading = false;
        isCharging = false;
        if (nockedArrowVisual != null)
            nockedArrowVisual.SetActive(false);
        if (wasCharging)
            NotifyChargeCancelled();

        if (fireAction == null) return;

        fireAction.action.performed -= StartCharging;
        fireAction.action.canceled  -= ReleaseFire;
        fireAction.action.Disable();
    }

    private void StartCharging(InputAction.CallbackContext context)
    {
        if (isCharging || isReloading || Time.time < nextFireTime || currentArrows <= 0) return;
        isCharging = true;
        chargeStartTime = Time.time;
        if (nockedArrowVisual != null)
            nockedArrowVisual.SetActive(true);
        NotifyChargeStarted();
    }

    private void ReleaseFire(InputAction.CallbackContext context)
    {
        if (!isCharging) return;

        float chargeTime       = Time.time - chargeStartTime;
        float chargePercentage = Mathf.Clamp01(chargeTime / maxChargeTime);
        float arrowSpeed       = CalculateArrowSpeed(chargePercentage);
        float arrowDamage      = CalculateArrowDamage(chargePercentage);

        FireArrow(arrowSpeed, arrowDamage);
        if (nockedArrowVisual != null)
            nockedArrowVisual.SetActive(false);
        currentArrows--;
        Debug.Log($"Arrows remaining: {currentArrows}");
        isCharging = false;

        NotifyAttackReleased();
        StartReloadCooldown();
    }

    private float CalculateArrowSpeed(float t)
        => Mathf.Lerp(selectedArrow.minArrowSpeed, selectedArrow.maxArrowSpeed, t);

    private float CalculateArrowDamage(float t)
        => Mathf.Lerp(selectedArrow.damage * 0.25f, selectedArrow.damage, t);

    private void FireArrow(float arrowSpeed, float arrowDamage)
    {
        Vector3 direction = GetAimDirection();
        ArrowProjectile arrow = Instantiate(
            selectedArrow.arrowPrefab,
            spawnPoint.position,
            Quaternion.LookRotation(direction));

        arrow.SetDamage(arrowDamage);
        arrow.Launch(direction, arrowSpeed);
    }

    /// <summary>
    /// Casts a ray from screen centre through the main camera.
    /// Uses ViewportPointToRay so it's always accurate in both FPS and TPS —
    /// pitch + yaw are baked into the camera's orientation automatically.
    /// </summary>
    private Vector3 GetAimDirection()
    {
        // Screen-centre ray from the active camera — works in FPS and TPS
        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("DhanushWeapon: No main camera. Firing forward.");
            return spawnPoint.forward;
        }

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Vector3 targetPoint = Physics.Raycast(ray, out RaycastHit hit, maxAimDistance, aimLayer)
            ? hit.point
            : ray.origin + ray.direction * maxAimDistance;

        return (targetPoint - spawnPoint.position).normalized;
    }

    private void StartReloadCooldown()
    {
        float cooldown = weaponData != null ? weaponData.attackCooldown : 0f;
        if (cooldown <= 0f)
        {
            isReloading = false;
            return;
        }

        nextFireTime = Time.time + cooldown;
        if (reloadCoroutine != null)
            StopCoroutine(reloadCoroutine);
        reloadCoroutine = StartCoroutine(ReloadRoutine(cooldown));
    }

    private IEnumerator ReloadRoutine(float duration)
    {
        isReloading = true;
        yield return new WaitForSeconds(duration);
        isReloading = false;
        reloadCoroutine = null;
    }
}
