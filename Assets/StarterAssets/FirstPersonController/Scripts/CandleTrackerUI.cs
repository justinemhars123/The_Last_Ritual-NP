using System.Collections;
using UnityEngine;
using TMPro;

public class CandleTrackerUI : MonoBehaviour
{
    public TextMeshProUGUI candleCountText;
    public float visibleDuration = 2.25f;
    public float fadeDuration = 0.35f;
    public Vector3 popScale = new Vector3(1.08f, 1.08f, 1f);

    private CanvasGroup canvasGroup;
    private Coroutine popupCoroutine;
    private Vector3 defaultScale = Vector3.one;

    void Awake()
    {
        EnsureReferences();

        int totalCandles = 3;
        if (GameManager.Instance != null)
            totalCandles = GameManager.Instance.totalCandles;

        if (candleCountText != null)
            candleCountText.text = "Candles Lit: 0/" + totalCandles;

        HideImmediate();
    }

    private void EnsureReferences()
    {
        if (candleCountText == null)
            candleCountText = GetComponent<TextMeshProUGUI>();

        if (candleCountText == null)
            candleCountText = GetComponentInChildren<TextMeshProUGUI>();

        if (candleCountText == null)
        {
            Debug.LogError("No TextMeshProUGUI found!");
            return;
        }

        canvasGroup = candleCountText.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = candleCountText.gameObject.AddComponent<CanvasGroup>();

        defaultScale = candleCountText.rectTransform.localScale;
    }

    public void UpdateCandles(int candlesLit, int totalCandles, bool showPopup = true)
    {
        EnsureReferences();

        if (candleCountText == null)
            return;

        candleCountText.text = "Candles Lit: " + candlesLit + "/" + totalCandles;

        if (showPopup)
        {
            ShowPopup();
        }
        else
        {
            HideImmediate();
        }
    }

    private void ShowPopup()
    {
        if (popupCoroutine != null)
            StopCoroutine(popupCoroutine);

        popupCoroutine = StartCoroutine(PopupRoutine());
    }

    private IEnumerator PopupRoutine()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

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
        if (canvasGroup != null)
            canvasGroup.alpha = alpha;

        if (candleCountText != null)
            candleCountText.rectTransform.localScale = scale;
    }

    private void HideImmediate()
    {
        if (candleCountText == null)
            return;

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        candleCountText.rectTransform.localScale = defaultScale;
    }
}
