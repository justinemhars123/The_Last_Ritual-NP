using UnityEngine;
using System.Collections;

public class MainMenuMusic : MonoBehaviour
{
    public AudioSource audioSource;
    public float fadeInDuration = 2f;
    public float fadeOutDuration = 2f;
    public float maxVolume = 0.7f;

    void Start()
    {
        if (audioSource != null)
        {
            audioSource.volume = 0;
            audioSource.Play();
            StartCoroutine(FadeIn());
        }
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

    public IEnumerator FadeOut()
    {
        float startVolume = audioSource.volume;
        float t = 0;

        while (t < fadeOutDuration)
        {
            t += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, 0, t / fadeOutDuration);
            yield return null;
        }

        audioSource.volume = 0;
        audioSource.Stop();
    }
    void Awake()
{
    DontDestroyOnLoad(gameObject);
}
}