using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponController : MonoBehaviour
{
    [SerializeField] private BaseWeapon startingWeapon;

    private BaseWeapon currentWeapon;

    private void Start()
    {
        EquipWeapon(startingWeapon);
    }

    private void Update()
    {
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (currentWeapon == null)
            {
                EquipWeapon(startingWeapon);
            }
            else
            {
                UnequipWeapon();
            }
        }
        
    }

    private void EquipWeapon(BaseWeapon newWeapon)
    {
        if(newWeapon == null) return;
        if (currentWeapon != null)
        {
            currentWeapon.Unequip();
        }

        currentWeapon = newWeapon;
        currentWeapon.Equip();
    }

    public void UnequipWeapon()
    {
        if (currentWeapon == null) return;

        currentWeapon.Unequip();
        currentWeapon = null;
    }

}
