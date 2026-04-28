using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using System.Collections;

public class CreditsSceneLoad : MonoBehaviour
{
    public CanvasGroup fadeGroup;
    public float speed = 1.2f;
    public VideoPlayer video;
    public CreditsMusic music;
    void Start()
    {
        if (fadeGroup != null)
        {
            fadeGroup.alpha = 1;
            fadeGroup.blocksRaycasts = false;
            StartCoroutine(FadeIn());
        }

        if (video != null)
            video.loopPointReached += OnVideoEnd;
    }

    IEnumerator FadeIn()
    {
        while (fadeGroup.alpha > 0)
        {
            fadeGroup.alpha -= Time.deltaTime * speed;
            yield return null;
        }
    }

    public void FadeToMenu()
    {
        if (music != null)
        music.FadeOutAndStop();

        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        if (fadeGroup != null)
            fadeGroup.blocksRaycasts = true;

        while (fadeGroup.alpha < 1)
        {
            fadeGroup.alpha += Time.deltaTime * speed;
            yield return null;
        }

        SceneManager.LoadScene("Main Menu");
    }

    void OnVideoEnd(VideoPlayer vp)
    {
        FadeToMenu();
    }
}