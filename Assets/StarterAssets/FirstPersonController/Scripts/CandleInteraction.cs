using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class CandleInteraction : MonoBehaviour
{
    [Header("Candle Parts")]
    public GameObject flameVFX;
    public GameObject smokeVFX;
    public AudioSource candleAudio;
    public Light candleLight;
    public Renderer wickRenderer;

    [Header("Interaction")]
    public float interactDistance = 3f;
    public float lightDelay = 1.5f;
    public float interactLookAngle = 24f;
    public float interactHeightOffset = 0.25f;
    public LayerMask interactionObstructionLayers = Physics.DefaultRaycastLayers;
    public TextMeshProUGUI promptText;
    public Image loadingCircle;

    private static TextMeshProUGUI sharedPromptText;
    private static Image sharedLoadingBackground;
    private static Image sharedLoadingCircle;
    private static CandleInteraction activeLightingCandle;
    private static bool sharedUICreated = false;
    private static int candlesInRange = 0;

    private Transform player;
    private Transform playerView;
    private bool isLit = false;
    private bool isPlayerInRange = false;
    private Coroutine lightingCoroutine;
    private Material wickMaterial;
    private bool wickHasEmission = false;
    private bool wickHasWickColor = false;
    private bool wickHasColor01 = false;
    private bool wickHasColor = false;
    private bool wickHasBaseColor = false;
    private Color wickEmissionColor = Color.black;
    private Color wickBaseColor = Color.black;
    private Color wickDefaultColor = new Color(0.18f, 0.10f, 0.05f);

    [Header("Wick Flicker")]
    public Color wickFlickerColor = new Color(1f, 0.7f, 0.3f);
    public float wickFlickerMinStrength = 0.2f;
    public float wickFlickerMaxStrength = 1.5f;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;

        if (Camera.main != null)
            playerView = Camera.main.transform;

        if (flameVFX) flameVFX.SetActive(false);
        if (smokeVFX) smokeVFX.SetActive(false);
        if (candleLight) candleLight.enabled = false;
        if (candleAudio) candleAudio.Stop();
        if (wickRenderer)
        {
            wickRenderer.enabled = false;
            Material baseMaterial = wickRenderer.sharedMaterial;
            if (baseMaterial != null)
            {
                wickMaterial = new Material(baseMaterial);
                wickRenderer.sharedMaterial = wickMaterial;

                if (wickMaterial.HasProperty("_EmissionColor"))
                {
                    wickHasEmission = true;
                    wickEmissionColor = wickMaterial.GetColor("_EmissionColor");
                    wickMaterial.SetColor("_EmissionColor", Color.black);
                    wickMaterial.EnableKeyword("_EMISSION");
                }

                if (wickMaterial.HasProperty("_WickColor"))
                {
                    wickHasWickColor = true;
                    wickBaseColor = wickMaterial.GetColor("_WickColor");
                    wickMaterial.SetColor("_WickColor", wickDefaultColor);
                }
                else if (wickMaterial.HasProperty("_Color01"))
                {
                    wickHasColor01 = true;
                    wickBaseColor = wickMaterial.GetColor("_Color01");
                    wickMaterial.SetColor("_Color01", wickDefaultColor);
                }
                else if (wickMaterial.HasProperty("_BaseColor"))
                {
                    wickHasBaseColor = true;
                    wickBaseColor = wickMaterial.GetColor("_BaseColor");
                    wickMaterial.SetColor("_BaseColor", wickDefaultColor);
                }
                else if (wickMaterial.HasProperty("_Color"))
                {
                    wickHasColor = true;
                    wickBaseColor = wickMaterial.GetColor("_Color");
                    wickMaterial.SetColor("_Color", wickDefaultColor);
                }
            }
        }

        if (sharedPromptText == null && promptText != null)
        {
            sharedPromptText = promptText;
        }

        if (sharedLoadingCircle == null && loadingCircle != null)
        {
            sharedLoadingCircle = loadingCircle;
        }

        if (!sharedUICreated)
        {
            CreateSharedUI();
            sharedUICreated = true;
        }

        if (promptText == null) promptText = sharedPromptText;
        if (loadingCircle == null) loadingCircle = sharedLoadingCircle;

        if (promptText)
        {
            promptText.gameObject.SetActive(false);
            promptText.text = "Hold E to light candle";
        }

        if (sharedLoadingBackground) sharedLoadingBackground.gameObject.SetActive(false);
        if (loadingCircle) loadingCircle.gameObject.SetActive(false);
    }

    void Update()
    {
        if (player == null || Keyboard.current == null) return;

        if (playerView == null && Camera.main != null)
        {
            playerView = Camera.main.transform;
        }

        bool canInteract = !isLit && IsCandleInFocus();

        if (canInteract && !isPlayerInRange)
        {
            isPlayerInRange = true;
            candlesInRange++;
        }
        else if (!canInteract && isPlayerInRange)
        {
            isPlayerInRange = false;
            candlesInRange = Mathf.Max(0, candlesInRange - 1);
        }

        if (canInteract)
        {
            if (promptText && lightingCoroutine == null)
            {
                promptText.gameObject.SetActive(true);
                promptText.text = "Hold E to light candle";
            }

            if (Keyboard.current.eKey.wasPressedThisFrame && lightingCoroutine == null)
            {
                activeLightingCandle = this;
                lightingCoroutine = StartCoroutine(DelayLightCandle());
            }
        }
        else if (promptText && candlesInRange == 0 && lightingCoroutine == null)
        {
            promptText.gameObject.SetActive(false);
        }

        if (!canInteract)
        {
            CancelLighting();
        }
    }

    private IEnumerator DelayLightCandle()
    {
        float timer = 0f;

        if (promptText)
        {
            promptText.gameObject.SetActive(false);
        }

        if (sharedLoadingBackground)
        {
            sharedLoadingBackground.gameObject.SetActive(true);
        }

        if (loadingCircle)
        {
            loadingCircle.gameObject.SetActive(true);
            loadingCircle.fillAmount = 0f;
        }

        if (wickRenderer)
        {
            wickRenderer.enabled = true;
        }

        while (timer < lightDelay)
        {
            if (player == null || activeLightingCandle != this)
            {
                CancelLighting();
                yield break;
            }

            if (!Keyboard.current.eKey.isPressed)
            {
                CancelLighting();
                yield break;
            }

            if (playerView == null && Camera.main != null)
            {
                playerView = Camera.main.transform;
            }

            bool stillInView = IsCandleInFocus();
            if (!stillInView)
            {
                CancelLighting();
                yield break;
            }

            timer += Time.deltaTime;
            float progress = Mathf.Clamp01(timer / lightDelay);

            if (loadingCircle) loadingCircle.fillAmount = progress;

            if (wickMaterial != null)
            {
                float flicker = Mathf.Clamp01(Mathf.Lerp(wickFlickerMinStrength, wickFlickerMaxStrength, progress) + Random.Range(-0.25f, 0.25f));
                Color emissionColor = wickFlickerColor * flicker;

                if (wickHasEmission)
                {
                    wickMaterial.SetColor("_EmissionColor", emissionColor);
                    if (flicker > 0.01f)
                        wickMaterial.EnableKeyword("_EMISSION");
                    else
                        wickMaterial.DisableKeyword("_EMISSION");
                }

                if (wickHasWickColor)
                {
                    float baseLerp = Mathf.Clamp01(flicker * 0.2f + 0.05f);
                    wickMaterial.SetColor("_WickColor", Color.Lerp(wickDefaultColor, wickFlickerColor * 0.5f, baseLerp));
                }
                else if (wickHasColor01)
                {
                    float baseLerp = Mathf.Clamp01(flicker * 0.2f + 0.05f);
                    wickMaterial.SetColor("_Color01", Color.Lerp(wickDefaultColor, wickFlickerColor * 0.5f, baseLerp));
                }
                else if (wickHasBaseColor)
                {
                    float baseLerp = Mathf.Clamp01(flicker * 0.2f + 0.05f);
                    wickMaterial.SetColor("_BaseColor", Color.Lerp(wickDefaultColor, wickFlickerColor * 0.5f, baseLerp));
                }
                else if (wickHasColor)
                {
                    float baseLerp = Mathf.Clamp01(flicker * 0.2f + 0.05f);
                    wickMaterial.SetColor("_Color", Color.Lerp(wickDefaultColor, wickFlickerColor * 0.5f, baseLerp));
                }
            }

            yield return null;
        }

        LightCandle();
        lightingCoroutine = null;
    }

    private bool IsCandleInFocus()
    {
        Transform interactionView = playerView != null ? playerView : player;
        if (interactionView == null)
        {
            return false;
        }

        Transform focusTarget = GetFocusTarget();
        float effectiveDistance = Mathf.Max(interactDistance, 2.5f);
        float effectiveAngle = Mathf.Max(interactLookAngle, 36f);

        // Candles are small props and often sit near foliage or uneven terrain.
        // Use a focus cone without strict obstruction raycasts so interaction stays reliable.
        return InteractionViewUtility.IsTargetInView(
            interactionView,
            focusTarget,
            effectiveDistance,
            effectiveAngle,
            0,
            interactHeightOffset);
    }

    private Transform GetFocusTarget()
    {
        if (candleLight != null)
        {
            return candleLight.transform;
        }

        if (flameVFX != null)
        {
            return flameVFX.transform;
        }

        if (wickRenderer != null)
        {
            return wickRenderer.transform;
        }

        return transform;
    }

    private void CancelLighting()
    {
        if (activeLightingCandle != this)
            return;

        if (lightingCoroutine != null)
        {
            StopCoroutine(lightingCoroutine);
            lightingCoroutine = null;
        }

        activeLightingCandle = null;

        if (promptText && candlesInRange == 0)
        {
            promptText.text = "Hold E to light candle";
            promptText.gameObject.SetActive(false);
        }

        if (sharedLoadingBackground) sharedLoadingBackground.gameObject.SetActive(false);
        if (loadingCircle) loadingCircle.gameObject.SetActive(false);
        if (wickRenderer && !isLit)
        {
            wickRenderer.enabled = false;
        }

        if (wickMaterial != null)
        {
            if (wickHasEmission)
            {
                wickMaterial.SetColor("_EmissionColor", wickEmissionColor);
                wickMaterial.DisableKeyword("_EMISSION");
            }
            if (wickHasWickColor)
            {
                wickMaterial.SetColor("_WickColor", wickBaseColor);
            }
            else if (wickHasColor01)
            {
                wickMaterial.SetColor("_Color01", wickBaseColor);
            }
            else if (wickHasBaseColor)
            {
                wickMaterial.SetColor("_BaseColor", wickBaseColor);
            }
            else if (wickHasColor)
            {
                wickMaterial.SetColor("_Color", wickBaseColor);
            }
        }
    }

    void CreateSharedUI()
    {
        if (sharedPromptText != null && sharedLoadingCircle != null)
            return;

        GameObject canvasGO = new GameObject("CandleInteraction UI Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGO.AddComponent<GraphicRaycaster>();
        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer != -1)
            canvasGO.layer = uiLayer;

        if (sharedPromptText == null)
        {
            GameObject promptGO = new GameObject("CandleInteraction Prompt");
            promptGO.transform.SetParent(canvas.transform, false);
            promptGO.transform.SetAsLastSibling();
            TextMeshProUGUI promptTMP = promptGO.AddComponent<TextMeshProUGUI>();
            promptTMP.fontSize = 28;
            promptTMP.alignment = TextAlignmentOptions.Center;
            promptTMP.color = Color.white;
            promptTMP.text = "Hold E to light candle";
            RectTransform promptRT = promptTMP.rectTransform;
            promptRT.anchorMin = new Vector2(0.5f, 0f);
            promptRT.anchorMax = new Vector2(0.5f, 0f);
            promptRT.pivot = new Vector2(0.5f, 0f);
            promptRT.anchoredPosition = new Vector2(0f, 160f);
            promptRT.sizeDelta = new Vector2(800f, 60f);
            sharedPromptText = promptTMP;
        }

        if (sharedLoadingCircle == null)
        {
            int textureSize = 128;
            Texture2D circleTex = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(textureSize / 2f, textureSize / 2f);
            float radius = textureSize * 0.45f;
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alpha = dist <= radius ? 1f : 0f;
                    circleTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            circleTex.Apply();
            Sprite circleSprite = Sprite.Create(circleTex, new Rect(0, 0, textureSize, textureSize), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);

            GameObject bgGO = new GameObject("CandleInteraction LoadingBackground");
            bgGO.transform.SetParent(canvas.transform, false);
            bgGO.transform.SetAsLastSibling();
            Image bgImage = bgGO.AddComponent<Image>();
            bgImage.sprite = circleSprite;
            bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.75f);
            RectTransform bgRT = bgImage.rectTransform;
            bgRT.anchorMin = new Vector2(0.5f, 0f);
            bgRT.anchorMax = new Vector2(0.5f, 0f);
            bgRT.pivot = new Vector2(0.5f, 0.5f);
            bgRT.anchoredPosition = new Vector2(0f, 140f);
            bgRT.sizeDelta = new Vector2(100f, 100f);
            sharedLoadingBackground = bgImage;

            GameObject circleGO = new GameObject("CandleInteraction LoadingCircle");
            circleGO.transform.SetParent(bgGO.transform, false);
            circleGO.transform.SetAsLastSibling();
            Image circleImage = circleGO.AddComponent<Image>();
            circleImage.sprite = circleSprite;
            circleImage.color = new Color(1.0f, 1.0f, 1.0f);
            circleImage.type = Image.Type.Filled;
            circleImage.fillMethod = Image.FillMethod.Radial360;
            circleImage.fillOrigin = (int)Image.Origin360.Top;
            circleImage.fillClockwise = true;
            circleImage.fillAmount = 0f;
            RectTransform circleRT = circleImage.rectTransform;
            circleRT.anchorMin = new Vector2(0.5f, 0.5f);
            circleRT.anchorMax = new Vector2(0.5f, 0.5f);
            circleRT.pivot = new Vector2(0.5f, 0.5f);
            circleRT.anchoredPosition = Vector2.zero;
            circleRT.sizeDelta = new Vector2(80f, 80f);
            sharedLoadingCircle = circleImage;

        }
    }

    void LightCandle()
    {
        isLit = true;
        if (flameVFX) flameVFX.SetActive(true);
        if (smokeVFX) smokeVFX.SetActive(true);
        if (candleLight) candleLight.enabled = true;
        if (candleAudio) candleAudio.Play();
        if (promptText) promptText.gameObject.SetActive(false);
        if (sharedLoadingBackground) sharedLoadingBackground.gameObject.SetActive(false);
        if (loadingCircle) loadingCircle.gameObject.SetActive(false);
        if (wickRenderer) wickRenderer.enabled = true;
        if (wickMaterial != null)
        {
            if (wickHasEmission)
            {
                wickMaterial.SetColor("_EmissionColor", wickFlickerColor * wickFlickerMaxStrength);
                wickMaterial.EnableKeyword("_EMISSION");
            }
            if (wickHasWickColor)
            {
                wickMaterial.SetColor("_WickColor", wickDefaultColor);
            }
            else if (wickHasColor01)
            {
                wickMaterial.SetColor("_Color01", wickDefaultColor);
            }
            else if (wickHasBaseColor)
            {
                wickMaterial.SetColor("_BaseColor", wickDefaultColor);
            }
            else if (wickHasColor)
            {
                wickMaterial.SetColor("_Color", wickDefaultColor);
            }
        }
        activeLightingCandle = null;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.CandleLit();
        }
    }
}
