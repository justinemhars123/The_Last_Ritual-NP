using UnityEngine;
using System.Collections;

public class QuitManager : MonoBehaviour
{
    public GameObject quitPanel;
    public CanvasGroup panelGroup;
    public float speed = 3f;

    public void ShowQuit()
    {
        quitPanel.SetActive(true);
        StartCoroutine(FadeIn());
    }

    public void CancelQuit()
    {
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeIn()
    {
        panelGroup.alpha = 0;

        while (panelGroup.alpha < 1)
        {
            panelGroup.alpha += Time.deltaTime * speed;
            yield return null;
        }
    }

    IEnumerator FadeOut()
    {
        while (panelGroup.alpha > 0)
        {
            panelGroup.alpha -= Time.deltaTime * speed;
            yield return null;
        }

        quitPanel.SetActive(false);
    }

    public void ConfirmQuit()
    {
        StartCoroutine(QuitWithFade());
    }

    IEnumerator QuitWithFade()
    {
        yield return new WaitForSeconds(1f); 

#if UNITY_EDITOR
    UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}