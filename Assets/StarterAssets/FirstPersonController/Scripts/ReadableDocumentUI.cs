using System.IO;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ReadableDocumentUI : MonoBehaviour
{
    private static ReadableDocumentUI instance;
    private const string DefaultGuideTitle = "Ritual Mechanics";
    private const string DefaultGuideBody =
        "Objective:\n" +
        "Light all 3 candles hidden across the forest to begin the ritual.\n" +
        "Once the ritual starts, the monster becomes more dangerous.\n" +
        "After that, gather all ritual objectives hidden around the map and return to the ritual circle.\n\n" +
        "Ritual Items:\n" +
        "1. Candles (3 total)\n" +
        "   Lighting every candle begins the ritual phase and awakens the forest's dark presence.\n\n" +
        "2. Herbs\n" +
        "   Sacred herbs used to cleanse the ritual ground and prepare the forest shrine for the final rite.\n\n" +
        "3. Salt\n" +
        "   A protective ward scattered around the ritual circle to hold back hostile spirits during the ceremony.\n\n" +
        "4. Blood Chalice\n" +
        "   A cursed vessel filled with blood moon energy, offered at the altar to awaken the ritual.\n\n" +
        "5. Blood Moon Totem\n" +
        "   An ancient effigy tied to the forest's dark power, used to anchor the portal once the ritual begins.\n\n" +
        "How to Win:\n" +
        "Search the forest, light all 3 candles, then gather every ritual objective scattered across the map.\n" +
        "When the ritual has started and all objectives are collected, return to the ritual circle and complete the rite.";

    [SerializeField] private CanvasGroup panelCanvasGroup;
    [SerializeField] private CanvasGroup guideIconCanvasGroup;
    [SerializeField] private Image panelBackgroundImage;
    [SerializeField] private Image contentTintImage;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI bodyText;
    [SerializeField] private TextMeshProUGUI closeHintText;
    [SerializeField] private ScrollRect bodyScrollRect;
    [SerializeField] private RectTransform panelRect;

    private StarterAssetsInputs playerInputs;
    private bool isOpen;
    private bool isShowingGuideImage;
    private Vector2 defaultPanelSize = new Vector2(960f, 700f);
    private static Sprite journalBackgroundSprite;
    private static Sprite guideOverlaySprite;
    private static Sprite generatedJournalSprite;

    public static bool IsDocumentOpen => instance != null && instance.isOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapGuide()
    {
        EnsureCreated();
    }

    public static void OpenDocument(string documentTitle, string documentBody)
    {
        EnsureCreated();
        instance.ShowDocument(documentTitle, documentBody);
    }

    public static void OpenGuide()
    {
        EnsureCreated();
        instance.ShowGuideImage();
    }

    private static void EnsureCreated()
    {
        if (instance != null)
        {
            return;
        }

        instance = FindObjectOfType<ReadableDocumentUI>();
        if (instance != null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("Readable Document Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1100;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObject.AddComponent<GraphicRaycaster>();
        DontDestroyOnLoad(canvasObject);

        GameObject guideIconObject = new GameObject("Ritual Guide Icon", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        guideIconObject.transform.SetParent(canvasObject.transform, false);
        CanvasGroup guideGroup = guideIconObject.GetComponent<CanvasGroup>();
        Image guideImage = guideIconObject.GetComponent<Image>();
        guideImage.color = new Color(0.88f, 0.83f, 0.69f, 0.95f);

        RectTransform guideRect = guideIconObject.GetComponent<RectTransform>();
        guideRect.anchorMin = new Vector2(1f, 0f);
        guideRect.anchorMax = new Vector2(1f, 0f);
        guideRect.pivot = new Vector2(1f, 0f);
        guideRect.anchoredPosition = new Vector2(-28f, 28f);
        guideRect.sizeDelta = new Vector2(126f, 136f);
        guideRect.localRotation = Quaternion.Euler(0f, 0f, -5f);

        GameObject cornerObject = new GameObject("Folded Corner", typeof(RectTransform), typeof(Image));
        cornerObject.transform.SetParent(guideIconObject.transform, false);
        Image cornerImage = cornerObject.GetComponent<Image>();
        cornerImage.color = new Color(0.96f, 0.92f, 0.82f, 1f);

        RectTransform cornerRect = cornerObject.GetComponent<RectTransform>();
        cornerRect.anchorMin = new Vector2(1f, 1f);
        cornerRect.anchorMax = new Vector2(1f, 1f);
        cornerRect.pivot = new Vector2(1f, 1f);
        cornerRect.anchoredPosition = new Vector2(-10f, -10f);
        cornerRect.sizeDelta = new Vector2(24f, 24f);
        cornerRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

        GameObject guideTitleObject = new GameObject("Guide Icon Title");
        guideTitleObject.transform.SetParent(guideIconObject.transform, false);
        TextMeshProUGUI guideTitleText = guideTitleObject.AddComponent<TextMeshProUGUI>();
        guideTitleText.fontSize = 18f;
        guideTitleText.color = new Color(0.22f, 0.16f, 0.12f, 1f);
        guideTitleText.alignment = TextAlignmentOptions.TopLeft;
        guideTitleText.text = "Guide";

        RectTransform guideTitleRect = guideTitleText.rectTransform;
        guideTitleRect.anchorMin = new Vector2(0f, 1f);
        guideTitleRect.anchorMax = new Vector2(1f, 1f);
        guideTitleRect.pivot = new Vector2(0.5f, 1f);
        guideTitleRect.offsetMin = new Vector2(14f, -40f);
        guideTitleRect.offsetMax = new Vector2(-14f, -12f);

        GameObject guideKeyObject = new GameObject("Guide Icon Key");
        guideKeyObject.transform.SetParent(guideIconObject.transform, false);
        TextMeshProUGUI guideKeyText = guideKeyObject.AddComponent<TextMeshProUGUI>();
        guideKeyText.fontSize = 48f;
        guideKeyText.color = new Color(0.14f, 0.10f, 0.08f, 1f);
        guideKeyText.alignment = TextAlignmentOptions.Center;
        guideKeyText.text = "Q";

        RectTransform guideKeyRect = guideKeyText.rectTransform;
        guideKeyRect.anchorMin = new Vector2(0f, 0f);
        guideKeyRect.anchorMax = new Vector2(1f, 1f);
        guideKeyRect.offsetMin = new Vector2(12f, 20f);
        guideKeyRect.offsetMax = new Vector2(-12f, -26f);

        GameObject guideHintObject = new GameObject("Guide Icon Hint");
        guideHintObject.transform.SetParent(guideIconObject.transform, false);
        TextMeshProUGUI guideHintText = guideHintObject.AddComponent<TextMeshProUGUI>();
        guideHintText.fontSize = 18f;
        guideHintText.color = new Color(0.22f, 0.16f, 0.12f, 1f);
        guideHintText.alignment = TextAlignmentOptions.BottomLeft;
        guideHintText.text = "Open Journal";

        RectTransform guideHintRect = guideHintText.rectTransform;
        guideHintRect.anchorMin = new Vector2(0f, 0f);
        guideHintRect.anchorMax = new Vector2(1f, 0f);
        guideHintRect.pivot = new Vector2(0.5f, 0f);
        guideHintRect.offsetMin = new Vector2(14f, 12f);
        guideHintRect.offsetMax = new Vector2(-14f, 40f);

        GameObject overlayObject = new GameObject("Readable Document Overlay", typeof(RectTransform), typeof(CanvasGroup));
        overlayObject.transform.SetParent(canvasObject.transform, false);
        CanvasGroup overlayGroup = overlayObject.GetComponent<CanvasGroup>();

        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        GameObject fadeObject = new GameObject("Readable Document Backdrop");
        fadeObject.transform.SetParent(overlayObject.transform, false);
        Image fadeImage = fadeObject.AddComponent<Image>();
        fadeImage.color = new Color(0f, 0f, 0f, 0.78f);

        RectTransform fadeRect = fadeObject.GetComponent<RectTransform>();
        fadeRect.anchorMin = Vector2.zero;
        fadeRect.anchorMax = Vector2.one;
        fadeRect.offsetMin = Vector2.zero;
        fadeRect.offsetMax = Vector2.zero;

        GameObject panelObject = new GameObject("Readable Document Panel");
        panelObject.transform.SetParent(overlayObject.transform, false);
        Image panelImage = panelObject.AddComponent<Image>();
        ApplyJournalVisual(panelImage);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(960f, 700f);

        GameObject contentTintObject = new GameObject("Content Tint", typeof(RectTransform), typeof(Image));
        contentTintObject.transform.SetParent(panelObject.transform, false);
        Image tintImage = contentTintObject.GetComponent<Image>();
        tintImage.color = new Color(1f, 0.96f, 0.84f, 0.14f);
        tintImage.raycastTarget = false;

        RectTransform tintRect = contentTintObject.GetComponent<RectTransform>();
        tintRect.anchorMin = Vector2.zero;
        tintRect.anchorMax = Vector2.one;
        tintRect.offsetMin = new Vector2(34f, 34f);
        tintRect.offsetMax = new Vector2(-34f, -34f);

        GameObject titleObject = new GameObject("Document Title");
        titleObject.transform.SetParent(panelObject.transform, false);
        TextMeshProUGUI createdTitle = titleObject.AddComponent<TextMeshProUGUI>();
        createdTitle.fontSize = 42f;
        createdTitle.color = new Color(0.12f, 0.08f, 0.05f, 1f);
        createdTitle.alignment = TextAlignmentOptions.TopLeft;
        ApplyTextStyling(createdTitle, 0.16f);

        RectTransform titleRect = createdTitle.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.offsetMin = new Vector2(46f, -100f);
        titleRect.offsetMax = new Vector2(-46f, -32f);

        GameObject viewportObject = new GameObject("Document Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewportObject.transform.SetParent(panelObject.transform, false);

        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.001f);

        RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
        viewportRect.anchorMin = new Vector2(0f, 0f);
        viewportRect.anchorMax = new Vector2(1f, 1f);
        viewportRect.offsetMin = new Vector2(46f, 92f);
        viewportRect.offsetMax = new Vector2(-46f, -126f);

        ScrollRect scrollRect = viewportObject.GetComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 30f;
        scrollRect.viewport = viewportRect;

        GameObject bodyObject = new GameObject("Document Body", typeof(RectTransform), typeof(ContentSizeFitter));
        bodyObject.transform.SetParent(viewportObject.transform, false);
        TextMeshProUGUI createdBody = bodyObject.AddComponent<TextMeshProUGUI>();
        createdBody.fontSize = 24f;
        createdBody.color = new Color(0.12f, 0.08f, 0.05f, 1f);
        createdBody.alignment = TextAlignmentOptions.TopLeft;
        createdBody.enableWordWrapping = true;
        createdBody.overflowMode = TextOverflowModes.Overflow;
        createdBody.lineSpacing = 6f;
        ApplyTextStyling(createdBody, 0.12f);

        RectTransform bodyRect = createdBody.rectTransform;
        bodyRect.anchorMin = new Vector2(0f, 1f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.pivot = new Vector2(0.5f, 1f);
        bodyRect.anchoredPosition = Vector2.zero;
        bodyRect.sizeDelta = new Vector2(0f, 0f);

        ContentSizeFitter bodyFitter = bodyObject.GetComponent<ContentSizeFitter>();
        bodyFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.content = bodyRect;

        GameObject hintObject = new GameObject("Close Hint");
        hintObject.transform.SetParent(panelObject.transform, false);
        TextMeshProUGUI createdHint = hintObject.AddComponent<TextMeshProUGUI>();
        createdHint.fontSize = 21f;
        createdHint.color = new Color(0.15f, 0.10f, 0.06f, 1f);
        createdHint.alignment = TextAlignmentOptions.BottomRight;
        createdHint.text = "Mouse wheel to scroll  |  Press Q or Esc to close";
        ApplyTextStyling(createdHint, 0.08f);

        RectTransform hintRect = createdHint.rectTransform;
        hintRect.anchorMin = new Vector2(0f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.offsetMin = new Vector2(46f, 28f);
        hintRect.offsetMax = new Vector2(-46f, 64f);

        GameObject uiObject = new GameObject("Readable Document UI");
        uiObject.transform.SetParent(canvasObject.transform, false);

        ReadableDocumentUI createdUI = uiObject.AddComponent<ReadableDocumentUI>();
        createdUI.panelCanvasGroup = overlayGroup;
        createdUI.guideIconCanvasGroup = guideGroup;
        createdUI.panelBackgroundImage = panelImage;
        createdUI.contentTintImage = tintImage;
        createdUI.titleText = createdTitle;
        createdUI.bodyText = createdBody;
        createdUI.closeHintText = createdHint;
        createdUI.bodyScrollRect = scrollRect;
        createdUI.panelRect = panelRect;

        DontDestroyOnLoad(uiObject);

        instance = createdUI;
        instance.HideImmediate();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        HideImmediate();
        SetGuideIconVisible(true);
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (!isOpen && Keyboard.current.qKey.wasPressedThisFrame)
        {
            OpenGuide();
            return;
        }

        if (isOpen && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.qKey.wasPressedThisFrame))
        {
            CloseDocument();
        }
    }

    private void ShowDocument(string documentTitle, string documentBody)
    {
        ResolvePlayerInputs();
        isShowingGuideImage = false;
        ConfigureDocumentLayout();
        ApplyJournalVisual(panelBackgroundImage);

        if (titleText != null)
        {
            titleText.text = string.IsNullOrWhiteSpace(documentTitle) ? "Untitled Note" : documentTitle;
        }

        if (bodyText != null)
        {
            bodyText.text = string.IsNullOrWhiteSpace(documentBody) ? "This page is blank." : documentBody;
        }

        Canvas.ForceUpdateCanvases();

        if (bodyScrollRect != null)
        {
            bodyScrollRect.verticalNormalizedPosition = 1f;
        }

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.gameObject.SetActive(true);
            panelCanvasGroup.alpha = 1f;
        }

        SetGuideIconVisible(false);

        isOpen = true;

        if (playerInputs != null)
        {
            playerInputs.cursorLocked = false;
            playerInputs.cursorInputForLook = false;
            playerInputs.ClearInputs();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ShowGuideImage()
    {
        ResolvePlayerInputs();

        Sprite guideSprite = LoadGuideOverlaySprite();
        if (guideSprite == null)
        {
            ShowDocument(DefaultGuideTitle, DefaultGuideBody);
            return;
        }

        isShowingGuideImage = true;
        ConfigureGuideImageLayout(guideSprite);

        if (panelBackgroundImage != null)
        {
            panelBackgroundImage.sprite = guideSprite;
            panelBackgroundImage.type = Image.Type.Simple;
            panelBackgroundImage.preserveAspect = true;
            panelBackgroundImage.color = Color.white;
        }

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.gameObject.SetActive(true);
            panelCanvasGroup.alpha = 1f;
        }

        SetGuideIconVisible(false);

        isOpen = true;

        if (playerInputs != null)
        {
            playerInputs.cursorLocked = false;
            playerInputs.cursorInputForLook = false;
            playerInputs.ClearInputs();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseDocument()
    {
        if (!isOpen)
        {
            return;
        }

        if (playerInputs != null)
        {
            playerInputs.ClearInputs();
            playerInputs.cursorLocked = true;
            playerInputs.cursorInputForLook = true;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        isOpen = false;
        HideImmediate();
        SetGuideIconVisible(true);
    }

    private void HideImmediate()
    {
        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 0f;
            panelCanvasGroup.gameObject.SetActive(false);
        }
    }

    private void SetGuideIconVisible(bool visible)
    {
        if (guideIconCanvasGroup == null)
        {
            return;
        }

        guideIconCanvasGroup.alpha = visible ? 1f : 0f;
        guideIconCanvasGroup.gameObject.SetActive(visible);
    }

    private void ResolvePlayerInputs()
    {
        if (playerInputs != null)
        {
            return;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            playerInputs = playerObject.GetComponent<StarterAssetsInputs>();
        }
    }

    private static void ApplyJournalVisual(Image panelImage)
    {
        if (panelImage == null)
        {
            return;
        }

        Sprite loadedSprite = LoadJournalSprite();
        if (loadedSprite != null)
        {
            panelImage.sprite = loadedSprite;
            panelImage.type = Image.Type.Simple;
            panelImage.preserveAspect = false;
            panelImage.color = Color.white;
            return;
        }

        panelImage.sprite = CreateProceduralJournalSprite();
        panelImage.type = Image.Type.Simple;
        panelImage.preserveAspect = false;
        panelImage.color = Color.white;
    }

    private static Sprite LoadJournalSprite()
    {
        if (journalBackgroundSprite != null)
        {
            return journalBackgroundSprite;
        }

        string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
        string[] candidatePaths =
        {
            Path.Combine(projectRoot, "images", "journal-guide.png"),
            Path.Combine(projectRoot, "Assets", "images", "journal-guide.png"),
            Path.Combine(projectRoot, "Assets", "Resources", "journal-guide.png")
        };

        for (int i = 0; i < candidatePaths.Length; i++)
        {
            string candidatePath = candidatePaths[i];
            if (!File.Exists(candidatePath))
            {
                continue;
            }

            byte[] imageBytes = File.ReadAllBytes(candidatePath);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(imageBytes))
            {
                Object.Destroy(texture);
                continue;
            }

            texture.name = "journal-guide-runtime";
            journalBackgroundSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            return journalBackgroundSprite;
        }

        return null;
    }

    private static Sprite LoadGuideOverlaySprite()
    {
        if (guideOverlaySprite != null)
        {
            return guideOverlaySprite;
        }

        string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
        string[] candidatePaths =
        {
            Path.Combine(projectRoot, "Assets", "images", "guide.png"),
            Path.Combine(projectRoot, "images", "guide.png"),
            Path.Combine(projectRoot, "Assets", "Resources", "guide.png")
        };

        for (int i = 0; i < candidatePaths.Length; i++)
        {
            string candidatePath = candidatePaths[i];
            if (!File.Exists(candidatePath))
            {
                continue;
            }

            byte[] imageBytes = File.ReadAllBytes(candidatePath);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(imageBytes))
            {
                Object.Destroy(texture);
                continue;
            }

            texture.name = "guide-overlay-runtime";
            guideOverlaySprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            return guideOverlaySprite;
        }

        return null;
    }

    private static Sprite CreateProceduralJournalSprite()
    {
        if (generatedJournalSprite != null)
        {
            return generatedJournalSprite;
        }

        const int width = 1024;
        const int height = 768;

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color centerPaper = new Color(0.77f, 0.70f, 0.53f, 1f);
        Color warmPaper = new Color(0.69f, 0.58f, 0.37f, 1f);
        Color edgeBurn = new Color(0.10f, 0.06f, 0.03f, 1f);
        Color grimeDark = new Color(0.20f, 0.12f, 0.05f, 1f);
        Color scratchLight = new Color(0.90f, 0.84f, 0.67f, 0.9f);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1);
                float v = y / (float)(height - 1);

                float edgeX = Mathf.Min(u, 1f - u) * 2f;
                float edgeY = Mathf.Min(v, 1f - v) * 2f;
                float edgeDistance = Mathf.Min(edgeX, edgeY);
                float vignette = Mathf.SmoothStep(0f, 1f, edgeDistance);

                float coarse = FractalNoise(u * 3.2f + 2.7f, v * 3.6f + 9.1f);
                float medium = FractalNoise(u * 10.5f + 31.4f, v * 11.4f + 17.8f);
                float fine = FractalNoise(u * 42f + 3.3f, v * 45f + 5.6f);
                float blotch = FractalNoise(u * 1.8f + 4f, v * 2.2f + 8f);
                float scratchNoise = Mathf.Abs(Hash(u * 240f, v * 5.2f) - 0.5f);

                Color pixel = Color.Lerp(edgeBurn, centerPaper, vignette * 0.92f + 0.08f);
                pixel = Color.Lerp(pixel, warmPaper, Mathf.Clamp01((coarse - 0.38f) * 0.5f));

                float paperVariation = (medium - 0.5f) * 0.12f + (fine - 0.5f) * 0.045f;
                pixel.r = Mathf.Clamp01(pixel.r + paperVariation);
                pixel.g = Mathf.Clamp01(pixel.g + paperVariation * 0.95f);
                pixel.b = Mathf.Clamp01(pixel.b + paperVariation * 0.75f);

                float borderDarken = Mathf.Clamp01(1f - edgeDistance * 1.15f);
                pixel = Color.Lerp(pixel, edgeBurn, borderDarken * 0.78f);
                pixel = Color.Lerp(pixel, grimeDark, Mathf.Clamp01((blotch - 0.68f) * 0.35f + borderDarken * 0.18f));

                if (scratchNoise > 0.4945f && vignette > 0.18f)
                {
                    pixel = Color.Lerp(pixel, scratchLight, Mathf.Clamp01((scratchNoise - 0.4945f) * 16f) * 0.28f);
                }

                float speck = Hash(u * 900f + medium * 11f, v * 900f + coarse * 17f);
                if (speck > 0.9975f)
                {
                    pixel = Color.Lerp(pixel, edgeBurn, 0.65f);
                }

                texture.SetPixel(x, y, pixel);
            }
        }

        texture.Apply();
        texture.name = "generated-journal-paper";

        generatedJournalSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            100f);

        return generatedJournalSprite;
    }

    private static float FractalNoise(float x, float y)
    {
        float total = 0f;
        float amplitude = 0.55f;
        float frequency = 1f;
        float amplitudeSum = 0f;

        for (int i = 0; i < 4; i++)
        {
            total += Mathf.PerlinNoise(x * frequency, y * frequency) * amplitude;
            amplitudeSum += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }

        return total / Mathf.Max(0.0001f, amplitudeSum);
    }

    private static float Hash(float x, float y)
    {
        return Mathf.Abs(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f) % 1f;
    }

    private static void ApplyTextStyling(TextMeshProUGUI text, float outlineWidth)
    {
        if (text == null)
        {
            return;
        }

        text.outlineWidth = outlineWidth;
        text.outlineColor = new Color(0.95f, 0.90f, 0.74f, 0.20f);
        text.enableVertexGradient = false;
    }

    private void ConfigureDocumentLayout()
    {
        if (panelRect != null)
        {
            panelRect.sizeDelta = defaultPanelSize;
        }

        if (panelBackgroundImage != null)
        {
            panelBackgroundImage.preserveAspect = false;
        }

        SetActive(contentTintImage, true);
        SetActive(titleText, true);
        SetActive(bodyScrollRect, true);
        SetActive(closeHintText, true);
    }

    private void ConfigureGuideImageLayout(Sprite guideSprite)
    {
        if (panelRect != null)
        {
            float spriteWidth = Mathf.Max(1f, guideSprite.rect.width);
            float spriteHeight = Mathf.Max(1f, guideSprite.rect.height);
            float imageAspect = spriteWidth / spriteHeight;

            float screenMargin = 24f;
            float maxWidth = Mathf.Max(1f, Screen.width - (screenMargin * 2f));
            float maxHeight = Mathf.Max(1f, Screen.height - (screenMargin * 2f));

            float targetWidth = maxWidth;
            float targetHeight = targetWidth / imageAspect;

            if (targetHeight > maxHeight)
            {
                targetHeight = maxHeight;
                targetWidth = targetHeight * imageAspect;
            }

            panelRect.sizeDelta = new Vector2(targetWidth, targetHeight);
        }

        SetActive(contentTintImage, false);
        SetActive(titleText, false);
        SetActive(bodyScrollRect, false);
        SetActive(closeHintText, false);
    }

    private static void SetActive(Component component, bool value)
    {
        if (component != null)
        {
            component.gameObject.SetActive(value);
        }
    }
}
