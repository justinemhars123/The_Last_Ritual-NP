using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class NatureShieldInteraction : MonoBehaviour
{
    [Header("Requirement")]
    public string requiredItemName = "Sickle";
    public bool requireRitualActive = true;

    [Header("Interaction")]
    public float interactDistance = 3f;
    public Key interactKey = Key.E;
    public float interactLookAngle = 28f;
    public float interactHeightOffset = 1.1f;
    public string promptMessage = "Press E to clear the roots";
    public string missingItemPromptMessage = "You need the sickle to cut through this";
    public string ritualLockedPromptMessage = "Light all 3 candles to reveal the ritual objectives";

    [Header("Optional UI")]
    public TextMeshProUGUI promptText;

    private static TextMeshProUGUI sharedPromptText;
    private static bool sharedPromptCreated;

    private Transform player;
    private Transform playerView;

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
        }

        if (Camera.main != null)
        {
            playerView = Camera.main.transform;
        }

        if (sharedPromptText == null && promptText != null)
        {
            sharedPromptText = promptText;
        }

        if (!sharedPromptCreated)
        {
            CreateSharedPrompt();
            sharedPromptCreated = true;
        }

        if (promptText == null)
        {
            promptText = sharedPromptText;
        }

        HidePrompt();
    }

    private void Update()
    {
        if (player == null || Keyboard.current == null)
        {
            return;
        }

        if (playerView == null && Camera.main != null)
        {
            playerView = Camera.main.transform;
        }

        bool canShow = InteractionViewUtility.IsTargetInView(
            playerView != null ? playerView : player,
            transform,
            interactDistance,
            interactLookAngle,
            Physics.DefaultRaycastLayers,
            interactHeightOffset);

        if (!canShow)
        {
            HidePrompt();
            return;
        }

        bool ritualUnlocked = !requireRitualActive || (GameManager.Instance != null && GameManager.Instance.IsRitualActive());
        bool hasRequiredItem = PlayerInventory.Instance != null && PlayerInventory.Instance.HasItem(requiredItemName);

        if (!ritualUnlocked)
        {
            ShowPrompt(ritualLockedPromptMessage);
            return;
        }

        if (!hasRequiredItem)
        {
            ShowPrompt(missingItemPromptMessage);
            return;
        }

        ShowPrompt(promptMessage);
        if (Keyboard.current[interactKey].wasPressedThisFrame)
        {
            ClearShield();
        }
    }

    private void ClearShield()
    {
        HidePrompt();
        gameObject.SetActive(false);
    }

    private void ShowPrompt(string message)
    {
        if (promptText == null)
        {
            return;
        }

        promptText.text = string.IsNullOrWhiteSpace(message) ? promptMessage : message;
        promptText.gameObject.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptText != null)
        {
            promptText.gameObject.SetActive(false);
        }
    }

    private void CreateSharedPrompt()
    {
        if (sharedPromptText != null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("NatureShield Prompt Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 980;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObject.AddComponent<GraphicRaycaster>();
        DontDestroyOnLoad(canvasObject);

        GameObject promptObject = new GameObject("NatureShield Prompt");
        promptObject.transform.SetParent(canvas.transform, false);

        TextMeshProUGUI prompt = promptObject.AddComponent<TextMeshProUGUI>();
        prompt.fontSize = 28f;
        prompt.alignment = TextAlignmentOptions.Center;
        prompt.color = Color.white;

        RectTransform promptRect = prompt.rectTransform;
        promptRect.anchorMin = new Vector2(0.5f, 0f);
        promptRect.anchorMax = new Vector2(0.5f, 0f);
        promptRect.pivot = new Vector2(0.5f, 0f);
        promptRect.anchoredPosition = new Vector2(0f, 110f);
        promptRect.sizeDelta = new Vector2(900f, 60f);

        sharedPromptText = prompt;
    }
}
