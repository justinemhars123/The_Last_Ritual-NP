using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class MonsterJumpscareUI : MonoBehaviour
{
    [Header("Jump Scare Timing")]
    public float fadeInDuration = 0.08f;
    public float holdDuration = 0.55f;
    public float fadeOutDuration = 0.35f;

    private static MonsterJumpscareUI instance;
    private static Sprite jumpscareSprite;

    private CanvasGroup canvasGroup;
    private Image jumpscareImage;
    private Coroutine activeRoutine;

    public static void CreateJumpscareUI()
    {
        if (instance != null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("MonsterJumpscareCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObject.AddComponent<GraphicRaycaster>();
        DontDestroyOnLoad(canvasObject);

        GameObject jumpscareObject = new GameObject("MonsterJumpscareOverlay");
        jumpscareObject.transform.SetParent(canvasObject.transform, false);

        RectTransform rectTransform = jumpscareObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        Image overlayImage = jumpscareObject.AddComponent<Image>();
        overlayImage.raycastTarget = false;
        overlayImage.preserveAspect = false;
        overlayImage.color = new Color(1f, 1f, 1f, 0f);

        CanvasGroup group = jumpscareObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        MonsterJumpscareUI controller = jumpscareObject.AddComponent<MonsterJumpscareUI>();
        controller.canvasGroup = group;
        controller.jumpscareImage = overlayImage;
        controller.enabled = false;

        instance = controller;
        instance.TryAssignSprite();
    }

    public static void TriggerJumpscare()
    {
        CreateJumpscareUI();
        if (instance == null)
        {
            return;
        }

        instance.Play();
    }

    private void Play()
    {
        if (!TryAssignSprite())
        {
            Debug.LogWarning("MonsterJumpscareUI: jumpscare.png could not be loaded.");
            return;
        }

        enabled = true;

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
        }

        if (canvasGroup != null && !canvasGroup.gameObject.activeSelf)
        {
            canvasGroup.gameObject.SetActive(true);
        }

        activeRoutine = StartCoroutine(JumpscareRoutine());
    }

    private IEnumerator JumpscareRoutine()
    {
        if (canvasGroup == null || jumpscareImage == null)
        {
            yield break;
        }

        canvasGroup.alpha = 0f;

        float timer = 0f;
        while (timer < fadeInDuration)
        {
            timer += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(timer / Mathf.Max(0.0001f, fadeInDuration));
            yield return null;
        }

        canvasGroup.alpha = 1f;

        if (holdDuration > 0f)
        {
            yield return new WaitForSeconds(holdDuration);
        }

        timer = 0f;
        while (timer < fadeOutDuration)
        {
            timer += Time.deltaTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(timer / Mathf.Max(0.0001f, fadeOutDuration));
            yield return null;
        }

        canvasGroup.alpha = 0f;
        activeRoutine = null;
    }

    private bool TryAssignSprite()
    {
        if (jumpscareImage == null)
        {
            return false;
        }

        if (jumpscareSprite == null)
        {
            jumpscareSprite = LoadJumpscareSprite();
        }

        if (jumpscareSprite == null)
        {
            return false;
        }

        jumpscareImage.sprite = jumpscareSprite;
        jumpscareImage.type = Image.Type.Simple;
        jumpscareImage.preserveAspect = false;
        jumpscareImage.color = Color.white;
        return true;
    }

    private static Sprite LoadJumpscareSprite()
    {
        string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
        string[] candidatePaths =
        {
            Path.Combine(projectRoot, "Assets", "images", "jumpscare.png"),
            Path.Combine(projectRoot, "images", "jumpscare.png"),
            Path.Combine(projectRoot, "Assets", "Resources", "jumpscare.png")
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
                Destroy(texture);
                continue;
            }

            texture.name = "monster-jumpscare-runtime";
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        return null;
    }
}
