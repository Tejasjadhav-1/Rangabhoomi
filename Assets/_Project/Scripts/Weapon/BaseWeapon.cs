using UnityEngine;

public class BaseWeapon : MonoBehaviour
{
    [SerializeField] protected WeaponData weaponData;
    [SerializeField] private WeaponHand fallbackHand = WeaponHand.RightHand;

    [Header("Hand Offset")]
    [SerializeField] private Vector3 equipLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 equipLocalEulerAngles = Vector3.zero;

    public WeaponData WeaponData => weaponData;
    public WeaponHand EquipHand => weaponData != null ? weaponData.equipHand : fallbackHand;
    public Vector3 EquipLocalPosition => equipLocalPosition;
    public Vector3 EquipLocalEulerAngles => equipLocalEulerAngles;

    public virtual void Equip()
    {
        gameObject.SetActive(true);
    }

    public virtual void Unequip()
    {
        gameObject.SetActive(false);
    }
}
