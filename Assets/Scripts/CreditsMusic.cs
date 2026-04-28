using UnityEngine;
using System.Collections;

public class CreditsMusic : MonoBehaviour
{
    public AudioSource audioSource;
    public float fadeInDuration = 2f;
    public float fadeOutDuration = 2f;
    public float maxVolume = 0.6f;

    void Start()
    {
        // 🔥 kill menu music if still alive
    MainMenuMusic old = FindObjectOfType<MainMenuMusic>();
    if (old != null)
        Destroy(old.gameObject);

    audioSource.volume = 0;
    audioSource.Play();
    StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        float t = 0;

        while (t < fadeInDuration)
        {
            t += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(0, maxVolume, t / fadeInDuration);
            yield return null;
        }

        audioSource.volume = maxVolume;
    }

    public void FadeOutAndStop()
    {
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        float startVolume = audioSource.volume;
        float t = 0;

        while (t < fadeOutDuration)
        {
            t += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, 0, t / fadeOutDuration);
            yield return null;
        }

        audioSource.Stop();
    }
}