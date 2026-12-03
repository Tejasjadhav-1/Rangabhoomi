using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Modular weapon equip manager. Spawns weapon prefabs on first use, delegates socket placement
/// to WeaponHolderRig, caches instances across switches, and emits clean equip/unequip events.
/// Temporary hotkeys: 1..9 switch slots, E holsters/re-equips.
/// </summary>
public class WeaponController : MonoBehaviour
{
    [Header("Socket Rig (Optional)")]
    [Tooltip("Uses WeaponHolderRig if present; otherwise falls back to the direct holder fields below.")]
    [SerializeField] private WeaponHolderRig holderRig;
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
    private WeaponHand activeHand = WeaponHand.RightHand;

    public BaseWeapon CurrentWeapon => currentWeapon;
    public WeaponHand ActiveHand => activeHand;
    public bool HasWeaponEquipped => currentWeapon != null;
    public bool IsTwoHandedEquipped => currentWeapon != null && currentWeapon.IsTwoHanded;
    public Transform CurrentOffHandGripTarget => currentWeapon != null ? currentWeapon.OffHandGripTarget : null;
    public IReadOnlyList<BaseWeapon> WeaponLoadout => weaponLoadout;

    public event Action<BaseWeapon> OnWeaponChanged;
    public event Action<BaseWeapon, WeaponHand> OnWeaponEquipped;
    public event Action OnWeaponUnequipped;

    private void Awake()
    {
        if (holderRig == null)
            holderRig = GetComponent<WeaponHolderRig>() ?? GetComponentInChildren<WeaponHolderRig>();

        if (holderRig == null)
        {
            if (leftHandHolder == null)
                leftHandHolder = FindChildRecursive(transform, "LeftHandWeaponHolder");
            if (rightHandHolder == null)
                rightHandHolder = FindChildRecursive(transform, "RightHandWeaponHolder");
        }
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
            OnWeaponUnequipped?.Invoke();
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
    public void EquipSlot(int slotIndex, WeaponHand? handOverride = null)
    {
        if (slotIndex < 0 || slotIndex >= weaponLoadout.Count) return;
        BaseWeapon prefab = weaponLoadout[slotIndex];
        if (prefab == null) return;

        EquipWeapon(prefab, handOverride);
    }

    /// <summary>
    /// Equips any weapon prefab (spawning it into its resolved hand socket on first use,
    /// or reusing the cached instance). Optional handOverride lets EitherHand weapons go Left or Right.
    /// </summary>
    public void EquipWeapon(BaseWeapon weaponPrefab, WeaponHand? handOverride = null)
    {
        if (weaponPrefab == null) return;

        WeaponHand targetHand = ResolveTargetHand(weaponPrefab.EquipHand, handOverride);
        if (currentPrefab == weaponPrefab && currentWeapon != null && activeHand == targetHand)
            return;

        if (currentWeapon != null)
            currentWeapon.Unequip();

        BaseWeapon instance = GetOrSpawnInstance(weaponPrefab, targetHand);
        if (instance == null) return;

        if (holderRig != null)
        {
            activeHand = holderRig.AttachWeapon(instance, targetHand);
        }
        else
        {
            activeHand = targetHand;
            Transform fallbackSocket = targetHand == WeaponHand.LeftHand ? leftHandHolder : rightHandHolder;
            if (fallbackSocket == null)
                fallbackSocket = rightHandHolder != null ? rightHandHolder : (leftHandHolder != null ? leftHandHolder : transform);

            if (instance.transform.parent != fallbackSocket)
                instance.transform.SetParent(fallbackSocket, false);

            instance.transform.localPosition = instance.EquipLocalPosition;
            instance.transform.localRotation = Quaternion.Euler(instance.EquipLocalEulerAngles);
            instance.transform.localScale = Vector3.one;
        }

        currentPrefab = weaponPrefab;
        lastEquippedPrefab = weaponPrefab;
        currentWeapon = instance;
        currentWeapon.Equip();

        OnWeaponEquipped?.Invoke(currentWeapon, activeHand);
        OnWeaponChanged?.Invoke(currentWeapon);
    }

    public void UnequipWeapon()
    {
        if (currentWeapon == null) return;

        currentWeapon.Unequip();
        currentWeapon = null;
        currentPrefab = null;

        OnWeaponUnequipped?.Invoke();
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

    private BaseWeapon GetOrSpawnInstance(BaseWeapon weaponPrefab, WeaponHand targetHand)
    {
        if (spawnedByPrefab.TryGetValue(weaponPrefab, out BaseWeapon existing) && existing != null)
            return existing;

        Transform socket = holderRig != null
            ? holderRig.GetSocket(targetHand)
            : (targetHand == WeaponHand.LeftHand ? leftHandHolder : rightHandHolder);

        if (socket == null) socket = transform;

        BaseWeapon spawned = Instantiate(weaponPrefab, socket);
        spawned.name = weaponPrefab.name;
        spawned.gameObject.SetActive(false);
        spawnedByPrefab[weaponPrefab] = spawned;
        return spawned;
    }

    private WeaponHand ResolveTargetHand(WeaponHand requestedHand, WeaponHand? handOverride)
    {
        if (holderRig != null)
            return holderRig.ResolveHand(requestedHand, handOverride);

        if (handOverride.HasValue && handOverride.Value != WeaponHand.EitherHand)
            return handOverride.Value;

        return requestedHand == WeaponHand.EitherHand ? WeaponHand.RightHand : requestedHand;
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
