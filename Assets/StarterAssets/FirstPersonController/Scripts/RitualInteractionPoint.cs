using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using StarterAssets;
using UnityEngine.UI;

public class RitualInteractionPoint : MonoBehaviour
{
    [Header("Interaction Settings")]
    public float interactionDistance = 3f;
    public float interactionLookAngle = 28f;
    public float interactionHeightOffset = 0.35f;
    public LayerMask interactionObstructionLayers = Physics.DefaultRaycastLayers;
    public TextMeshProUGUI interactionPrompt;
    public string promptText = "Press E to complete the ritual";
    public string lockedPromptText = "Collect all ritual items to unlock";
    public string candlesLockedPromptText = "Light all 3 candles to begin the ritual";
    public string itemsLockedPromptText = "Gather all ritual objectives around the map";

    [Header("Visual Feedback")]
    public Color readyColor = Color.green;
    public Color lockedColor = Color.red;
    public Renderer circleRenderer;

    private PlayerInventory playerInventory;
    private RitualItemTracker ritualTracker;
    private bool isPlayerNearby = false;
    private bool playerInRange = false;
    private Transform playerTransform;
    private Transform playerView;
    private Material circleMaterial;
    private Collider interactionCollider;

    private void Start()
    {
        playerInventory = PlayerInventory.Instance;
        ritualTracker = RitualItemTracker.Instance;

        if (playerInventory == null)
        {
            Debug.LogError("RitualInteractionPoint: PlayerInventory not found!");
        }

        if (ritualTracker == null)
        {
            Debug.LogWarning("RitualInteractionPoint: RitualItemTracker not found. Creating one...");
            GameObject trackerObj = new GameObject("RitualItemTracker");
            ritualTracker = trackerObj.AddComponent<RitualItemTracker>();
        }

        playerTransform = FindObjectOfType<FirstPersonController>()?.transform;
        if (playerTransform == null)
        {
            playerTransform = Camera.main?.transform;
        }

        playerView = Camera.main != null ? Camera.main.transform : null;

        if (circleRenderer != null)
        {
            circleMaterial = circleRenderer.material;
        }

        interactionCollider = GetComponent<Collider>();
        if (interactionCollider == null)
        {
            Debug.Log("RitualInteractionPoint: No collider found, adding SphereCollider trigger.");
            SphereCollider sphere = gameObject.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = interactionDistance;
            interactionCollider = sphere;
        }
        else
        {
            MeshCollider meshCollider = interactionCollider as MeshCollider;
            if (meshCollider != null && !meshCollider.convex)
            {
                Debug.Log("RitualInteractionPoint: Existing concave MeshCollider cannot be trigger, adding separate SphereCollider trigger.");
                SphereCollider sphere = gameObject.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = interactionDistance;
                interactionCollider = sphere;
            }
            else if (!interactionCollider.isTrigger)
            {
                Debug.Log("RitualInteractionPoint: Found collider, setting it to trigger.");
                interactionCollider.isTrigger = true;
            }
        }

        // Create Interaction Prompt if not assigned
        if (interactionPrompt == null)
        {
            Debug.Log("RitualInteractionPoint: Creating UI prompt...");
            CreateUIPrompt();
        }

        HidePrompt();
    }

    private void CreateUIPrompt()
    {
        // Find or create Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("PromptCanvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        }

        // Create text GameObject
        GameObject textObj = new GameObject("RitualPrompt");
        textObj.transform.SetParent(canvas.transform, false);

        // Add RectTransform and center it
        RectTransform rectTransform = textObj.AddComponent<RectTransform>();
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = new Vector2(400, 100);

        // Add TextMeshProUGUI
        interactionPrompt = textObj.AddComponent<TextMeshProUGUI>();
        interactionPrompt.text = promptText;
        interactionPrompt.alignment = TextAlignmentOptions.Center;
        interactionPrompt.fontSize = 36;

        Debug.Log("RitualInteractionPoint: UI prompt created successfully!");
    }

    private void Update()
    {
        if (playerTransform == null)
            return;

        if (playerView == null && Camera.main != null)
        {
            playerView = Camera.main.transform;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        isPlayerNearby = distanceToPlayer <= interactionDistance;
        bool isInView = InteractionViewUtility.IsTargetInView(
            playerView,
            transform,
            interactionDistance,
            interactionLookAngle,
            interactionObstructionLayers,
            interactionHeightOffset);

        bool canShowPrompt = (playerInRange || isPlayerNearby) && isInView;

        if (!playerInRange && interactionCollider != null && interactionCollider.isTrigger)
        {
            // if trigger works, prefer trigger over distance fallback
            canShowPrompt = playerInRange && isInView;
        }

        if (canShowPrompt)
        {
            bool ritualStarted = GameManager.Instance != null && GameManager.Instance.IsRitualActive();
            bool hasAllItems = ritualTracker != null && ritualTracker.IsRitualUnlocked();

            if (!ritualStarted)
            {
                ShowPrompt(candlesLockedPromptText, lockedColor);
            }
            else if (hasAllItems)
            {
                ShowPrompt(promptText, readyColor);
                
                if (Keyboard.current.eKey.wasPressedThisFrame)
                {
                    ActivateRitual();
                }
            }
            else
            {
                ShowPrompt(itemsLockedPromptText, lockedColor);
            }
        }
        else
        {
            HidePrompt();
        }
    }

    private bool IsPlayerCollider(Collider other)
    {
        if (other == null)
            return false;

        if (other.GetComponent<CharacterController>() != null)
            return true;

        if (other.GetComponentInParent<CharacterController>() != null)
            return true;

        if (playerTransform != null && other.transform == playerTransform)
            return true;

        return false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsPlayerCollider(other))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsPlayerCollider(other))
        {
            playerInRange = false;
            HidePrompt();
        }
    }

    private void ShowPrompt(string text, Color color)
    {
        if (interactionPrompt == null)
            return;

        if (!interactionPrompt.gameObject.activeSelf)
        {
            interactionPrompt.gameObject.SetActive(true);
        }

        interactionPrompt.text = text;
        interactionPrompt.color = color;

        // Update circle visual if material exists
        if (circleMaterial != null && circleMaterial.HasProperty("_Color"))
        {
            circleMaterial.color = color * 0.8f;
        }
    }

    private void HidePrompt()
    {
        if (interactionPrompt != null && interactionPrompt.gameObject.activeSelf)
        {
            interactionPrompt.gameObject.SetActive(false);
        }
    }

    private void ActivateRitual()
    {
        Debug.Log($"RitualInteractionPoint: E pressed. RitualTracker exists: {ritualTracker != null}");
        
        if (ritualTracker == null)
        {
            Debug.LogError("RitualInteractionPoint: RitualItemTracker is null!");
            return;
        }

        Debug.Log($"RitualInteractionPoint: Ritual unlocked: {ritualTracker.IsRitualUnlocked()}");
        Debug.Log($"RitualInteractionPoint: Collected items: {ritualTracker.GetCollectedItems().Count}");

        if (GameManager.Instance == null || !GameManager.Instance.IsRitualActive())
        {
            Debug.LogWarning("RitualInteractionPoint: Ritual has not started yet. Light all 3 candles first.");
            return;
        }

        if (!ritualTracker.IsRitualUnlocked())
        {
            Debug.LogWarning("RitualInteractionPoint: Ritual not unlocked yet!");
            return;
        }

        Debug.Log("RitualInteractionPoint: Ritual activated! All items placed in circle.");

        // Trigger ritual completion via GameManager
        if (GameManager.Instance != null)
        {
            Debug.Log("RitualInteractionPoint: Triggering GameManager ritual completion...");
            GameManager.Instance.CompleteRitual();
        }
        else
        {
            Debug.LogError("RitualInteractionPoint: GameManager.Instance is null!");
        }

        // Optional: Remove items from inventory when used in ritual
        foreach (string itemName in ritualTracker.GetCollectedItems())
        {
            Debug.Log($"RitualInteractionPoint: Used {itemName} in ritual");
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Draw interaction radius in editor
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
