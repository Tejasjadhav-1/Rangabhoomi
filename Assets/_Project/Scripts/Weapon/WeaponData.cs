using UnityEngine;

public enum WeaponHand
{
    LeftHand = 0,
    RightHand = 1,
    EitherHand = 2
}

[CreateAssetMenu(fileName = "NewWeaponData", menuName = "Weapons/Weapon Data")]
public class WeaponData : ScriptableObject
{
    public string weaponName;
    public float damage;
    public float attackCooldown;

    [Header("Hand & Grip")]
    public WeaponHand equipHand = WeaponHand.RightHand;
    public bool isTwoHanded = false;

    [Header("Animation (Optional)")]
    [Tooltip("Optional Animator Trigger fired when this weapon is equipped (e.g. EquipBow).")]
    public string equipAnimTrigger;
    [Tooltip("Optional Animator Bool set true while charging/aiming (e.g. IsCharging).")]
    public string chargeAnimBool = "IsCharging";
    [Tooltip("Optional Animator Trigger fired when releasing an attack (e.g. ReleaseBow).")]
    public string releaseAnimTrigger = "ReleaseBow";
}
