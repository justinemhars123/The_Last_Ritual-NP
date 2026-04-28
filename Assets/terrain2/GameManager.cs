using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public event Action<int> CandleLitEvent;

    [Header("UI")]
    public CandleTrackerUI candleTrackerUI;
    public TextMeshProUGUI ritualText;
    public TextMeshProUGUI completionText;

    [Header("Ritual Glow")]
    public Transform ritualCircleRoot;
    public Renderer[] ritualCircleRenderers;
    public Color ritualCircleGlowColor = new Color(1f, 0.6f, 0.2f);
    public float ritualGlowSpeed = 1.5f;
    public float ritualGlowDelay = 0.2f;
    public bool ritualGlowPulse = true;
    public float ritualGlowPulseSpeed = 2f;
    public float ritualGlowPulseAmount = 0.25f;
    public bool ritualGlowUseLight = true;
    public Light ritualGlowLight;
    public float ritualGlowLightIntensity = 20f;
    public float ritualGlowLightRange = 12f;
    public Color ritualGlowLightColor = new Color(1f, 0.8f, 0.4f);

    private Material[] ritualCircleMaterials;
    private Light ritualCircleLightInstance;

    [Header("Settings")]
    public int totalCandles = 3;
    public string ritualStartedMessage = "All 3 candles are lit. The ritual has begun. Gather the ritual items hidden across the forest.";
    public string completionMessage = "Ritual complete. You have finished the ritual.";
    public bool pauseOnComplete = true;
    public GameObject atmLeavesB;
    private int candlesLit = 0;
    private bool ritualStarted = false;
    private bool gameCompleted = false;

    [Header("Fade Settings")]
    public float displayDuration = 2f;
    public float fadeDuration = 1.5f;
    private float fadeTimer = 0f;
    private bool isFading = false;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Hide ritual and completion text at start
        if (ritualText != null)
        {
            ritualText.gameObject.SetActive(false);
            ritualText.alpha = 1f;
        }

        if (completionText != null)
        {
            completionText.gameObject.SetActive(false);
        }

        if (candleTrackerUI != null)
        {
            candleTrackerUI.UpdateCandles(candlesLit, totalCandles, false);
        }

        if (atmLeavesB != null)
        {
            atmLeavesB.SetActive(false);
        }

        InitializeRitualCircleGlow();
        InitializeRitualGlowLight();
    }

    private void InitializeRitualCircleGlow()
    {
        Renderer[] renderers = ritualCircleRenderers;

        if ((renderers == null || renderers.Length == 0) && ritualCircleRoot != null)
        {
            renderers = ritualCircleRoot.GetComponentsInChildren<Renderer>(true);
        }

        if (renderers == null || renderers.Length == 0)
        {
            Debug.LogWarning("GameManager: No ritual circle renderers found.");
            return;
        }

        Debug.Log($"GameManager: ritualCircleRoot={ritualCircleRoot?.name}, renderers={renderers.Length}");
        ritualCircleMaterials = new Material[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer rend = renderers[i];
            if (rend == null)
                continue;

            Material mat = rend.material;
            ritualCircleMaterials[i] = mat;

            if (mat != null && mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", Color.black);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }
    }

    private void InitializeRitualGlowLight()
    {
        if (!ritualGlowUseLight)
            return;

        if (ritualGlowLight != null)
        {
            ritualCircleLightInstance = ritualGlowLight;
            ritualCircleLightInstance.enabled = false;
            return;
        }

        if (ritualCircleRoot == null)
            return;

        ritualCircleLightInstance = ritualCircleRoot.GetComponentInChildren<Light>(true);
        if (ritualCircleLightInstance != null)
        {
            ritualCircleLightInstance.enabled = false;
            return;
        }

        GameObject lightGO = new GameObject("Ritual Glow Light");
        lightGO.transform.SetParent(ritualCircleRoot, false);
        lightGO.transform.localPosition = Vector3.up * 0.5f;
        Light pointLight = lightGO.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.range = ritualGlowLightRange;
        pointLight.intensity = 0f;
        pointLight.color = ritualGlowLightColor;
        pointLight.enabled = false;
        pointLight.shadows = LightShadows.None;
        pointLight.renderMode = LightRenderMode.ForcePixel;
        ritualCircleLightInstance = pointLight;
        Debug.Log("GameManager: Created ritual glow light at ritualCircleRoot.");
    }

    void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Handle fading
        if (isFading && ritualText != null)
        {
            fadeTimer -= Time.deltaTime;

            if (fadeTimer <= fadeDuration)
            {
                float alpha = fadeTimer / fadeDuration;
                ritualText.alpha = Mathf.Clamp01(alpha);
            }

            if (fadeTimer <= 0f)
            {
                isFading = false;
                ritualText.gameObject.SetActive(false);
                ritualText.alpha = 1f;
            }
        }
    }

    public void CandleLit()
    {
        if (gameCompleted || candlesLit >= totalCandles)
            return;

        candlesLit++;
        CandleLitEvent?.Invoke(candlesLit);

        if (candleTrackerUI != null)
            candleTrackerUI.UpdateCandles(candlesLit, totalCandles);

        Debug.Log("Candles lit: " + candlesLit);

        if (candlesLit >= totalCandles && !ritualStarted)
            StartCoroutine(BeginRitualSequence());
    }

    // Public method to get current candles lit count
    public int GetCandlesLit()
    {
        return candlesLit;
    }

    public bool HasLitAllCandles()
    {
        return candlesLit >= totalCandles;
    }

    // Public method to check if the ritual phase has started
    public bool IsRitualActive()
    {
        return ritualStarted;
    }

    public void CompleteRitual()
    {
        if (!ritualStarted || gameCompleted)
            return;

        StartCoroutine(RitualCompleteSequence());
    }

    private IEnumerator BeginRitualSequence()
    {
        ritualStarted = true;
        Debug.Log("All candles lit! Ritual begins!");

        if (ritualText != null)
        {
            ritualText.gameObject.SetActive(true);
            ritualText.text = ritualStartedMessage;
            ritualText.alpha = 1f;
            fadeTimer = displayDuration + fadeDuration;
            isFading = true;
        }

        if (ritualCircleMaterials != null && ritualCircleMaterials.Length > 0)
        {
            StartCoroutine(RitualCircleGlowRoutine());
        }

        if (ritualCircleLightInstance != null)
        {
            ritualCircleLightInstance.enabled = true;
            StartCoroutine(RitualCircleLightRoutine());
            Debug.Log("GameManager: Started ritual circle light routine.");
        }

        if (atmLeavesB != null)
        {
            atmLeavesB.SetActive(true);
            Debug.Log("GameManager: ATM_Leaves_B activated after candle ritual.");
        }

        yield break;
    }

    private IEnumerator RitualCompleteSequence()
    {
        if (gameCompleted)
            yield break;

        gameCompleted = true;
        Debug.Log("GameManager: Ritual completed after all objectives were gathered.");

        yield return new WaitForSeconds(displayDuration + fadeDuration);

        if (completionText != null)
        {
            completionText.gameObject.SetActive(true);
            completionText.text = completionMessage;
        }
    }

    private IEnumerator RitualCircleGlowRoutine()
    {
        if (ritualCircleMaterials == null || ritualCircleMaterials.Length == 0)
            yield break;

        Debug.Log($"GameManager: RitualCircleGlowRoutine start with {ritualCircleMaterials.Length} materials.");

        if (ritualGlowDelay > 0f)
            yield return new WaitForSeconds(ritualGlowDelay);

        float elapsed = 0f;
        bool[] hasEmission = new bool[ritualCircleMaterials.Length];
        for (int i = 0; i < ritualCircleMaterials.Length; i++)
        {
            Material mat = ritualCircleMaterials[i];
            if (mat != null && mat.HasProperty("_EmissionColor"))
            {
                hasEmission[i] = true;
                mat.EnableKeyword("_EMISSION");
            }
        }

        while (elapsed < ritualGlowSpeed)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ritualGlowSpeed);
            Color emission = Color.Lerp(Color.black, ritualCircleGlowColor, t);

            for (int i = 0; i < ritualCircleMaterials.Length; i++)
            {
                if (!hasEmission[i])
                    continue;

                ritualCircleMaterials[i].SetColor("_EmissionColor", emission);
            }

            yield return null;
        }

        for (int i = 0; i < ritualCircleMaterials.Length; i++)
        {
            if (!hasEmission[i])
                continue;

            ritualCircleMaterials[i].SetColor("_EmissionColor", ritualCircleGlowColor);
        }

        if (!ritualGlowPulse)
            yield break;

        while (true)
        {
            float pulse = 1f + Mathf.Sin(Time.time * ritualGlowPulseSpeed) * ritualGlowPulseAmount;
            Color emission = ritualCircleGlowColor * pulse;

            for (int i = 0; i < ritualCircleMaterials.Length; i++)
            {
                if (!hasEmission[i])
                    continue;

                ritualCircleMaterials[i].SetColor("_EmissionColor", emission);
            }

            yield return null;
        }
    }

    private IEnumerator RitualCircleLightRoutine()
    {
        if (ritualCircleLightInstance == null)
            yield break;

        float elapsed = 0f;
        while (elapsed < ritualGlowSpeed)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ritualGlowSpeed);
            ritualCircleLightInstance.intensity = Mathf.Lerp(0f, ritualGlowLightIntensity, t);
            ritualCircleLightInstance.range = Mathf.Lerp(0.1f, ritualGlowLightRange, t);
            ritualCircleLightInstance.color = ritualGlowLightColor;
            yield return null;
        }

        if (!ritualGlowPulse)
            yield break;

        float baseIntensity = ritualGlowLightIntensity;
        while (true)
        {
            float pulse = 1f + Mathf.Sin(Time.time * ritualGlowPulseSpeed) * ritualGlowPulseAmount;
            ritualCircleLightInstance.intensity = baseIntensity * pulse;
            yield return null;
        }
    }
}
