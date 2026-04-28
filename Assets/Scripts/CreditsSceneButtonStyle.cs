using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CreditsButtonStyle : MonoBehaviour
{
    public Button backButton;

    void Start()
    {
        SetupButton(backButton, "BACK");
    }

    void SetupButton(Button btn, string label)
    {
        btn.transition = Selectable.Transition.None;

        Image btnImage = btn.GetComponent<Image>();
        if (btnImage != null)
            btnImage.color = new Color(0,0,0,0);

        // BORDER
        GameObject borderObj = new GameObject("Border");
        borderObj.transform.SetParent(btn.transform, false);

        Image borderImage = borderObj.AddComponent<Image>();
        borderImage.color = new Color(0.6f, 0.05f, 0.05f, 0.8f);

        RectTransform br = borderObj.GetComponent<RectTransform>();
        br.anchorMin = Vector2.zero;
        br.anchorMax = Vector2.one;
        br.offsetMin = Vector2.zero;
        br.offsetMax = Vector2.zero;

        // FILL
        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(btn.transform, false);

        Image fillImage = fillObj.AddComponent<Image>();
        fillImage.color = new Color(0,0,0,0.85f);

        RectTransform fr = fillObj.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = new Vector2(2,2);
        fr.offsetMax = new Vector2(-2,-2);

        // TEXT
        TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
        txt.text = label;
        txt.color = new Color(1,1,1,0.85f);

        // HOVER
        var hover = btn.gameObject.AddComponent<ButtonHoverHandler>();
        hover.borderImage = borderImage;
        hover.fillImage = fillImage;
        hover.hoverScale = 1.05f;
        hover.transitionSpeed = 8f;
    }
}