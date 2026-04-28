using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

[RequireComponent(typeof(Image))]
public class ScreenVignetteController : MonoBehaviour
{
    private static ScreenVignetteController instance;

    [Header("Vignette Settings")]
    public float maxVignetteIntensity = 0.8f;
    public float vignetteRange = 15f; // Distance at which vignette starts
    public float vignetteFadeSpeed = 2f;
    public Color vignetteColor = Color.black;

    [Header("Heartbeat Pulse")]
    public bool enableHeartbeatPulse = true;
    public float pulseStartDistance = 10f;
    public float pulseMaxAlpha = 0.18f;
    public float pulseMinFrequency = 1.2f;
    public float pulseMaxFrequency = 3.6f;
    public float pulseScaleAmount = 0.04f;

    [Header("Camera Shake")]
    public bool enableCameraShake = true;
    public float shakeStartDistance = 8f;
    public float maxShakeDistance = 0.08f;
    public float shakeFrequency = 18f;

    private Image vignetteImage;
    private RectTransform vignetteRectTransform;
    private Transform playerTransform;
    private Transform monsterTransform;
    private Transform cameraShakeTarget;
    private Vector3 originalCameraTargetLocalPosition;
    private float currentIntensity = 0f;
    private float pulseTime = 0f;
    private float scareBoostAlpha = 0f;
    private Coroutine scareBoostRoutine;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        vignetteImage = GetComponent<Image>();
        if (vignetteImage == null)
        {
            Debug.LogError("ScreenVignetteController: Image component required!");
            enabled = false;
            return;
        }

        vignetteRectTransform = GetComponent<RectTransform>();

        // Find player
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;

            FirstPersonController controller = playerObj.GetComponent<FirstPersonController>();
            if (controller != null && controller.CinemachineCameraTarget != null)
            {
                cameraShakeTarget = controller.CinemachineCameraTarget.transform;
                originalCameraTargetLocalPosition = cameraShakeTarget.localPosition;
            }
        }
        else
        {
            Debug.LogWarning("ScreenVignetteController: Player not found with tag 'Player'");
        }

        // Find monster (assuming it has RandomRoam script)
        RandomRoam monsterScript = FindObjectOfType<RandomRoam>();
        if (monsterScript != null)
        {
            monsterTransform = monsterScript.transform;
        }
        else
        {
            Debug.LogWarning("ScreenVignetteController: Monster (RandomRoam) not found!");
        }

        // Set initial vignette to transparent
        Color initialColor = vignetteImage.color;
        initialColor.r = vignetteColor.r;
        initialColor.g = vignetteColor.g;
        initialColor.b = vignetteColor.b;
        initialColor.a = 0f;
        vignetteImage.color = initialColor;
    }

    void Update()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        if (monsterTransform == null)
        {
            RandomRoam monsterScript = FindObjectOfType<RandomRoam>();
            if (monsterScript != null)
            {
                monsterTransform = monsterScript.transform;
            }
        }

        float distanceToMonster = float.PositiveInfinity;
        float targetIntensity = scareBoostAlpha;
        bool hasMonsterDistance = playerTransform != null && monsterTransform != null;

        if (hasMonsterDistance)
        {
            distanceToMonster = Vector3.Distance(playerTransform.position, monsterTransform.position);

            if (distanceToMonster <= vignetteRange)
            {
                float normalizedDistance = distanceToMonster / vignetteRange;
                targetIntensity = Mathf.Max(targetIntensity, maxVignetteIntensity * (1f - normalizedDistance));
            }
        }

        // Smoothly transition to target intensity
        currentIntensity = Mathf.Lerp(currentIntensity, targetIntensity, Time.deltaTime * vignetteFadeSpeed);

        float pulseAlpha = 0f;
        float pulseScale = 1f;
        if (enableHeartbeatPulse && hasMonsterDistance && distanceToMonster <= pulseStartDistance)
        {
            float normalizedPulse = 1f - Mathf.Clamp01(distanceToMonster / pulseStartDistance);
            float pulseFrequency = Mathf.Lerp(pulseMinFrequency, pulseMaxFrequency, normalizedPulse);
            pulseTime += Time.deltaTime * pulseFrequency;

            float pulseWave = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(pulseTime * Mathf.PI)), 3f);
            pulseAlpha = pulseWave * pulseMaxAlpha * normalizedPulse;
            pulseScale = 1f + (pulseWave * pulseScaleAmount * normalizedPulse);
        }
        else
        {
            pulseTime = 0f;
        }

        // Apply vignette
        Color vignetteColor = vignetteImage.color;
        vignetteColor.r = this.vignetteColor.r;
        vignetteColor.g = this.vignetteColor.g;
        vignetteColor.b = this.vignetteColor.b;
        vignetteColor.a = Mathf.Clamp01(currentIntensity + pulseAlpha);
        vignetteImage.color = vignetteColor;

        if (vignetteRectTransform != null)
        {
            vignetteRectTransform.localScale = new Vector3(pulseScale, pulseScale, 1f);
        }

        if (hasMonsterDistance)
        {
            UpdateCameraShake(distanceToMonster);
        }
    }

    private void UpdateCameraShake(float distanceToMonster)
    {
        if (!enableCameraShake || cameraShakeTarget == null)
            return;

        if (distanceToMonster > shakeStartDistance)
        {
            cameraShakeTarget.localPosition = Vector3.Lerp(
                cameraShakeTarget.localPosition,
                originalCameraTargetLocalPosition,
                Time.deltaTime * 10f);
            return;
        }

        float normalizedShake = 1f - Mathf.Clamp01(distanceToMonster / shakeStartDistance);
        float currentShakeAmount = maxShakeDistance * normalizedShake;

        float shakeX = (Mathf.PerlinNoise(Time.time * shakeFrequency, 0f) - 0.5f) * 2f * currentShakeAmount;
        float shakeY = (Mathf.PerlinNoise(0f, Time.time * shakeFrequency) - 0.5f) * 2f * currentShakeAmount;
        Vector3 targetOffset = originalCameraTargetLocalPosition + new Vector3(shakeX, shakeY, 0f);

        cameraShakeTarget.localPosition = Vector3.Lerp(
            cameraShakeTarget.localPosition,
            targetOffset,
            Time.deltaTime * 16f);
    }

    private void OnDisable()
    {
        RestoreVisualState();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        RestoreVisualState();
    }

    private void RestoreVisualState()
    {
        if (vignetteRectTransform != null)
        {
            vignetteRectTransform.localScale = Vector3.one;
        }

        if (cameraShakeTarget != null)
        {
            cameraShakeTarget.localPosition = originalCameraTargetLocalPosition;
        }
    }

    // Static method to create vignette UI if it doesn't exist
    public static void CreateVignetteUI()
    {
        // Check if vignette already exists
        if (GameObject.Find("MonsterVignette") != null)
            return;

        // Create Canvas
        GameObject canvasObj = new GameObject("MonsterVignetteCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // Make sure it's on top

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObj.AddComponent<GraphicRaycaster>();

        // Create Vignette Image
        GameObject vignetteObj = new GameObject("MonsterVignette");
        vignetteObj.transform.SetParent(canvasObj.transform, false);

        Image vignetteImage = vignetteObj.AddComponent<Image>();
        vignetteImage.color = Color.black;
        vignetteImage.raycastTarget = false;

        // Set up RectTransform to cover entire screen
        RectTransform rectTransform = vignetteObj.GetComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        // Add the vignette controller
        ScreenVignetteController controller = vignetteObj.AddComponent<ScreenVignetteController>();

        Debug.Log("Monster Vignette UI created!");
    }

    public static void TriggerScareBoost(float intensity, float holdDuration, float fadeOutDuration)
    {
        if (instance == null)
        {
            CreateVignetteUI();
            instance = FindObjectOfType<ScreenVignetteController>();
        }

        if (instance == null)
        {
            return;
        }

        instance.PlayScareBoost(intensity, holdDuration, fadeOutDuration);
    }

    private void PlayScareBoost(float intensity, float holdDuration, float fadeOutDuration)
    {
        if (scareBoostRoutine != null)
        {
            StopCoroutine(scareBoostRoutine);
        }

        scareBoostRoutine = StartCoroutine(ScareBoostRoutine(Mathf.Clamp01(intensity), holdDuration, fadeOutDuration));
    }

    private IEnumerator ScareBoostRoutine(float intensity, float holdDuration, float fadeOutDuration)
    {
        scareBoostAlpha = Mathf.Max(scareBoostAlpha, intensity);

        if (holdDuration > 0f)
        {
            yield return new WaitForSeconds(holdDuration);
        }

        float startAlpha = scareBoostAlpha;
        float elapsed = 0f;
        float duration = Mathf.Max(0.0001f, fadeOutDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            scareBoostAlpha = Mathf.Lerp(startAlpha, 0f, elapsed / duration);
            yield return null;
        }

        scareBoostAlpha = 0f;
        scareBoostRoutine = null;
    }
}
