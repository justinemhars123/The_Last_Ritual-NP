using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using StarterAssets;

[DefaultExecutionOrder(-45)]
public class WindowPeekJumpscare : MonoBehaviour
{
    [Header("Requirement")]
    [SerializeField] private string requiredInventoryItem = "Salt";

    [Header("Audio")]
    [SerializeField] private string windowAudioClipName = "jumpscare_window";
    [SerializeField] [Range(0f, 1f)] private float windowAudioVolume = 1f;

    [Header("Trigger")]
    [SerializeField] private Vector3 windowWorldPosition = new Vector3(19.66f, 1.22f, 148.72f);
    [SerializeField] private float maxTriggerDistanceFromPlayer = 12f;
    [SerializeField] private float lookAngle = 14f;
    [SerializeField] private float requiredLookTime = 0.08f;
    [SerializeField] private bool requirePlayerToBeIndoorsSide = true;
    [SerializeField] private float windowFacingDotThreshold = -0.15f;

    [Header("Peek")]
    [SerializeField] private float peekHeightOffset = -0.15f;
    [SerializeField] private float peekHoldDuration = 0.8f;
    [SerializeField] private float peekScaleMultiplier = 1.08f;
    [SerializeField] private float extraVignetteIntensity = 0.45f;
    [SerializeField] private float extraVignetteHoldDuration = 0.5f;
    [SerializeField] private float extraVignetteFadeOutDuration = 0.55f;

    [Header("Monster Reveal Look")]
    [SerializeField] private Color skinTintColor = new Color(0.72f, 0.6f, 0.58f, 1f);
    [SerializeField] [Range(0f, 1f)] private float skinTintStrength = 0.32f;
    [SerializeField] [Range(0f, 1f)] private float minimumFaceBrightness = 0.34f;
    [SerializeField] private Color eyeEmissionColor = new Color(1f, 0.08f, 0.08f, 1f);
    [SerializeField] [Range(0f, 5f)] private float eyeEmissionIntensity = 1.7f;

    private static WindowPeekJumpscare instance;

    private Transform playerRoot;
    private Transform playerView;
    private RandomRoam monster;
    private AudioSource scareAudioSource;
    private AudioClip windowAudioClip;
    private bool isLoadingWindowAudio;
    private bool triggered;
    private float currentLookTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureInstance();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureInstance();
    }

    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        FirstPersonController controller = FindObjectOfType<FirstPersonController>();
        if (controller == null)
        {
            return;
        }

        GameObject scareObject = new GameObject("WindowPeekJumpscare");
        DontDestroyOnLoad(scareObject);
        instance = scareObject.AddComponent<WindowPeekJumpscare>();
    }

    private void Update()
    {
        if (triggered)
        {
            return;
        }

        ResolveReferences();
        if (playerRoot == null || playerView == null || !HasRequiredItem())
        {
            currentLookTimer = 0f;
            return;
        }

        if (!CanTriggerNow())
        {
            currentLookTimer = 0f;
            return;
        }

        currentLookTimer += Time.deltaTime;
        if (currentLookTimer >= requiredLookTime)
        {
            triggered = true;
            StartCoroutine(PlayWindowPeek());
        }
    }

    private void ResolveReferences()
    {
        if (playerRoot == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                playerRoot = playerObject.transform;
            }
        }

        if (playerView == null && Camera.main != null)
        {
            playerView = Camera.main.transform;
        }

        if (monster == null)
        {
            monster = FindObjectOfType<RandomRoam>();
        }

        if (scareAudioSource == null)
        {
            CreateAudioSource();
        }

        if (windowAudioClip == null)
        {
            TryAssignWindowAudioClip();
            if (windowAudioClip == null && !isLoadingWindowAudio)
            {
                StartCoroutine(LoadWindowAudioClipFromDisk());
            }
        }
    }

    private bool CanTriggerNow()
    {
        Vector3 toWindow = windowWorldPosition - playerView.position;
        float distanceToWindow = toWindow.magnitude;
        if (distanceToWindow > maxTriggerDistanceFromPlayer || distanceToWindow <= 0.001f)
        {
            return false;
        }

        float angle = Vector3.Angle(playerView.forward, toWindow.normalized);
        if (angle > lookAngle)
        {
            return false;
        }

        if (requirePlayerToBeIndoorsSide)
        {
            Vector3 horizontalToWindow = windowWorldPosition - playerRoot.position;
            horizontalToWindow.y = 0f;
            if (horizontalToWindow.sqrMagnitude > 0.001f)
            {
                float facingDot = Vector3.Dot(playerRoot.forward.normalized, horizontalToWindow.normalized);
                if (facingDot < windowFacingDotThreshold)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool HasRequiredItem()
    {
        if (string.IsNullOrWhiteSpace(requiredInventoryItem))
        {
            return true;
        }

        PlayerInventory inventory = PlayerInventory.Instance;
        if (inventory == null)
        {
            return false;
        }

        var collectedItems = inventory.GetCollectedItems();
        for (int i = 0; i < collectedItems.Count; i++)
        {
            var entry = collectedItems[i];
            if (entry != null && string.Equals(entry.itemName, requiredInventoryItem, System.StringComparison.OrdinalIgnoreCase))
            {
                return entry.quantity > 0;
            }
        }

        return false;
    }

    private IEnumerator PlayWindowPeek()
    {
        GameObject peekMonster = CreatePeekMonster();
        if (peekMonster == null)
        {
            yield break;
        }

        PlayWindowAudio();
        ScreenVignetteController.TriggerScareBoost(
            extraVignetteIntensity,
            extraVignetteHoldDuration,
            extraVignetteFadeOutDuration);

        yield return new WaitForSeconds(peekHoldDuration);
        Destroy(peekMonster);
    }

    private GameObject CreatePeekMonster()
    {
        if (monster == null || playerRoot == null)
        {
            return null;
        }

        GameObject clone = Instantiate(monster.gameObject);
        clone.name = "WindowPeekMonster";

        foreach (Transform child in clone.GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.layer = LayerMask.NameToLayer("Default");
        }

        PrepareClone(clone);
        ApplySilhouetteMaterials(clone);

        Vector3 spawnPosition = windowWorldPosition + (Vector3.up * peekHeightOffset);
        clone.transform.position = spawnPosition;
        clone.transform.localScale *= peekScaleMultiplier;

        Vector3 lookTarget = playerRoot.position;
        lookTarget.y = clone.transform.position.y;
        clone.transform.LookAt(lookTarget);

        return clone;
    }

    private void PrepareClone(GameObject clone)
    {
        foreach (NavMeshAgent navMeshAgent in clone.GetComponentsInChildren<NavMeshAgent>(true))
        {
            navMeshAgent.enabled = false;
        }

        foreach (Collider colliderComponent in clone.GetComponentsInChildren<Collider>(true))
        {
            colliderComponent.enabled = false;
        }

        foreach (Rigidbody body in clone.GetComponentsInChildren<Rigidbody>(true))
        {
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        foreach (AudioSource audioSource in clone.GetComponentsInChildren<AudioSource>(true))
        {
            audioSource.enabled = false;
        }

        foreach (ParticleSystem particles in clone.GetComponentsInChildren<ParticleSystem>(true))
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.gameObject.SetActive(false);
        }

        foreach (MonoBehaviour behaviour in clone.GetComponentsInChildren<MonoBehaviour>(true))
        {
            behaviour.enabled = false;
        }

        foreach (Animator animator in clone.GetComponentsInChildren<Animator>(true))
        {
            animator.enabled = false;
        }
    }

    private void ApplySilhouetteMaterials(GameObject clone)
    {
        foreach (Renderer rendererComponent in clone.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = rendererComponent.materials;
            bool eyeRenderer = LooksLikeEyeRenderer(rendererComponent.name);

            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null)
                {
                    continue;
                }

                ApplyFaceRevealTint(material);

                if (eyeRenderer)
                {
                    BoostEyeEmission(material);
                }
            }

            rendererComponent.materials = materials;
            rendererComponent.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendererComponent.receiveShadows = false;
            rendererComponent.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
    }

    private void ApplyFaceRevealTint(Material material)
    {
        if (material.HasProperty("_BaseColor"))
        {
            Color tintedColor = BlendAndLiftColor(material.GetColor("_BaseColor"));
            material.SetColor("_BaseColor", tintedColor);
        }
        else if (material.HasProperty("_Color"))
        {
            Color tintedColor = BlendAndLiftColor(material.GetColor("_Color"));
            material.SetColor("_Color", tintedColor);
        }
    }

    private Color BlendAndLiftColor(Color source)
    {
        Color blended = Color.Lerp(source, skinTintColor, Mathf.Clamp01(skinTintStrength));
        float maxChannel = Mathf.Max(blended.r, Mathf.Max(blended.g, blended.b));
        if (maxChannel > 0f && maxChannel < minimumFaceBrightness)
        {
            float brightnessScale = minimumFaceBrightness / maxChannel;
            blended.r = Mathf.Clamp01(blended.r * brightnessScale);
            blended.g = Mathf.Clamp01(blended.g * brightnessScale);
            blended.b = Mathf.Clamp01(blended.b * brightnessScale);
        }

        return blended;
    }

    private void BoostEyeEmission(Material material)
    {
        if (!material.HasProperty("_EmissionColor"))
        {
            return;
        }

        material.SetColor("_EmissionColor", eyeEmissionColor * eyeEmissionIntensity);
        material.EnableKeyword("_EMISSION");
    }

    private static bool LooksLikeEyeRenderer(string rendererName)
    {
        if (string.IsNullOrWhiteSpace(rendererName))
        {
            return false;
        }

        string nameLower = rendererName.ToLowerInvariant();
        return nameLower.Contains("eye") ||
               nameLower.Contains("pupil") ||
               nameLower.Contains("iris");
    }

    private void CreateAudioSource()
    {
        scareAudioSource = GetComponent<AudioSource>();
        if (scareAudioSource == null)
        {
            scareAudioSource = gameObject.AddComponent<AudioSource>();
        }

        scareAudioSource.playOnAwake = false;
        scareAudioSource.loop = false;
        scareAudioSource.spatialBlend = 0f;
        scareAudioSource.volume = windowAudioVolume;
    }

    private void PlayWindowAudio()
    {
        if (scareAudioSource == null)
        {
            return;
        }

        if (windowAudioClip == null)
        {
            if (!isLoadingWindowAudio)
            {
                StartCoroutine(LoadWindowAudioClipFromDisk(playWhenLoaded: true));
            }
            return;
        }

        scareAudioSource.volume = windowAudioVolume;
        scareAudioSource.PlayOneShot(windowAudioClip, windowAudioVolume);
    }

    private void TryAssignWindowAudioClip()
    {
        AudioClip[] loadedClips = Resources.FindObjectsOfTypeAll<AudioClip>();
        for (int i = 0; i < loadedClips.Length; i++)
        {
            AudioClip clip = loadedClips[i];
            if (clip == null)
            {
                continue;
            }

            if (string.Equals(clip.name, windowAudioClipName, System.StringComparison.OrdinalIgnoreCase))
            {
                windowAudioClip = clip;
                return;
            }
        }
    }

    private IEnumerator LoadWindowAudioClipFromDisk(bool playWhenLoaded = false)
    {
        isLoadingWindowAudio = true;

        string[] candidatePaths =
        {
            Path.Combine(Application.dataPath, "Audio", "jumpscare_window.mp3"),
            Path.Combine(Application.dataPath, "Audio", "Jumpscare_window.mp3"),
            Path.Combine(Application.dataPath, "Audio", "jumpscare_window.wav"),
            Path.Combine(Application.dataPath, "Audio", "Jumpscare_window.wav")
        };

        for (int i = 0; i < candidatePaths.Length; i++)
        {
            string candidatePath = candidatePaths[i];
            if (!File.Exists(candidatePath))
            {
                continue;
            }

            string url = "file:///" + candidatePath.Replace("\\", "/");
            AudioType audioType = candidatePath.EndsWith(".wav", System.StringComparison.OrdinalIgnoreCase)
                ? AudioType.WAV
                : AudioType.MPEG;

            using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(url, audioType))
            {
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    continue;
                }

                windowAudioClip = DownloadHandlerAudioClip.GetContent(request);
                if (windowAudioClip != null)
                {
                    windowAudioClip.name = windowAudioClipName;
                    break;
                }
            }
        }

        isLoadingWindowAudio = false;

        if (playWhenLoaded && scareAudioSource != null && windowAudioClip != null)
        {
            scareAudioSource.volume = windowAudioVolume;
            scareAudioSource.PlayOneShot(windowAudioClip, windowAudioVolume);
        }
    }
}
