using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Networking;
using StarterAssets;

[DefaultExecutionOrder(-50)]
public class FirstCandleSilhouetteScare : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private string lookBackAudioClipName = "Jumpscare_lookback";
    [SerializeField] [Range(0f, 1f)] private float lookBackAudioVolume = 1f;

    [Header("Trigger")]
    [SerializeField] private int triggerCandleCount = 2;
    [SerializeField] private float quietPauseMinDelay = 1f;
    [SerializeField] private float quietPauseMaxDelay = 2f;
    [SerializeField] private float lookBackAngle = 135f;

    [Header("Quiet Dread")]
    [SerializeField] [Range(0f, 1f)] private float quietDreadVignetteIntensity = 0.2f;
    [SerializeField] private float quietDreadFadeOutDuration = 0.3f;
    [SerializeField] private float quietDreadRedPulseLeadTime = 0.18f;
    [SerializeField] [Range(0f, 1f)] private float quietDreadRedPulseAlpha = 0.12f;

    [Header("Silhouette Placement")]
    [SerializeField] private float silhouetteDistance = 4.8f;
    [SerializeField] private float silhouetteVerticalOffset = -1.35f;
    [SerializeField] private float silhouetteHoldDuration = 0.55f;
    [SerializeField] private float sidewaysJitter = 0.35f;
    [SerializeField] private float silhouetteScaleMultiplier = 1.18f;
    [SerializeField] private LayerMask groundLayers = Physics.DefaultRaycastLayers;

    [Header("Monster Reveal Look")]
    [SerializeField] private Color skinTintColor = new Color(0.72f, 0.6f, 0.58f, 1f);
    [SerializeField] [Range(0f, 1f)] private float skinTintStrength = 0.32f;
    [SerializeField] [Range(0f, 1f)] private float minimumFaceBrightness = 0.34f;
    [SerializeField] private Color eyeEmissionColor = new Color(1f, 0.08f, 0.08f, 1f);
    [SerializeField] [Range(0f, 5f)] private float eyeEmissionIntensity = 1.7f;

    [Header("Screen Effects")]
    [SerializeField] private float blinkMaxAlpha = 1f;
    [SerializeField] private float blinkInDuration = 0.03f;
    [SerializeField] private float blinkOutDuration = 0.08f;
    [SerializeField] private float vanishBlinkInDuration = 0.028f;
    [SerializeField] private float vanishBlinkOutDuration = 0.08f;
    [SerializeField] private Color redFlashColor = new Color(0.45f, 0f, 0f, 1f);
    [SerializeField] private float redFlashMaxAlpha = 0.58f;
    [SerializeField] private float redFlashInDuration = 0.03f;
    [SerializeField] private float redFlashOutDuration = 0.18f;

    [Header("Scare Vignette")]
    [SerializeField] [Range(0f, 1f)] private float scareVignetteIntensity = 0.84f;
    [SerializeField] private float scareVignetteHoldDuration = 0.7f;
    [SerializeField] private float scareVignetteFadeOutDuration = 1.1f;

    [Header("Camera Shake")]
    [SerializeField] private float cameraShakeDuration = 0.65f;
    [SerializeField] private float cameraShakeMagnitude = 0.18f;
    [SerializeField] private float cameraShakeFrequency = 32f;

    private static FirstCandleSilhouetteScare instance;
    private GameManager subscribedGameManager;
    private Transform playerRoot;
    private Transform playerView;
    private Transform cameraShakeTarget;
    private Vector3 originalCameraTargetLocalPosition;
    private RandomRoam monster;
    private Image blinkOverlayImage;
    private CanvasGroup blinkCanvasGroup;
    private Image redFlashOverlayImage;
    private CanvasGroup redFlashCanvasGroup;
    private AudioSource scareAudioSource;
    private AudioClip lookBackAudioClip;
    private bool isLoadingLookBackAudio;
    private bool scareArmed;
    private bool scareTriggered;
    private float armedTime;
    private float triggerReadyTime;
    private Vector3 armedForward;
    private Coroutine quietDreadCoroutine;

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

        GameManager manager = FindObjectOfType<GameManager>();
        if (manager == null)
        {
            return;
        }

        GameObject controllerObject = new GameObject("FirstCandleSilhouetteScare");
        DontDestroyOnLoad(controllerObject);
        instance = controllerObject.AddComponent<FirstCandleSilhouetteScare>();
    }

    private void OnEnable()
    {
        TryResolveReferences();
        SubscribeToGameManager();
        PreloadLookBackAudio();
    }

    private void Update()
    {
        if (scareTriggered)
        {
            return;
        }

        TryResolveReferences();
        SubscribeToGameManager();

        if (!scareArmed || playerView == null)
        {
            return;
        }

        if (Time.time < triggerReadyTime)
        {
            return;
        }

        Vector3 currentForward = Flatten(playerView.forward);
        if (currentForward.sqrMagnitude < 0.001f)
        {
            return;
        }

        float angle = Vector3.Angle(armedForward, currentForward);
        if (angle >= lookBackAngle)
        {
            scareTriggered = true;
            StartCoroutine(PlayLookBackScare());
        }
    }

    private void OnDestroy()
    {
        if (subscribedGameManager != null)
        {
            subscribedGameManager.CandleLitEvent -= HandleCandleLit;
        }
    }

    private void SubscribeToGameManager()
    {
        if (subscribedGameManager != null && subscribedGameManager == GameManager.Instance)
        {
            return;
        }

        if (subscribedGameManager != null)
        {
            subscribedGameManager.CandleLitEvent -= HandleCandleLit;
        }

        subscribedGameManager = GameManager.Instance;
        if (subscribedGameManager != null)
        {
            subscribedGameManager.CandleLitEvent += HandleCandleLit;
        }
    }

    private void TryResolveReferences()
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

        if (cameraShakeTarget == null && playerRoot != null)
        {
            FirstPersonController controller = playerRoot.GetComponent<FirstPersonController>();
            if (controller != null && controller.CinemachineCameraTarget != null)
            {
                cameraShakeTarget = controller.CinemachineCameraTarget.transform;
                originalCameraTargetLocalPosition = cameraShakeTarget.localPosition;
            }
        }

        if (monster == null)
        {
            monster = FindObjectOfType<RandomRoam>();
        }

        if (blinkCanvasGroup == null)
        {
            CreateBlinkOverlay();
        }

        if (scareAudioSource == null)
        {
            CreateAudioSource();
        }

        if (lookBackAudioClip == null)
        {
            TryAssignLookBackAudioClip();
            if (lookBackAudioClip == null && !isLoadingLookBackAudio)
            {
                StartCoroutine(LoadLookBackAudioClipFromDisk());
            }
        }
    }

    private void HandleCandleLit(int candlesLit)
    {
        if (scareTriggered || scareArmed || candlesLit != triggerCandleCount)
        {
            return;
        }

        if (playerView == null && Camera.main != null)
        {
            playerView = Camera.main.transform;
        }

        if (playerView == null)
        {
            return;
        }

        armedForward = Flatten(playerView.forward);
        if (armedForward.sqrMagnitude < 0.001f)
        {
            armedForward = Flatten(playerRoot != null ? playerRoot.forward : Vector3.forward);
        }

        if (armedForward.sqrMagnitude < 0.001f)
        {
            armedForward = Vector3.forward;
        }

        scareArmed = true;
        armedTime = Time.time;
        float quietPauseDuration = Random.Range(
            Mathf.Min(quietPauseMinDelay, quietPauseMaxDelay),
            Mathf.Max(quietPauseMinDelay, quietPauseMaxDelay));
        triggerReadyTime = armedTime + quietPauseDuration;

        if (quietDreadCoroutine != null)
        {
            StopCoroutine(quietDreadCoroutine);
        }

        quietDreadCoroutine = StartCoroutine(QuietDreadBuildUp(quietPauseDuration));
    }

    private IEnumerator PlayLookBackScare()
    {
        scareArmed = false;
        if (quietDreadCoroutine != null)
        {
            StopCoroutine(quietDreadCoroutine);
            quietDreadCoroutine = null;
        }

        PlayLookBackAudio();
        StartCoroutine(CameraShakeRoutine());
        ScreenVignetteController.TriggerScareBoost(
            scareVignetteIntensity,
            scareVignetteHoldDuration,
            scareVignetteFadeOutDuration);

        yield return Blink(0f, blinkMaxAlpha, blinkInDuration);

        GameObject silhouette = CreateSilhouetteClone();

        StartCoroutine(RedFlashPulse(redFlashMaxAlpha, redFlashInDuration, redFlashOutDuration));
        yield return Blink(blinkMaxAlpha, 0f, blinkOutDuration);

        if (silhouette != null)
        {
            yield return new WaitForSeconds(silhouetteHoldDuration);
            yield return Blink(0f, blinkMaxAlpha, vanishBlinkInDuration);
            StartCoroutine(RedFlashPulse(redFlashMaxAlpha * 0.75f, redFlashInDuration * 0.8f, redFlashOutDuration * 0.8f));
            Destroy(silhouette);
            yield return Blink(blinkMaxAlpha, 0f, vanishBlinkOutDuration);
        }
    }

    private IEnumerator QuietDreadBuildUp(float quietPauseDuration)
    {
        ScreenVignetteController.TriggerScareBoost(
            quietDreadVignetteIntensity,
            quietPauseDuration,
            quietDreadFadeOutDuration);

        float pulseDelay = Mathf.Max(0f, quietPauseDuration - quietDreadRedPulseLeadTime);
        if (pulseDelay > 0f)
        {
            yield return new WaitForSeconds(pulseDelay);
        }

        if (!scareArmed || scareTriggered)
        {
            quietDreadCoroutine = null;
            yield break;
        }

        yield return RedFlashPulse(
            quietDreadRedPulseAlpha,
            redFlashInDuration * 0.85f,
            redFlashOutDuration * 0.75f);

        quietDreadCoroutine = null;
    }

    private IEnumerator Blink(float from, float to, float duration)
    {
        if (blinkCanvasGroup == null)
        {
            yield break;
        }

        if (duration <= 0f)
        {
            blinkCanvasGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            blinkCanvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        blinkCanvasGroup.alpha = to;
    }

    private IEnumerator RedFlashPulse(float maxAlpha, float inDuration, float outDuration)
    {
        if (redFlashCanvasGroup == null)
        {
            yield break;
        }

        if (redFlashOverlayImage != null)
        {
            redFlashOverlayImage.color = redFlashColor;
        }

        float elapsed = 0f;
        while (elapsed < inDuration)
        {
            elapsed += Time.deltaTime;
            redFlashCanvasGroup.alpha = Mathf.Lerp(0f, maxAlpha, elapsed / Mathf.Max(0.0001f, inDuration));
            yield return null;
        }

        redFlashCanvasGroup.alpha = maxAlpha;

        elapsed = 0f;
        while (elapsed < outDuration)
        {
            elapsed += Time.deltaTime;
            redFlashCanvasGroup.alpha = Mathf.Lerp(maxAlpha, 0f, elapsed / Mathf.Max(0.0001f, outDuration));
            yield return null;
        }

        redFlashCanvasGroup.alpha = 0f;
    }

    private IEnumerator CameraShakeRoutine()
    {
        if (cameraShakeTarget == null)
        {
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < cameraShakeDuration)
        {
            elapsed += Time.deltaTime;
            float fade = 1f - (elapsed / Mathf.Max(0.0001f, cameraShakeDuration));
            float sampleTime = Time.time * cameraShakeFrequency;
            float shakeX = (Mathf.PerlinNoise(sampleTime, 0f) - 0.5f) * 2f * cameraShakeMagnitude * fade;
            float shakeY = (Mathf.PerlinNoise(0f, sampleTime) - 0.5f) * 2f * cameraShakeMagnitude * fade;
            cameraShakeTarget.localPosition = originalCameraTargetLocalPosition + new Vector3(shakeX, shakeY, 0f);
            yield return null;
        }

        cameraShakeTarget.localPosition = originalCameraTargetLocalPosition;
    }

    private GameObject CreateSilhouetteClone()
    {
        if (monster == null || playerRoot == null || playerView == null)
        {
            return null;
        }

        GameObject source = monster.gameObject;
        GameObject clone = Instantiate(source);
        clone.name = "MonsterSilhouetteScare";

        foreach (Transform child in clone.GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.layer = LayerMask.NameToLayer("Default");
        }

        PrepareCloneComponents(clone);
        ApplySilhouetteMaterials(clone);
        PositionSilhouette(clone.transform);

        return clone;
    }

    private void PrepareCloneComponents(GameObject clone)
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

        foreach (Light lightComponent in clone.GetComponentsInChildren<Light>(true))
        {
            lightComponent.enabled = false;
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

    private void PositionSilhouette(Transform silhouetteTransform)
    {
        Vector3 forward = Flatten(playerView.forward).normalized;
        Vector3 right = Flatten(playerView.right).normalized;
        float randomSideOffset = Random.Range(-sidewaysJitter, sidewaysJitter);

        Vector3 basePosition = playerRoot.position
            + (forward * silhouetteDistance)
            + (right * randomSideOffset)
            + (Vector3.up * silhouetteVerticalOffset);

        if (Physics.Raycast(basePosition + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, groundLayers, QueryTriggerInteraction.Ignore))
        {
            basePosition.y = hit.point.y;
        }

        silhouetteTransform.position = basePosition;
        silhouetteTransform.localScale *= silhouetteScaleMultiplier;

        Vector3 lookTarget = playerRoot.position;
        lookTarget.y = silhouetteTransform.position.y;
        silhouetteTransform.LookAt(lookTarget);
    }

    private void CreateBlinkOverlay()
    {
        GameObject canvasObject = new GameObject("FirstCandleBlinkCanvas");
        DontDestroyOnLoad(canvasObject);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1990;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject imageObject = new GameObject("BlinkOverlay");
        imageObject.transform.SetParent(canvasObject.transform, false);

        RectTransform rectTransform = imageObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        Image image = imageObject.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;
        blinkOverlayImage = image;

        blinkCanvasGroup = imageObject.AddComponent<CanvasGroup>();
        blinkCanvasGroup.alpha = 0f;
        blinkCanvasGroup.interactable = false;
        blinkCanvasGroup.blocksRaycasts = false;

        GameObject redImageObject = new GameObject("RedFlashOverlay");
        redImageObject.transform.SetParent(canvasObject.transform, false);

        RectTransform redRectTransform = redImageObject.AddComponent<RectTransform>();
        redRectTransform.anchorMin = Vector2.zero;
        redRectTransform.anchorMax = Vector2.one;
        redRectTransform.offsetMin = Vector2.zero;
        redRectTransform.offsetMax = Vector2.zero;

        redFlashOverlayImage = redImageObject.AddComponent<Image>();
        redFlashOverlayImage.color = redFlashColor;
        redFlashOverlayImage.raycastTarget = false;

        redFlashCanvasGroup = redImageObject.AddComponent<CanvasGroup>();
        redFlashCanvasGroup.alpha = 0f;
        redFlashCanvasGroup.interactable = false;
        redFlashCanvasGroup.blocksRaycasts = false;
    }

    private void CreateAudioSource()
    {
        scareAudioSource = gameObject.GetComponent<AudioSource>();
        if (scareAudioSource == null)
        {
            scareAudioSource = gameObject.AddComponent<AudioSource>();
        }

        scareAudioSource.playOnAwake = false;
        scareAudioSource.loop = false;
        scareAudioSource.spatialBlend = 0f;
        scareAudioSource.volume = lookBackAudioVolume;
    }

    private void PlayLookBackAudio()
    {
        if (scareAudioSource == null)
        {
            return;
        }

        if (lookBackAudioClip == null)
        {
            if (!isLoadingLookBackAudio)
            {
                StartCoroutine(LoadLookBackAudioClipFromDisk(playWhenLoaded: true));
            }
            return;
        }

        scareAudioSource.volume = lookBackAudioVolume;
        scareAudioSource.PlayOneShot(lookBackAudioClip, lookBackAudioVolume);
    }

    private void TryAssignLookBackAudioClip()
    {
        AudioClip[] loadedClips = Resources.FindObjectsOfTypeAll<AudioClip>();
        for (int i = 0; i < loadedClips.Length; i++)
        {
            AudioClip clip = loadedClips[i];
            if (clip == null)
            {
                continue;
            }

            if (string.Equals(clip.name, lookBackAudioClipName, System.StringComparison.OrdinalIgnoreCase))
            {
                lookBackAudioClip = clip;
                return;
            }
        }
    }

    private void PreloadLookBackAudio()
    {
        if (lookBackAudioClip != null || isLoadingLookBackAudio)
        {
            return;
        }

        TryAssignLookBackAudioClip();
        if (lookBackAudioClip == null)
        {
            StartCoroutine(LoadLookBackAudioClipFromDisk());
        }
    }

    private IEnumerator LoadLookBackAudioClipFromDisk(bool playWhenLoaded = false)
    {
        isLoadingLookBackAudio = true;

        string[] candidatePaths =
        {
            Path.Combine(Application.dataPath, "Audio", "Jumpscare_lookback.mp3"),
            Path.Combine(Application.dataPath, "Audio", "jumpscare_lookback.mp3"),
            Path.Combine(Application.dataPath, "Audio", "Jumpscare_lookback.wav"),
            Path.Combine(Application.dataPath, "Audio", "jumpscare_lookback.wav")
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

                lookBackAudioClip = DownloadHandlerAudioClip.GetContent(request);
                if (lookBackAudioClip != null)
                {
                    lookBackAudioClip.name = lookBackAudioClipName;
                    break;
                }
            }
        }

        isLoadingLookBackAudio = false;

        if (playWhenLoaded && scareAudioSource != null && lookBackAudioClip != null)
        {
            scareAudioSource.volume = lookBackAudioVolume;
            scareAudioSource.PlayOneShot(lookBackAudioClip, lookBackAudioVolume);
        }
    }

    private static Vector3 Flatten(Vector3 vector)
    {
        vector.y = 0f;
        return vector.normalized;
    }
}
