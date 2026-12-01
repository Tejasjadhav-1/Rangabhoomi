using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Scalable weapon equip manager. Spawns weapon prefabs on first use into the appropriate
/// hand holder (LeftHand or RightHand) and caches instances across switches.
/// Temporary hotkeys: 1..9 switch slots, E holsters/re-equips.
/// </summary>
public class WeaponController : MonoBehaviour
{
    [Header("Hand Weapon Holders")]
    [SerializeField] private Transform leftHandHolder;
    [SerializeField] private Transform rightHandHolder;

    [Header("Weapon Loadout (1-9 Keys)")]
    [Tooltip("Weapon prefabs ordered by slot (index 0 = Key 1, index 1 = Key 2, ...).")]
    [SerializeField] private List<BaseWeapon> weaponLoadout = new List<BaseWeapon>();

    [Header("Startup")]
    [SerializeField] private bool equipOnStart = false;
    [SerializeField] private int startingSlotIndex = 0;

    private static readonly Key[] SlotKeys =
    {
        Key.Digit1, Key.Digit2, Key.Digit3,
        Key.Digit4, Key.Digit5, Key.Digit6,
        Key.Digit7, Key.Digit8, Key.Digit9
    };

    private readonly Dictionary<BaseWeapon, BaseWeapon> spawnedByPrefab = new Dictionary<BaseWeapon, BaseWeapon>();
    private BaseWeapon currentWeapon;
    private BaseWeapon currentPrefab;
    private BaseWeapon lastEquippedPrefab;

    public BaseWeapon CurrentWeapon => currentWeapon;
    public bool HasWeaponEquipped => currentWeapon != null;
    public IReadOnlyList<BaseWeapon> WeaponLoadout => weaponLoadout;
    public event Action<BaseWeapon> OnWeaponChanged;

    private void Awake()
    {
        AutoFindHolders();
    }

    private void Start()
    {
        if (equipOnStart && weaponLoadout.Count > 0)
        {
            EquipSlot(Mathf.Clamp(startingSlotIndex, 0, weaponLoadout.Count - 1));
        }
        else
        {
            OnWeaponChanged?.Invoke(null);
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f || Keyboard.current == null)
            return;

        int maxKeys = Mathf.Min(weaponLoadout.Count, SlotKeys.Length);
        for (int i = 0; i < maxKeys; i++)
        {
            if (Keyboard.current[SlotKeys[i]].wasPressedThisFrame)
            {
                EquipSlot(i);
                return;
            }
        }

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            ToggleHolster();
        }
    }

    /// <summary>Equips the weapon prefab at the given loadout index.</summary>
    public void EquipSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= weaponLoadout.Count) return;
        BaseWeapon prefab = weaponLoadout[slotIndex];
        if (prefab == null) return;

        EquipWeapon(prefab);
    }

    /// <summary>
    /// Equips any weapon prefab (spawning it into its target hand holder on first use,
    /// or reusing the cached instance). Ready for Inventory/Pickup integration.
    /// </summary>
    public void EquipWeapon(BaseWeapon weaponPrefab)
    {
        if (weaponPrefab == null) return;
        if (currentPrefab == weaponPrefab && currentWeapon != null) return;

        if (currentWeapon != null)
            currentWeapon.Unequip();

        BaseWeapon instance = GetOrSpawnInstance(weaponPrefab);
        if (instance == null) return;

        Transform holder = GetHolderForHand(instance.EquipHand);
        if (holder != null && instance.transform.parent != holder)
            instance.transform.SetParent(holder, false);

        instance.transform.localPosition = instance.EquipLocalPosition;
        instance.transform.localRotation = Quaternion.Euler(instance.EquipLocalEulerAngles);
        instance.transform.localScale = Vector3.one;

        currentPrefab = weaponPrefab;
        lastEquippedPrefab = weaponPrefab;
        currentWeapon = instance;
        currentWeapon.Equip();

        OnWeaponChanged?.Invoke(currentWeapon);
    }

    public void UnequipWeapon()
    {
        if (currentWeapon == null) return;

        currentWeapon.Unequip();
        currentWeapon = null;
        currentPrefab = null;
        OnWeaponChanged?.Invoke(null);
    }

    public void ToggleHolster()
    {
        if (currentWeapon != null)
        {
            UnequipWeapon();
        }
        else if (lastEquippedPrefab != null)
        {
            EquipWeapon(lastEquippedPrefab);
        }
        else if (weaponLoadout.Count > 0)
        {
            EquipSlot(0);
        }
    }

    /// <summary>Registers a new weapon prefab into the runtime loadout if not already present.</summary>
    public void AddWeaponToLoadout(BaseWeapon weaponPrefab)
    {
        if (weaponPrefab != null && !weaponLoadout.Contains(weaponPrefab))
            weaponLoadout.Add(weaponPrefab);
    }

    private BaseWeapon GetOrSpawnInstance(BaseWeapon weaponPrefab)
    {
        if (spawnedByPrefab.TryGetValue(weaponPrefab, out BaseWeapon existing) && existing != null)
            return existing;

        Transform holder = GetHolderForHand(weaponPrefab.EquipHand);
        BaseWeapon spawned = Instantiate(weaponPrefab, holder);
        spawned.name = weaponPrefab.name;
        spawned.gameObject.SetActive(false);
        spawnedByPrefab[weaponPrefab] = spawned;
        return spawned;
    }

    private Transform GetHolderForHand(WeaponHand hand)
    {
        Transform preferred = hand == WeaponHand.LeftHand ? leftHandHolder : rightHandHolder;
        if (preferred != null) return preferred;
        return leftHandHolder != null ? leftHandHolder : (rightHandHolder != null ? rightHandHolder : transform);
    }

    private void AutoFindHolders()
    {
        if (leftHandHolder == null)
            leftHandHolder = FindChildRecursive(transform, "LeftHandWeaponHolder");
        if (rightHandHolder == null)
            rightHandHolder = FindChildRecursive(transform, "RightHandWeaponHolder");
    }

    private static Transform FindChildRecursive(Transform root, string targetName)
    {
        foreach (Transform child in root)
        {
            if (child.name == targetName) return child;
            Transform nested = FindChildRecursive(child, targetName);
            if (nested != null) return nested;
        }
        return null;
    }
}
