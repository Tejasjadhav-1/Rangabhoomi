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
    [SerializeField] private Camera aimCamera;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float maxAimDistance = 100f;
    [SerializeField] private LayerMask aimLayer;

    [Header("Charge Settings")]
    [SerializeField] private float maxChargeTime = 2f;


    private bool isCharging;
    private bool isReloading;
    private float chargeStartTime;

    private void Start()
    {
        currentArrows = maxArrows;
        nockedArrowVisual.SetActive(false);
    }

    private void OnEnable()
    {
        if (fireAction == null)
        {
            Debug.Log("Fire Acrion not assigned");
            return;
        }

        fireAction.action.performed += StartCharging;
        fireAction.action.canceled += ReleaseFire;

        fireAction.action.Enable();
        //Debug.Log("Bow is charging");
    }

    private void OnDisable()
    {
        if (fireAction == null) return;

        fireAction.action.performed -= StartCharging;
        fireAction.action.canceled -= ReleaseFire;

        fireAction.action.Disable();
    }
    private void StartCharging(InputAction.CallbackContext context)
    {
        if (isCharging || isReloading || currentArrows <= 0)return;
        isCharging = true;
        chargeStartTime = Time.time;
        nockedArrowVisual.SetActive(true);
    }

    private void ReleaseFire(InputAction.CallbackContext context)
    {
        if(!isCharging) return;

        float chargeTime = Time.time - chargeStartTime;

        float chargePercentage = Mathf.Clamp01(chargeTime / maxChargeTime);
        float arrowSpeed = CalculateArrowSpeed(chargePercentage);
        float arrowDamage = CalculateArrowDamage(chargePercentage);

        FireArrow(arrowSpeed, arrowDamage);
        nockedArrowVisual.SetActive(false);
        currentArrows--;
        Debug.Log($"You have: {currentArrows} arrows");
        isCharging = false;

        //Debug.Log($"Bow Charged: {chargePercentage}");
    }

    private float CalculateArrowSpeed(float chargePercentage)
    {
        float ArrowSpeed = Mathf.Lerp(selectedArrow.minArrowSpeed, selectedArrow.maxArrowSpeed, chargePercentage);
        return ArrowSpeed;
    }

    private float CalculateArrowDamage(float chargePercentage)
    {
        float ArrowDamage = Mathf.Lerp(selectedArrow.damage * 0.25f, selectedArrow.damage, chargePercentage);
        return ArrowDamage;
    }

    private void FireArrow(float arrowSpeed, float arrowDamage)
    {
        Vector3 direction = GetAimDirection();

        ArrowProjectile arrow = Instantiate(selectedArrow.arrowPrefab, spawnPoint.position, Quaternion.LookRotation(direction));

        arrow.SetDamage(arrowDamage);

        arrow.Launch(direction, arrowSpeed);
    }

    private Vector3 GetAimDirection()
    {
        Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Vector3 targetPoint;

        if (Physics.Raycast(ray, out RaycastHit hit, maxAimDistance, aimLayer))
        {
            targetPoint = hit.point;
        }
        else
        {
            targetPoint = ray.origin + ray.direction * maxAimDistance;
        }

        return(targetPoint - spawnPoint.position).normalized;
    }
    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        yield return new WaitForSeconds(weaponData.attackCooldown);

        isReloading = false;
    }

}
