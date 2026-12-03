using UnityEngine;

/// <summary>
/// Standalone, gameplay-independent camera shake component.
/// Attach to Main Camera as a child of CameraRig (TPSCameraController moves CameraRig).
/// Knows nothing about weapons, player health, or camera orbit — can be copied to any project
/// or removed at any time with zero effect on gameplay.
/// </summary>
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    [Header("Shake Settings")]
    [SerializeField] private float frequency = 25f;
    [SerializeField] private float maxPositionOffset = 0.12f;
    [SerializeField] private float maxRotationAngle = 2.5f;

    [Header("Default Shake Preset")]
    [Range(0f, 1f)] [SerializeField] private float defaultIntensity = 0.2f;
    [SerializeField] private float defaultDuration = 0.2f;

    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    private float currentIntensity;
    private float shakeDuration;
    private float shakeTimer;
    private float noiseSeed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;
        noiseSeed = Random.Range(0f, 100f);
    }

    private void OnDisable()
    {
        ResetTransform();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f || shakeTimer <= 0f)
        {
            ResetTransform();
            return;
        }

        shakeTimer -= Time.deltaTime;
        float progress = shakeDuration > 0f ? Mathf.Clamp01(shakeTimer / shakeDuration) : 0f;
        float damper = progress * progress; // smooth quadratic ease-out
        float trauma = currentIntensity * damper;

        float t = Time.time * frequency;
        float nx = (Mathf.PerlinNoise(noiseSeed, t) * 2f) - 1f;
        float ny = (Mathf.PerlinNoise(noiseSeed + 13.7f, t) * 2f) - 1f;
        float nr = (Mathf.PerlinNoise(noiseSeed + 29.3f, t) * 2f) - 1f;

        Vector3 posOffset = new Vector3(nx, ny, 0f) * (maxPositionOffset * trauma);
        Vector3 rotOffset = new Vector3(ny * 0.5f, nx * 0.3f, nr) * (maxRotationAngle * trauma);

        transform.localPosition = originalLocalPosition + posOffset;
        transform.localRotation = originalLocalRotation * Quaternion.Euler(rotOffset);
    }

    /// <summary>Triggers a camera shake with the Inspector default intensity and duration.</summary>
    [ContextMenu("Test Shake")]
    public void Shake()
    {
        Shake(defaultIntensity, defaultDuration);
    }

    /// <summary>Triggers a camera shake with custom intensity (0..1) and duration in seconds.</summary>
    public void Shake(float intensity, float duration)
    {
        if (!isActiveAndEnabled || duration <= 0f || intensity <= 0f)
            return;

        float remainingTrauma = shakeDuration > 0f
            ? currentIntensity * Mathf.Clamp01(shakeTimer / shakeDuration)
            : 0f;

        if (intensity >= remainingTrauma)
        {
            currentIntensity = Mathf.Clamp01(intensity);
            shakeDuration = duration;
            shakeTimer = duration;
        }
    }

    /// <summary>Static safe helper so callers never need a scene reference.</summary>
    public static void Play(float intensity, float duration)
    {
        if (Instance != null)
            Instance.Shake(intensity, duration);
    }

    private void ResetTransform()
    {
        transform.localPosition = originalLocalPosition;
        transform.localRotation = originalLocalRotation;
    }
}
