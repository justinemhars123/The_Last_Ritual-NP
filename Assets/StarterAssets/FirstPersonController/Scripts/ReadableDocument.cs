using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ReadableDocument : MonoBehaviour
{
    [Header("Document")]
    public string documentTitle = "Ritual Instructions";

    [TextArea(8, 20)]
    public string documentBody =
        "Welcome to the ritual.\n\n" +
        "Search the area and find the three ritual candles.\n" +
        "Stand near each candle and hold E to light it.\n\n" +
        "Watch your inventory and clues as you explore.\n" +
        "Every lit candle brings the ritual closer to completion.\n\n" +
        "To finish the game, light all 3 candles.";

    [Header("Interaction")]
    public float interactDistance = 3f;
    public Key interactKey = Key.E;
    public float interactLookAngle = 24f;
    public float interactHeightOffset = 0.35f;
    public LayerMask interactionObstructionLayers = Physics.DefaultRaycastLayers;
    public string promptMessage = "Press E to read";

    [Header("Optional Prompt")]
    public TextMeshProUGUI promptText;

    private Transform player;
    private Transform playerView;
    private static TextMeshProUGUI sharedPromptText;
    private static bool sharedPromptCreated;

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

        if (ReadableDocumentUI.IsDocumentOpen)
        {
            HidePrompt();
            return;
        }

        float distance = Vector3.Distance(player.position, transform.position);
        bool inRange = distance <= interactDistance && InteractionViewUtility.IsTargetInView(
            playerView,
            transform,
            interactDistance,
            interactLookAngle,
            interactionObstructionLayers,
            interactHeightOffset);

        if (inRange)
        {
            ShowPrompt();

            if (Keyboard.current[interactKey].wasPressedThisFrame)
            {
                HidePrompt();
                ReadableDocumentUI.OpenDocument(documentTitle, documentBody);
            }
        }
        else
        {
            HidePrompt();
        }
    }

    private void ShowPrompt()
    {
        if (promptText == null)
        {
            return;
        }

        promptText.text = string.IsNullOrWhiteSpace(promptMessage) ? "Press E to read" : promptMessage;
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

        GameObject canvasObject = new GameObject("ReadableDocument Prompt Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1050;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObject.AddComponent<GraphicRaycaster>();
        DontDestroyOnLoad(canvasObject);

        GameObject promptObject = new GameObject("ReadableDocument Prompt");
        promptObject.transform.SetParent(canvas.transform, false);

        TextMeshProUGUI createdPrompt = promptObject.AddComponent<TextMeshProUGUI>();
        createdPrompt.fontSize = 30f;
        createdPrompt.color = Color.white;
        createdPrompt.alignment = TextAlignmentOptions.Center;

        RectTransform promptRect = createdPrompt.rectTransform;
        promptRect.anchorMin = new Vector2(0.5f, 0f);
        promptRect.anchorMax = new Vector2(0.5f, 0f);
        promptRect.pivot = new Vector2(0.5f, 0f);
        promptRect.anchoredPosition = new Vector2(0f, 160f);
        promptRect.sizeDelta = new Vector2(900f, 60f);

        sharedPromptText = createdPrompt;
    }
}
