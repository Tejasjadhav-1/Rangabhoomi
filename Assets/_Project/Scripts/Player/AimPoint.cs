using UnityEngine;

/// <summary>
/// Stable eye-level transform that ALL game systems (weapons, AI, raycasts)
/// should use as the aim reference — regardless of FPS or TPS camera mode.
///
/// Place this empty GameObject as a child of the Player root at eye height (~1.7 m).
/// Tag it "AimPoint" in the Inspector.
/// </summary>
public class AimPoint : MonoBehaviour
{
    public static AimPoint Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>World position of the aim origin (eye level).</summary>
    public static Vector3 Position => Instance != null ? Instance.transform.position : Vector3.zero;

    /// <summary>Forward direction the player is aiming (follows horizontal look).</summary>
    public static Vector3 Forward  => Instance != null ? Instance.transform.forward  : Vector3.forward;

    /// <summary>The Transform itself, for parenting or reference.</summary>
    public static Transform Transform => Instance != null ? Instance.transform : null;
}
