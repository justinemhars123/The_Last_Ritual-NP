using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneTransition : MonoBehaviour
{
    public CanvasGroup fadeGroup;
    public float speed = 1.2f;

    public void GoToCredits()
    {
        StartCoroutine(FadeOut("Credits Scene"));
    }

    IEnumerator FadeOut(string sceneName)
    {
        // 🔥 fade out music FIRST
        MainMenuMusic music = FindObjectOfType<MainMenuMusic>();
        if (music != null)
            StartCoroutine(music.FadeOut());

        yield return new WaitForSeconds(1.5f); // allow audio fade

        // screen fade
        while (fadeGroup.alpha < 1)
        {
            fadeGroup.alpha += Time.deltaTime * speed;
            yield return null;
        }

        SceneManager.LoadScene(sceneName);
    }
}