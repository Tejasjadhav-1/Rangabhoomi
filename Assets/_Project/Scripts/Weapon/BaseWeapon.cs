using UnityEngine;

public class BaseWeapon : MonoBehaviour
{
    [SerializeField] protected WeaponData weaponData;
    
    public virtual void Equip()
    {
        gameObject.SetActive(true);
    }

    public virtual void Unequip()
    {
        gameObject.SetActive(false);
    }
}
