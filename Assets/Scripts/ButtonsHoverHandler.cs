using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class ButtonsHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image borderImage;
    public Image fillImage;
    public TextMeshProUGUI buttonText;

    public float hoverScale = 1.05f;
    public float transitionSpeed = 8f;

    public Color normalBG = new Color(0,0,0,0);
    public Color hoverBG = new Color(0.6f, 0.05f, 0.05f, 0.4f);

    public Color normalText = new Color(1,1,1,0.85f);
    public Color hoverText = new Color(1,0.3f,0.3f,1);

    public Color borderNormal = new Color(0.6f,0.05f,0.05f,0.8f);
    public Color borderHover = new Color(1f,0.2f,0.2f,1);

    private Vector3 originalScale;

    void Start()
    {
        originalScale = transform.localScale;

        if (buttonText == null)
            buttonText = GetComponentInChildren<TextMeshProUGUI>();

        if (borderImage != null)
            borderImage.color = borderNormal;

        if (fillImage != null)
            fillImage.color = normalBG;

        if (buttonText != null)
            buttonText.color = normalText;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        StopAllCoroutines();
        StartCoroutine(AnimateHover(true));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        StopAllCoroutines();
        StartCoroutine(AnimateHover(false));
    }

    System.Collections.IEnumerator AnimateHover(bool hover)
    {
        float t = 0;
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = hover ? originalScale * hoverScale : originalScale;

        Color startBorder = borderImage.color;
        Color targetBorder = hover ? borderHover : borderNormal;

        Color startFill = fillImage.color;
        Color targetFill = hover ? hoverBG : normalBG;

        Color startText = buttonText.color;
        Color targetText = hover ? hoverText : normalText;

        while (t < 1)
        {
            t += Time.deltaTime * transitionSpeed;

            transform.localScale = Vector3.Lerp(startScale, targetScale, t);
            borderImage.color = Color.Lerp(startBorder, targetBorder, t);
            fillImage.color = Color.Lerp(startFill, targetFill, t);
            buttonText.color = Color.Lerp(startText, targetText, t);

            yield return null;
        }
    }
}