using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    private static InventoryUI instance;

    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI itemsText;
    [SerializeField] private CanvasGroup panelCanvasGroup;
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private float visibleDuration = 2.5f;
    [SerializeField] private float fadeDuration = 0.35f;
    [SerializeField] private Vector3 popScale = new Vector3(1.04f, 1.04f, 1f);

    private PlayerInventory inventory;
    private Coroutine popupCoroutine;
    private Vector3 defaultScale = Vector3.one;

    private static bool isQuitting = false;

    public static void EnsureCreated(PlayerInventory playerInventory)
    {
        if (!Application.isPlaying || isQuitting)
        {
            return;
        }

        if (instance != null)
        {
            instance.Bind(playerInventory);
            return;
        }

        instance = FindObjectOfType<InventoryUI>();
        if (instance != null)
        {
            instance.Bind(playerInventory);
            return;
        }

        GameObject canvasObject = new GameObject("Inventory Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObject.AddComponent<GraphicRaycaster>();
        DontDestroyOnLoad(canvasObject);

        GameObject panelObject = new GameObject("Inventory Panel");
        panelObject.transform.SetParent(canvasObject.transform, false);

        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.color = new Color(0.06f, 0.06f, 0.06f, 0.82f);
        CanvasGroup panelGroup = panelObject.AddComponent<CanvasGroup>();

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(-30f, -30f);
        panelRect.sizeDelta = new Vector2(320f, 260f);

        GameObject titleObject = new GameObject("Inventory Title");
        titleObject.transform.SetParent(panelObject.transform, false);

        TextMeshProUGUI title = titleObject.AddComponent<TextMeshProUGUI>();
        title.fontSize = 30f;
        title.color = Color.white;
        title.alignment = TextAlignmentOptions.TopLeft;
        title.text = "Inventory";

        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.offsetMin = new Vector2(18f, -54f);
        titleRect.offsetMax = new Vector2(-18f, -14f);

        GameObject itemsObject = new GameObject("Inventory Items");
        itemsObject.transform.SetParent(panelObject.transform, false);

        TextMeshProUGUI items = itemsObject.AddComponent<TextMeshProUGUI>();
        items.fontSize = 22f;
        items.color = new Color(0.92f, 0.92f, 0.92f, 1f);
        items.alignment = TextAlignmentOptions.TopLeft;
        items.text = "No items collected yet.";

        RectTransform itemsRect = items.rectTransform;
        itemsRect.anchorMin = new Vector2(0f, 0f);
        itemsRect.anchorMax = new Vector2(1f, 1f);
        itemsRect.pivot = new Vector2(0.5f, 0.5f);
        itemsRect.offsetMin = new Vector2(18f, 18f);
        itemsRect.offsetMax = new Vector2(-18f, -64f);

        GameObject uiObject = new GameObject("Inventory UI");
        uiObject.transform.SetParent(canvasObject.transform, false);

        InventoryUI createdUI = uiObject.AddComponent<InventoryUI>();
        createdUI.titleText = title;
        createdUI.itemsText = items;
        createdUI.panelCanvasGroup = panelGroup;
        createdUI.panelRect = panelRect;

        DontDestroyOnLoad(uiObject);

        instance = createdUI;
        instance.Bind(playerInventory);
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
        EnsureReferences();
        HideImmediate();
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.InventoryChanged -= HandleInventoryChanged;
        }
    }

    private void Bind(PlayerInventory playerInventory)
    {
        EnsureReferences();

        if (playerInventory == null)
        {
            return;
        }

        if (inventory != null)
        {
            inventory.InventoryChanged -= HandleInventoryChanged;
        }

        inventory = playerInventory;
        inventory.InventoryChanged += HandleInventoryChanged;
        RefreshInventory(inventory.GetCollectedItems(), false);
    }

    private void HandleInventoryChanged(IReadOnlyList<PlayerInventory.InventoryEntry> items)
    {
        RefreshInventory(items, true);
    }

    private void RefreshInventory(IReadOnlyList<PlayerInventory.InventoryEntry> items, bool showPopup)
    {
        if (itemsText == null)
        {
            return;
        }

        if (items == null || items.Count == 0)
        {
            itemsText.text = "No items collected yet.";
            HideImmediate();
            return;
        }

        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < items.Count; i++)
        {
            PlayerInventory.InventoryEntry entry = items[i];
            builder.Append("- ");
            builder.Append(entry.itemName);

            if (entry.quantity > 1)
            {
                builder.Append(" x");
                builder.Append(entry.quantity);
            }

            if (i < items.Count - 1)
            {
                builder.AppendLine();
            }
        }

        itemsText.text = builder.ToString();

        if (showPopup)
        {
            Debug.Log("Showing inventory popup for collected item");
            ShowPopup();
        }
        else
        {
            HideImmediate();
        }
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.tabKey.isPressed)
        {
            if (popupCoroutine != null)
            {
                StopCoroutine(popupCoroutine);
                popupCoroutine = null;
            }

            ShowInventory();
            return;
        }

        if (popupCoroutine == null && panelCanvasGroup != null && panelCanvasGroup.gameObject.activeSelf)
        {
            HideImmediate();
        }
    }

    private void ShowInventory()
    {
        if (panelCanvasGroup == null || panelRect == null)
        {
            return;
        }

        if (popupCoroutine != null)
        {
            StopCoroutine(popupCoroutine);
        }

        panelCanvasGroup.gameObject.SetActive(true);
        panelCanvasGroup.alpha = 1f;
        panelCanvasGroup.interactable = true;
        panelCanvasGroup.blocksRaycasts = true;

        if (panelRect != null)
        {
            panelRect.localScale = defaultScale;
        }
    }

    private void ShowPopup()
    {
        EnsureReferences();

        if (panelCanvasGroup == null || panelRect == null)
        {
            Debug.LogWarning("Inventory UI references are null");
            return;
        }

        Debug.Log("Starting inventory popup coroutine");
        if (popupCoroutine != null)
        {
            StopCoroutine(popupCoroutine);
        }

        popupCoroutine = StartCoroutine(PopupRoutine());
    }

    private IEnumerator PopupRoutine()
    {
        panelCanvasGroup.gameObject.SetActive(true);

        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(timer / fadeDuration);
            ApplyVisuals(progress, Vector3.Lerp(popScale, defaultScale, progress));
            yield return null;
        }

        ApplyVisuals(1f, defaultScale);

        float holdTimer = 0f;
        while (holdTimer < visibleDuration)
        {
            holdTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;
            float progress = 1f - Mathf.Clamp01(timer / fadeDuration);
            ApplyVisuals(progress, defaultScale);
            yield return null;
        }

        HideImmediate();
        popupCoroutine = null;
    }

    private void ApplyVisuals(float alpha, Vector3 scale)
    {
        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = alpha;
        }

        if (panelRect != null)
        {
            panelRect.localScale = scale;
        }
    }

    private void HideImmediate()
    {
        EnsureReferences();

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 0f;
            panelCanvasGroup.gameObject.SetActive(false);
        }

        if (panelRect != null)
        {
            panelRect.localScale = defaultScale;
        }
    }

    private void EnsureReferences()
    {
        if (panelCanvasGroup == null && titleText != null)
        {
            panelCanvasGroup = titleText.GetComponentInParent<CanvasGroup>();
        }

        if (panelRect == null && panelCanvasGroup != null)
        {
            panelRect = panelCanvasGroup.GetComponent<RectTransform>();
        }

        if (panelRect != null)
        {
            defaultScale = panelRect.localScale;
        }
    }
}
