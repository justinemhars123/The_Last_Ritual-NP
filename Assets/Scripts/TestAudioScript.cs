using UnityEngine;

public class TestAudio : MonoBehaviour
{
    public AudioSource audioSource;

    void Start()
    {
        Debug.Log("SCRIPT RUNNING");

        audioSource.Play();
    }
}