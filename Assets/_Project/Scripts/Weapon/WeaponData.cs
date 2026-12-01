using UnityEngine;

public enum WeaponHand
{
    LeftHand = 0,
    RightHand = 1
}

[CreateAssetMenu(fileName = "NewWeaponData", menuName = "Weapons/Weapon Data")]
public class WeaponData : ScriptableObject
{
    public string weaponName;
    public float damage;
    public float attackCooldown;
    public WeaponHand equipHand = WeaponHand.RightHand;
}
