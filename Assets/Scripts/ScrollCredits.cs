using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class ScrollCredits : MonoBehaviour
{
    public float startSpeed = 40f;
    public float endSpeed = 10f;
    public float slowStartY = -100f;
    public float endY = 120f;

    public CanvasGroup fadeGroup;
    public float fadeSpeed = 1.5f;

    RectTransform rect;
    bool finished = false;

    void Start()
    {
        rect = GetComponent<RectTransform>();

        if (fadeGroup != null)
        {
            fadeGroup.alpha = 0;
            fadeGroup.blocksRaycasts = false;
        }
    }

    void Update()
    {
        float t = Mathf.InverseLerp(slowStartY, endY, rect.anchoredPosition.y);

        // 🎬 smooth slowdown (ease-out)
        float currentSpeed = Mathf.Lerp(startSpeed, endSpeed, t);

        rect.anchoredPosition += Vector2.up * currentSpeed * Time.deltaTime;

        if (!finished && rect.anchoredPosition.y >= endY)
        {
            finished = true;
            StartCoroutine(FadeAndExit());
        }
    }

    IEnumerator FadeAndExit()
    {
        yield return new WaitForSeconds(1.0f); // small pause

        if (fadeGroup != null)
            fadeGroup.blocksRaycasts = true;

        while (fadeGroup != null && fadeGroup.alpha < 1)
        {
            fadeGroup.alpha += Time.deltaTime * fadeSpeed;
            yield return null;
        }

        SceneManager.LoadScene("Main Menu");
    }
}