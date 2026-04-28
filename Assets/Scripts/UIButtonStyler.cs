using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System.Collections;

public class UIButtonStyler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private Image image;
    private TextMeshProUGUI text;

    private Vector3 originalScale;

    public bool isDanger = false;

    void Awake()
    {
        image = GetComponent<Image>();
        text = GetComponentInChildren<TextMeshProUGUI>();

        originalScale = transform.localScale;

        ApplyNormalStyle();
    }

    void ApplyNormalStyle()
    {
        if (image == null || text == null) return;

        if (isDanger)
        {
            image.color = new Color(0.4f, 0f, 0f, 0.9f);
            text.color = Color.white;
        }
        else
        {
            image.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
            text.color = Color.white;
        }
    }

    void ApplyHoverStyle()
    {
        if (image == null || text == null) return;

        if (isDanger)
        {
            image.color = new Color(0.8f, 0.1f, 0.1f, 1f);
            text.color = new Color(1f, 0.6f, 0.6f);
        }
        else
        {
            image.color = new Color(0.3f, 0.3f, 0.3f, 1f);
            text.color = Color.white;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        StopAllCoroutines();
        ApplyHoverStyle();
        StartCoroutine(ScaleTo(originalScale * 1.05f));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        StopAllCoroutines();
        ApplyNormalStyle();
        StartCoroutine(ScaleTo(originalScale));
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        StopAllCoroutines();
        StartCoroutine(ScaleTo(originalScale * 0.95f));
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        StopAllCoroutines();
        StartCoroutine(ScaleTo(originalScale * 1.05f));
    }

    IEnumerator ScaleTo(Vector3 target)
    {
        Vector3 start = transform.localScale;
        float t = 0;

        while (t < 1)
        {
            t += Time.deltaTime * 10f;
            transform.localScale = Vector3.Lerp(start, target, t);
            yield return null;
        }
    }
}