using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryPickup : MonoBehaviour
{
    [Header("Item")]
    public string itemName = "Collected Item";
    public int amount = 1;
    public bool destroyOnPickup = true;

    [Header("Interaction")]
    public float interactDistance = 3f;
    public float holdDuration = 0f;
    public Key interactKey = Key.E;
    public bool requireLookAtTarget = true;
    public float interactLookAngle = 24f;
    public float interactHeightOffset = 0.35f;
    public LayerMask interactionObstructionLayers = Physics.DefaultRaycastLayers;
    public bool requireRitualActive = false;
    public string lockedPromptMessage = "Light all 3 candles to begin the ritual";

    [Header("Optional UI")]
    public TextMeshProUGUI promptText;
    public Image loadingCircle;

    private Transform player;
    private Transform playerView;
    private bool collected;
    private bool isPlayerInRange;
    private Coroutine pickupCoroutine;

    private static TextMeshProUGUI sharedPromptText;
    private static Image sharedLoadingCircle;
    private static Image sharedLoadingBackground;
    private static InventoryPickup activePickup;
    private static int pickupsInRange;
    private static bool sharedUICreated;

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

        if (sharedLoadingCircle == null && loadingCircle != null)
        {
            sharedLoadingCircle = loadingCircle;
        }

        if (!sharedUICreated)
        {
            CreateSharedUI();
            sharedUICreated = true;
        }

        if (promptText == null)
        {
            promptText = sharedPromptText;
        }

        if (loadingCircle == null)
        {
            loadingCircle = sharedLoadingCircle;
        }

        if (promptText != null)
        {
            promptText.gameObject.SetActive(false);
        }

        if (sharedLoadingBackground != null)
        {
            sharedLoadingBackground.gameObject.SetActive(false);
        }

        if (loadingCircle != null)
        {
            loadingCircle.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (collected || player == null || Keyboard.current == null)
        {
            return;
        }

        if (playerView == null && Camera.main != null)
        {
            playerView = Camera.main.transform;
        }

        float distance = requireLookAtTarget
            ? InteractionViewUtility.GetViewerDistance(transform, player.position)
            : Vector3.Distance(player.position, transform.position);
        bool inRange = distance <= interactDistance;
        bool inView = !requireLookAtTarget || InteractionViewUtility.IsTargetInView(
            playerView != null ? playerView : player,
            transform,
            interactDistance,
            interactLookAngle,
            interactionObstructionLayers,
            interactHeightOffset);
        bool canTargetInteractable = inRange && inView;

        if (canTargetInteractable && !isPlayerInRange)
        {
            isPlayerInRange = true;
            pickupsInRange++;
        }
        else if (!canTargetInteractable && isPlayerInRange)
        {
            isPlayerInRange = false;
            pickupsInRange = Mathf.Max(0, pickupsInRange - 1);
        }

        if (canTargetInteractable)
        {
            bool canCollect = !requireRitualActive || (GameManager.Instance != null && GameManager.Instance.IsRitualActive());

            if (promptText != null && pickupCoroutine == null)
            {
                promptText.gameObject.SetActive(true);
                if (canCollect)
                {
                    promptText.text = holdDuration > 0f
                        ? $"Hold {interactKey} to collect {itemName}"
                        : $"Press {interactKey} to collect {itemName}";
                }
                else
                {
                    promptText.text = lockedPromptMessage;
                }
            }

            if (canCollect && Keyboard.current[interactKey].wasPressedThisFrame && pickupCoroutine == null)
            {
                if (holdDuration <= 0f)
                {
                    Collect();
                }
                else
                {
                    activePickup = this;
                    pickupCoroutine = StartCoroutine(HoldToCollect());
                }
            }
        }
        else if (promptText != null && pickupsInRange == 0 && pickupCoroutine == null)
        {
            promptText.gameObject.SetActive(false);
        }

        if (!canTargetInteractable)
        {
            CancelPickup();
        }
    }

    private IEnumerator HoldToCollect()
    {
        float timer = 0f;

        if (promptText != null)
        {
            promptText.gameObject.SetActive(false);
        }

        if (sharedLoadingBackground != null)
        {
            sharedLoadingBackground.gameObject.SetActive(true);
        }

        if (loadingCircle != null)
        {
            loadingCircle.gameObject.SetActive(true);
            loadingCircle.fillAmount = 0f;
        }

        while (timer < holdDuration)
        {
            if (player == null || activePickup != this)
            {
                CancelPickup();
                yield break;
            }

            if (!Keyboard.current[interactKey].isPressed)
            {
                CancelPickup();
                yield break;
            }

            float distance = requireLookAtTarget
                ? InteractionViewUtility.GetViewerDistance(transform, player.position)
                : Vector3.Distance(player.position, transform.position);
            bool stillInView = !requireLookAtTarget || InteractionViewUtility.IsTargetInView(
                playerView != null ? playerView : player,
                transform,
                interactDistance,
                interactLookAngle,
                interactionObstructionLayers,
                interactHeightOffset);
            if (distance > interactDistance || !stillInView)
            {
                CancelPickup();
                yield break;
            }

            timer += Time.deltaTime;

            if (loadingCircle != null)
            {
                loadingCircle.fillAmount = Mathf.Clamp01(timer / holdDuration);
            }

            yield return null;
        }

        pickupCoroutine = null;
        Collect();
    }

    private void Collect()
    {
        if (collected)
        {
            return;
        }

        collected = true;
        pickupsInRange = Mathf.Max(0, pickupsInRange - 1);
        activePickup = null;

        if (promptText != null)
        {
            promptText.gameObject.SetActive(false);
        }

        if (sharedLoadingBackground != null)
        {
            sharedLoadingBackground.gameObject.SetActive(false);
        }

        if (loadingCircle != null)
        {
            loadingCircle.gameObject.SetActive(false);
        }

        PlayerInventory.Instance.AddItem(string.IsNullOrWhiteSpace(itemName) ? gameObject.name : itemName, amount);

        if (destroyOnPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void CancelPickup()
    {
        if (activePickup != this)
        {
            return;
        }

        if (pickupCoroutine != null)
        {
            StopCoroutine(pickupCoroutine);
            pickupCoroutine = null;
        }

        activePickup = null;

        if (sharedLoadingBackground != null)
        {
            sharedLoadingBackground.gameObject.SetActive(false);
        }

        if (loadingCircle != null)
        {
            loadingCircle.gameObject.SetActive(false);
        }

        if (promptText != null && pickupsInRange == 0)
        {
            promptText.gameObject.SetActive(false);
        }
    }

    private void CreateSharedUI()
    {
        if (sharedPromptText != null && sharedLoadingCircle != null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("InventoryPickup UI Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 950;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObject.AddComponent<GraphicRaycaster>();
        DontDestroyOnLoad(canvasObject);

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer != -1)
        {
            canvasObject.layer = uiLayer;
        }

        if (sharedPromptText == null)
        {
            GameObject promptObject = new GameObject("InventoryPickup Prompt");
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

        if (sharedLoadingCircle == null)
        {
            Texture2D circleTexture = CreateCircleTexture(128, 0.45f);
            Sprite circleSprite = Sprite.Create(
                circleTexture,
                new Rect(0f, 0f, circleTexture.width, circleTexture.height),
                new Vector2(0.5f, 0.5f),
                100f);

            GameObject backgroundObject = new GameObject("InventoryPickup LoadingBackground");
            backgroundObject.transform.SetParent(canvas.transform, false);

            Image backgroundImage = backgroundObject.AddComponent<Image>();
            backgroundImage.sprite = circleSprite;
            backgroundImage.color = new Color(0.1f, 0.1f, 0.1f, 0.75f);

            RectTransform backgroundRect = backgroundImage.rectTransform;
            backgroundRect.anchorMin = new Vector2(0.5f, 0f);
            backgroundRect.anchorMax = new Vector2(0.5f, 0f);
            backgroundRect.pivot = new Vector2(0.5f, 0.5f);
            backgroundRect.anchoredPosition = new Vector2(0f, 90f);
            backgroundRect.sizeDelta = new Vector2(96f, 96f);

            GameObject circleObject = new GameObject("InventoryPickup LoadingCircle");
            circleObject.transform.SetParent(backgroundObject.transform, false);

            Image circleImage = circleObject.AddComponent<Image>();
            circleImage.sprite = circleSprite;
            circleImage.color = Color.white;
            circleImage.type = Image.Type.Filled;
            circleImage.fillMethod = Image.FillMethod.Radial360;
            circleImage.fillOrigin = (int)Image.Origin360.Top;
            circleImage.fillClockwise = true;
            circleImage.fillAmount = 0f;

            RectTransform circleRect = circleImage.rectTransform;
            circleRect.anchorMin = new Vector2(0.5f, 0.5f);
            circleRect.anchorMax = new Vector2(0.5f, 0.5f);
            circleRect.pivot = new Vector2(0.5f, 0.5f);
            circleRect.anchoredPosition = Vector2.zero;
            circleRect.sizeDelta = new Vector2(76f, 76f);

            sharedLoadingBackground = backgroundImage;
            sharedLoadingCircle = circleImage;
        }
    }

    private Texture2D CreateCircleTexture(int size, float radiusScale)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size * radiusScale;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha = distance <= radius ? 1f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        return texture;
    }
}
