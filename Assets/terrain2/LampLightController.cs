using UnityEngine;
using UnityEngine.InputSystem;

public class LampLightController : MonoBehaviour
{
    [Header("Light Reference")]
    public Light torchLight;

    [Header("Base Settings")]
    public float baseIntensity = 2f;
    public float baseRange = 8f;

    [Header("Focused Mode Settings")]
    public float focusedIntensityMultiplier = 1.8f;
    public float focusedRangeMultiplier = 1.6f;
    public bool allowFocusedMode = true;

    [Header("Flicker Settings")]
    public float flickerSpeed = 12f;
    public float flickerStrength = 0.6f;
    public float microFlickerSpeed = 25f;
    public float microFlickerStrength = 0.2f;

    [Header("Sudden Drop Settings")]
    public float dropChance = 0.015f;
    public float dropIntensity = 1.2f;
    public float dropRecoverySpeed = 4f;
    private float currentDrop = 0f;

    [Header("Sputter Settings")]
    public float sputterChance = 0.008f;
    public float sputterDuration = 0.08f;
    private float sputterTimer = 0f;
    private bool isSputtering = false;

    [Header("Range Flicker")]
    public float rangeFlickerAmount = 1.5f;
    public float rangeFlickerSpeed = 6f;

    [Header("Color Settings")]
    public Color deepOrange  = new Color(1f,   0.35f, 0.02f, 1f);
    public Color brightFlame = new Color(1f,   0.75f, 0.2f,  1f);
    public Color whiteHot    = new Color(1f,   0.95f, 0.6f,  1f);
    public float colorSpeed  = 10f;

    [Header("Position Sway")]
    public bool enableSway = true;
    public float swayAmount = 0.04f;
    public float swaySpeed  = 5f;

    private float noiseOffset;
    private Vector3 originalPosition;
    private float targetIntensity;
    private float smoothIntensity;
    private bool isFocused = false;
    private bool isLampEnabled = true; // Track if lamp is on/off

    void Start()
    {
        if (torchLight == null)
            torchLight = GetComponentInChildren<Light>();

        noiseOffset      = Random.Range(0f, 100f);
        originalPosition = transform.localPosition;
        smoothIntensity  = baseIntensity;

        if (torchLight != null)
        {
            torchLight.intensity = baseIntensity;
            torchLight.range     = baseRange;
            torchLight.color     = deepOrange;
        }
    }

    void Update()
    {
        if (torchLight == null) return;

        // Handle lamp toggle with F key
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            isLampEnabled = !isLampEnabled;
            torchLight.enabled = isLampEnabled;
            Debug.Log($"LampLightController: Lamp {(isLampEnabled ? "TURNED ON" : "TURNED OFF")}");
        }

        // If lamp is off, don't update effects
        if (!isLampEnabled)
        {
            return;
        }

        UpdateFlicker();
        UpdateSputter();
        UpdateDrop();
        UpdateColor();
        UpdateRange();

        if (enableSway)
            UpdateSway();

        // Smooth final intensity
        smoothIntensity = Mathf.Lerp(
            smoothIntensity,
            targetIntensity,
            Time.deltaTime * 20f);

        torchLight.intensity = smoothIntensity;
    }

    void UpdateFlicker()
    {
        // Primary slow flicker
        float primary = Mathf.PerlinNoise(
            Time.time * flickerSpeed + noiseOffset, 0f);

        // Micro fast flicker on top
        float micro = Mathf.PerlinNoise(
            Time.time * microFlickerSpeed + noiseOffset, 5f);

        // Turbulence spike
        float turbulence = Mathf.PerlinNoise(
            Time.time * (flickerSpeed * 1.7f) + noiseOffset, 10f);

        // Combine all layers
        float combined = (primary     * 0.5f)
                       + (micro       * 0.3f)
                       + (turbulence  * 0.2f);

        // Apply base intensity
        float effectiveBaseIntensity = baseIntensity;
        if (isFocused)
        {
            effectiveBaseIntensity *= focusedIntensityMultiplier;
        }

        targetIntensity = effectiveBaseIntensity
            + (combined - 0.5f) * flickerStrength * 2f;

        // Clamp to safe range
        targetIntensity = Mathf.Clamp(
            targetIntensity,
            effectiveBaseIntensity * 0.4f,
            effectiveBaseIntensity * 1.6f);
    }

    void UpdateSputter()
    {
        // Random near-extinction sputter
        if (!isSputtering && Random.value < sputterChance)
        {
            isSputtering = true;
            sputterTimer = sputterDuration;
        }

        if (isSputtering)
        {
            sputterTimer    -= Time.deltaTime;
            targetIntensity *= 0.1f; // Nearly goes out

            if (sputterTimer <= 0f)
            {
                isSputtering    = false;
                targetIntensity = baseIntensity * 1.4f; // Flares back up
            }
        }
    }

    void UpdateDrop()
    {
        // Random sudden intensity drop like wind hit
        if (Random.value < dropChance)
            currentDrop = dropIntensity;

        if (currentDrop > 0f)
        {
            targetIntensity -= currentDrop;
            currentDrop      = Mathf.Lerp(
                currentDrop, 0f,
                Time.deltaTime * dropRecoverySpeed);
        }
    }

    void UpdateColor()
    {
        // 3 stage color: deep orange → bright flame → white hot
        float heat = Mathf.PerlinNoise(
            Time.time * colorSpeed + noiseOffset, 20f);

        if (heat < 0.5f)
        {
            torchLight.color = Color.Lerp(
                deepOrange, brightFlame, heat * 2f);
        }
        else
        {
            torchLight.color = Color.Lerp(
                brightFlame, whiteHot, (heat - 0.5f) * 2f);
        }
    }

    void UpdateRange()
    {
        // Range pulses slightly for dynamic shadow movement
        float rangeNoise = Mathf.PerlinNoise(
            Time.time * rangeFlickerSpeed + noiseOffset, 30f);

        torchLight.range = baseRange +
            (rangeNoise - 0.5f) * rangeFlickerAmount * 2f;
    }

    void UpdateSway()
    {
        // Light position sways like a real flame
        float swayX = Mathf.PerlinNoise(
            Time.time * swaySpeed + noiseOffset, 40f) - 0.5f;
        float swayZ = Mathf.PerlinNoise(
            Time.time * swaySpeed + noiseOffset, 50f) - 0.5f;

        transform.localPosition = originalPosition + new Vector3(
            swayX * swayAmount,
            0f,
            swayZ * swayAmount);
    }

    // Public method to check if lamp is currently on
    public bool IsLampOn()
    {
        return torchLight != null && torchLight.enabled && torchLight.intensity > 0.1f;
    }
}