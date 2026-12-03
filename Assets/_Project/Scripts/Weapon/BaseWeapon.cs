using System;
using UnityEngine;

public class BaseWeapon : MonoBehaviour
{
    [SerializeField] protected WeaponData weaponData;
    [SerializeField] private WeaponHand fallbackHand = WeaponHand.RightHand;
    [SerializeField] private bool fallbackIsTwoHanded = false;

    [Header("Hand Offset & Two-Handed Grip")]
    [SerializeField] private Vector3 equipLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 equipLocalEulerAngles = Vector3.zero;
    [Tooltip("Optional child Transform marking where the off-hand grips this weapon (used for two-handed IK later).")]
    [SerializeField] private Transform offHandGripTarget;

    public WeaponData WeaponData => weaponData;
    public WeaponHand EquipHand => weaponData != null ? weaponData.equipHand : fallbackHand;
    public bool IsTwoHanded => weaponData != null ? weaponData.isTwoHanded : fallbackIsTwoHanded;
    public Vector3 EquipLocalPosition => equipLocalPosition;
    public Vector3 EquipLocalEulerAngles => equipLocalEulerAngles;
    public Transform OffHandGripTarget => offHandGripTarget;
    public virtual bool IsAimingOrCharging => false;

    public event Action OnChargeStarted;
    public event Action OnAttackReleased;
    public event Action OnChargeCancelled;

    public virtual void Equip()
    {
        gameObject.SetActive(true);
    }

    public virtual void Unequip()
    {
        gameObject.SetActive(false);
    }

    protected void NotifyChargeStarted() => OnChargeStarted?.Invoke();
    protected void NotifyAttackReleased() => OnAttackReleased?.Invoke();
    protected void NotifyChargeCancelled() => OnChargeCancelled?.Invoke();
}
