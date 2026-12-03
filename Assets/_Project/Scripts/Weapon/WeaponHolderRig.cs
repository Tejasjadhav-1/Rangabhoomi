using UnityEngine;

/// <summary>
/// Manages physical weapon attachment sockets (LeftHand / RightHand) on the character.
/// Purely structural — knows nothing about weapon stats, input, or animations.
/// </summary>
public class WeaponHolderRig : MonoBehaviour
{
    [Header("Hand Sockets")]
    [SerializeField] private Transform leftHandSocket;
    [SerializeField] private Transform rightHandSocket;

    [Header("Defaults")]
    [Tooltip("Which socket to use when a weapon has EquipHand = EitherHand and no explicit hand override was given.")]
    [SerializeField] private WeaponHand preferredDefaultHand = WeaponHand.RightHand;

    public Transform LeftHandSocket => leftHandSocket;
    public Transform RightHandSocket => rightHandSocket;

    private void Awake()
    {
        AutoFindSockets();
    }

    /// <summary>
    /// Resolves the actual hand (LeftHand or RightHand) for a requested WeaponHand + optional override.
    /// </summary>
    public WeaponHand ResolveHand(WeaponHand requestedHand, WeaponHand? overrideHand = null)
    {
        if (overrideHand.HasValue && overrideHand.Value != WeaponHand.EitherHand)
            return overrideHand.Value;

        if (requestedHand == WeaponHand.EitherHand)
        {
            return preferredDefaultHand == WeaponHand.LeftHand
                ? WeaponHand.LeftHand
                : WeaponHand.RightHand;
        }

        return requestedHand;
    }

    /// <summary>Returns the socket Transform for the resolved hand, falling back safely if one is missing.</summary>
    public Transform GetSocket(WeaponHand resolvedHand)
    {
        AutoFindSockets();

        Transform preferred = resolvedHand == WeaponHand.LeftHand ? leftHandSocket : rightHandSocket;
        if (preferred != null) return preferred;
        return rightHandSocket != null ? rightHandSocket : (leftHandSocket != null ? leftHandSocket : transform);
    }

    /// <summary>Parents a weapon instance into its resolved socket with its configured local offset.</summary>
    public WeaponHand AttachWeapon(BaseWeapon weaponInstance, WeaponHand? overrideHand = null)
    {
        WeaponHand resolvedHand = ResolveHand(weaponInstance.EquipHand, overrideHand);
        Transform socket = GetSocket(resolvedHand);

        if (socket != null && weaponInstance.transform.parent != socket)
            weaponInstance.transform.SetParent(socket, false);

        weaponInstance.transform.localPosition = weaponInstance.EquipLocalPosition;
        weaponInstance.transform.localRotation = Quaternion.Euler(weaponInstance.EquipLocalEulerAngles);
        weaponInstance.transform.localScale = Vector3.one;

        return resolvedHand;
    }

    private void AutoFindSockets()
    {
        if (leftHandSocket == null)
            leftHandSocket = FindChildRecursive(transform, "LeftHandWeaponHolder");
        if (rightHandSocket == null)
            rightHandSocket = FindChildRecursive(transform, "RightHandWeaponHolder");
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
