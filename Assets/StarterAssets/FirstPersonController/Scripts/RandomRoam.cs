using UnityEngine;
using UnityEngine.AI;
using StarterAssets;
using System.Collections.Generic;

[RequireComponent(typeof(NavMeshAgent))]
public class RandomRoam : MonoBehaviour
{
    [Header("Visual Model")]
    public Transform visualRoot;
    public string preferredVisualChildName = "monster_walks";
    public bool disableOtherVisualChildren = true;
    public bool lockVisualRootToParent = true;
    public bool disablePhysicsOnVisualChildren = true;

    [Header("Roam Settings")]
    public float roamRadius = 20f;
    public float roamSpeed = 3.5f;
    public float lowCandleRoamSpeed = 2.6f;
    public float waitTimeMin = 2f;
    public float waitTimeMax = 5f;
    public bool useAnimation = true;

    [Header("Detection Settings")]
    public float detectionRadius = 15f;
    public float detectionRadiusAtThreeCandles = 45f; // Longer-range detection once the ritual becomes dangerous
    public float lampDetectionMultiplier = 2.5f; // Lamp makes detection much easier
    public float visionConeAngle = 110f;
    public float lampVisionConeBonus = 18f;
    public float movingVisionRangeBonus = 0.2f;
    public float closeVisionDistance = 3f;
    public float monsterEyeHeight = 1.6f;
    public float playerEyeHeight = 1.4f;
    public LayerMask lineOfSightLayers = Physics.DefaultRaycastLayers;
    public float hearingMovementThreshold = 0.15f;
    public float walkHearingMultiplier = 0.7f;
    public float sprintHearingMultiplier = 1.35f;
    public float hearingRangeBonusAtThreeCandles = 5f;
    public float stalkingSpeed = 2.0f;
    public float chaseSpeed = 5.0f;
    public float reducedChaseSpeed = 4.5f; // Reduced speed for 3+ candles (slightly more fair)
    public float twoCandleChaseSpeed = 4.0f;
    public float lowCandleChaseSpeed = 3.1f;
    public float acceleratedSpeed = 8.0f; // Speed when monster gets very close for jump scare
    public float lowCandleAccelerationSpeed = 4.8f;
    public float accelerationDistance = 10.0f; // Distance at which monster accelerates
    public float jumpscareTriggerDistance = 4.5f; // Distance where the monster is close enough to trigger the scare
    public float jumpscareCooldown = 2.5f;
    public float stalkingDistance = 8f;
    public float twoCandleChaseTriggerDistance = 10f;
    public float chaseDistance = 4f;
    public float catchDistance = 1.25f; // Actual reach distance when the monster is fully chasing
    public float targetSampleRadius = 3f; // Helps chase the player even if the player is slightly off-navmesh
    public float relocationCooldown = 10f;
    public float maxPlayerDistance = 50f; // If player gets farther than this, relocate monster
    public float staringDuration = 2.0f; // How long monster stares before chasing

    [Header("Audio")]
    public AudioClip horrorScreamClip;
    [Range(0f, 1f)] public float horrorScreamVolume = 0.9f;
    public float horrorScreamCooldown = 3f;
    public float horrorScreamTriggerDistance = 16f;
    public bool horrorScreamRequiresLineOfSight = true;
    public float horrorScreamCloseRangeOverride = 7.5f;
    public float horrorScreamMinDistance = 2f;
    public float horrorScreamMaxDistance = 24f;
    [Range(0f, 1f)] public float horrorScreamSpatialBlend = 0.7f;

    [Header("Relocation Distances by Candle Level")]
    // 0 Candles: Chill atmosphere, monster too far to see
    public float relocation0CandlesMinRadius = 40f;
    public float relocation0CandlesMaxRadius = 60f;

    // 1 Candle: Far but can be seen, still roams
    public float relocation1CandleMinRadius = 25f;
    public float relocation1CandleMaxRadius = 40f;

    // 2 Candles: Far but not too far
    public float relocation2CandlesMinRadius = 15f;
    public float relocation2CandlesMaxRadius = 30f;

    // 3+ Candles: Close (relentless hunt)
    public float relocation3CandlesMinRadius = 8f;
    public float relocation3CandlesMaxRadius = 15f;

    [Header("Animation")]
    public string walkingBoolName = "IsWalking";
    public string speedFloatName = "Speed";
    public float animationSpeedThreshold = 0.1f;
    public AnimationClip runningAnimationClip;
    public int runningAnimationCandleThreshold = 2;
    public bool useRunningAnimationWhenHunting = true;
    public bool useRunningAnimationWhenStalking = false;
    public float runningVisualYOffset = 0f;
    public bool scaleAnimationPlaybackToMovement = true;
    public bool autoCalibrateAnimationReferenceSpeed = true;
    public bool useDesiredVelocityForAnimationSync = true;
    public float animationReferenceMoveSpeed = 3.5f;
    public float animationPlaybackMultiplier = 1f;
    public float runningAnimationPlaybackMultiplier = 0.75f;
    public float minAnimationPlaybackSpeed = 0f;
    public float maxAnimationPlaybackSpeed = 2f;
    public float animationPlaybackSmoothing = 8f;

    private NavMeshAgent agent;
    private Animator animator;
    private Rigidbody rb;
    private MonsterEyeGlow eyeGlow;
    private AudioSource screamAudioSource;
    private float waitTimer;
    private bool isWaiting = false;
    private Vector3 startPosition;
    private CharacterController playerCharacterController;
    private StarterAssetsInputs playerInputs;
    private LampLightController playerLamp;

    private bool hasWalkingBool = false;
    private bool hasSpeedFloat = false;

    // Horror progression states
    private enum MonsterState { Roaming, Stalking, Staring, Hunting }
    private MonsterState currentState = MonsterState.Roaming;
    private Transform playerTransform;
    private Vector3 lastKnownPlayerPosition; // Track player position for relentless hunting at 3+ candles
    private float relocationTimer = 0f;
    private bool playerDetected = false;
    private float staringTimer = 0f;
    private bool wasStalking = false;
    private bool playerWasInJumpscareRange = false;
    private float jumpscareCooldownTimer = 0f;
    private float horrorScreamCooldownTimer = 0f;
    private Vector3 visualRootLocalPosition;
    private Quaternion visualRootLocalRotation;
    private Vector3 visualRootLocalScale;
    private bool hasStoredVisualRootTransform = false;
    private float currentAnimatorPlaybackSpeed = 1f;
    private float detectedAnimationReferenceSpeed = -1f;
    private RuntimeAnimatorController baseAnimatorController;
    private AnimatorOverrideController runningOverrideController;
    private AnimationClip baseLocomotionClip;
    private bool usingRunningAnimation = false;

    void Awake()
    {
        ConfigureVisualModel();
    }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("RandomRoam: NavMeshAgent component required!");
            enabled = false;
            return;
        }

        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            Debug.Log("RandomRoam: Added kinematic Rigidbody for collision.");
        }

        // Get eye glow component
        eyeGlow = GetComponent<MonsterEyeGlow>();
        if (eyeGlow == null)
        {
            eyeGlow = gameObject.AddComponent<MonsterEyeGlow>();
            Debug.Log("RandomRoam: Added MonsterEyeGlow component for horror effects.");
        }

        screamAudioSource = GetComponent<AudioSource>();
        if (screamAudioSource == null)
        {
            screamAudioSource = gameObject.AddComponent<AudioSource>();
        }

        screamAudioSource.playOnAwake = false;
        screamAudioSource.loop = false;
        screamAudioSource.spatialBlend = horrorScreamSpatialBlend;
        screamAudioSource.minDistance = horrorScreamMinDistance;
        screamAudioSource.maxDistance = horrorScreamMaxDistance;
        screamAudioSource.volume = horrorScreamVolume;

        if (horrorScreamClip == null)
        {
            TryAssignHorrorScreamClip();
        }

        if (horrorScreamClip != null && horrorScreamClip.loadState == AudioDataLoadState.Unloaded)
        {
            horrorScreamClip.LoadAudioData();
        }

        if (horrorScreamClip == null)
        {
            Debug.LogWarning("RandomRoam: No horror scream clip assigned or found. Detection scream will be silent.");
        }

        agent.speed = GetRoamSpeedForCandles(GetCandlesLitCount());
        agent.stoppingDistance = 1f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

        if (animationReferenceMoveSpeed <= 0f)
        {
            animationReferenceMoveSpeed = Mathf.Max(0.01f, GetRoamSpeedForCandles(GetCandlesLitCount()));
        }

        // Find player
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            lastKnownPlayerPosition = playerTransform.position; // Initialize tracking
            playerCharacterController = playerObj.GetComponent<CharacterController>();
            playerInputs = playerObj.GetComponent<StarterAssetsInputs>();
        }
        else
        {
            Debug.LogWarning("RandomRoam: Player not found with tag 'Player'");
        }

        playerLamp = FindObjectOfType<LampLightController>();

        if (useAnimation)
        {
            animator = GetAnimatorFromVisualModel();
            if (animator == null)
            {
                Debug.LogWarning("RandomRoam: Animator component not found on Morreth.");
            }
            else
            {
                animator.applyRootMotion = false;
                animator.updateMode = AnimatorUpdateMode.Normal;
                InitializeAnimationControllers();
                RefreshAnimatorParameterCache();
                CacheAnimationReferenceSpeed();
            }
        }

        startPosition = transform.position;
        if (!agent.isOnNavMesh)
        {
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(transform.position, out navHit, 5f, NavMesh.AllAreas))
            {
                startPosition = navHit.position;
                transform.position = navHit.position;
                Debug.Log("RandomRoam: Snapped Morreth to nearest navmesh position.");
            }
            else
            {
                Debug.LogWarning("RandomRoam: Morreth is not on a NavMesh. Please bake navmesh and place the character on it.");
            }
        }

        // Initialize horror visual effects
        ScreenVignetteController.CreateVignetteUI();
        MonsterJumpscareUI.CreateJumpscareUI();

        SetRandomDestination();
    }

    void ConfigureVisualModel()
    {
        if (visualRoot == null)
        {
            visualRoot = FindVisualRootByName(preferredVisualChildName);
        }

        if (visualRoot == null)
        {
            Animator fallbackAnimator = GetComponentInChildren<Animator>(true);
            if (fallbackAnimator != null)
            {
                visualRoot = fallbackAnimator.transform;
            }
        }

        if (visualRoot == null)
        {
            return;
        }

        if (disableOtherVisualChildren)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child == null)
                {
                    continue;
                }

                bool isSelectedVisual =
                    child == visualRoot ||
                    child.IsChildOf(visualRoot) ||
                    visualRoot.IsChildOf(child);

                bool looksLikeVisualModel =
                    child.GetComponentInChildren<Renderer>(true) != null ||
                    child.GetComponentInChildren<Animator>(true) != null;

                if (looksLikeVisualModel && !isSelectedVisual)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        visualRoot.gameObject.SetActive(true);
        StoreVisualRootTransform();
        PrepareVisualRootComponents();
    }

    void StoreVisualRootTransform()
    {
        if (visualRoot == null)
        {
            hasStoredVisualRootTransform = false;
            return;
        }

        visualRootLocalPosition = visualRoot.localPosition;
        visualRootLocalRotation = visualRoot.localRotation;
        visualRootLocalScale = visualRoot.localScale;
        hasStoredVisualRootTransform = true;
    }

    void PrepareVisualRootComponents()
    {
        if (visualRoot == null)
        {
            return;
        }

        Animator[] animators = visualRoot.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] == null)
            {
                continue;
            }

            animators[i].applyRootMotion = false;
            animators[i].updateMode = AnimatorUpdateMode.Normal;
        }

        if (!disablePhysicsOnVisualChildren)
        {
            return;
        }

        Rigidbody[] rigidbodies = visualRoot.GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < rigidbodies.Length; i++)
        {
            Rigidbody childBody = rigidbodies[i];
            if (childBody == null || childBody.gameObject == gameObject)
            {
                continue;
            }

            childBody.isKinematic = true;
            childBody.useGravity = false;
        }

        Collider[] colliders = visualRoot.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider childCollider = colliders[i];
            if (childCollider == null || childCollider.gameObject == gameObject)
            {
                continue;
            }

            childCollider.enabled = false;
        }
    }

    Transform FindVisualRootByName(string targetName)
    {
        if (string.IsNullOrWhiteSpace(targetName))
        {
            return null;
        }

        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child == null || child == transform)
            {
                continue;
            }

            if (string.Equals(child.name, targetName, System.StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        return null;
    }

    Animator GetAnimatorFromVisualModel()
    {
        if (visualRoot != null)
        {
            Animator visualAnimator = visualRoot.GetComponentInChildren<Animator>(true);
            if (visualAnimator != null)
            {
                return visualAnimator;
            }
        }

        return GetComponentInChildren<Animator>(true);
    }

    void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        if (jumpscareCooldownTimer > 0f)
        {
            jumpscareCooldownTimer -= Time.deltaTime;
        }

        if (horrorScreamCooldownTimer > 0f)
        {
            horrorScreamCooldownTimer -= Time.deltaTime;
        }

        // Check if player is too far and relocate if necessary
        CheckPlayerDistanceAndRelocate();

        // Update monster state based on game progression
        UpdateMonsterState();

        // Handle detection and behavior based on current state
        switch (currentState)
        {
            case MonsterState.Roaming:
                HandleRoaming();
                break;
            case MonsterState.Stalking:
                HandleStalking();
                break;
            case MonsterState.Staring:
                HandleStaring();
                break;
            case MonsterState.Hunting:
                HandleHunting();
                break;
        }

        // Keep model upright while walking/waiting
        transform.eulerAngles = new Vector3(0, transform.eulerAngles.y, 0);
        UpdateAnimationControllerState();

        // Update animation
        if (animator != null)
        {
            float speed = GetAnimationSyncSpeed();
            bool isMoving = speed > animationSpeedThreshold;

            if (hasWalkingBool)
            {
                animator.SetBool(walkingBoolName, isMoving);
            }

            if (hasSpeedFloat)
            {
                animator.SetFloat(speedFloatName, speed);
            }

            if (!hasWalkingBool && !hasSpeedFloat)
            {
                animator.speed = isMoving ? 1f : 0f;
            }

            if (scaleAnimationPlaybackToMovement)
            {
                float targetPlaybackSpeed = 0f;
                if (isMoving)
                {
                    float referenceSpeed = GetEffectiveAnimationReferenceSpeed();
                    float normalizedMoveSpeed = speed / Mathf.Max(0.01f, referenceSpeed);
                    float playbackMultiplier = usingRunningAnimation
                        ? runningAnimationPlaybackMultiplier
                        : animationPlaybackMultiplier;
                    targetPlaybackSpeed = normalizedMoveSpeed * playbackMultiplier;
                }

                targetPlaybackSpeed = Mathf.Clamp(targetPlaybackSpeed, minAnimationPlaybackSpeed, maxAnimationPlaybackSpeed);
                currentAnimatorPlaybackSpeed = Mathf.Lerp(
                    currentAnimatorPlaybackSpeed,
                    targetPlaybackSpeed,
                    Time.deltaTime * animationPlaybackSmoothing);

                animator.speed = currentAnimatorPlaybackSpeed;
            }
        }

        UpdateJumpscareTrigger();
    }

    void LateUpdate()
    {
        if (!lockVisualRootToParent || visualRoot == null || !hasStoredVisualRootTransform)
        {
            return;
        }

        Vector3 targetLocalPosition = visualRootLocalPosition;
        if (usingRunningAnimation)
        {
            targetLocalPosition += Vector3.up * runningVisualYOffset;
        }

        visualRoot.localPosition = targetLocalPosition;
        visualRoot.localRotation = visualRootLocalRotation;
        visualRoot.localScale = visualRootLocalScale;
    }

    void InitializeAnimationControllers()
    {
        if (animator == null)
        {
            return;
        }

        baseAnimatorController = animator.runtimeAnimatorController;
        baseLocomotionClip = GetPrimaryAnimationClip(baseAnimatorController);
        runningOverrideController = null;
        usingRunningAnimation = false;

        if (baseAnimatorController == null || baseLocomotionClip == null || runningAnimationClip == null)
        {
            return;
        }

        runningOverrideController = new AnimatorOverrideController(baseAnimatorController);
        AnimationClipOverrides overrides = new AnimationClipOverrides(runningOverrideController.overridesCount);
        runningOverrideController.GetOverrides(overrides);
        overrides[baseLocomotionClip.name] = runningAnimationClip;
        runningOverrideController.ApplyOverrides(overrides);
    }

    void RefreshAnimatorParameterCache()
    {
        hasWalkingBool = false;
        hasSpeedFloat = false;

        if (animator == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == walkingBoolName && parameter.type == AnimatorControllerParameterType.Bool)
                hasWalkingBool = true;

            if (parameter.name == speedFloatName && parameter.type == AnimatorControllerParameterType.Float)
                hasSpeedFloat = true;
        }

        if (!hasWalkingBool && !hasSpeedFloat)
        {
            Debug.LogWarning("RandomRoam: Animator controller has no stable parameters; using animator.speed fallback.");
        }
    }

    AnimationClip GetPrimaryAnimationClip(RuntimeAnimatorController controller)
    {
        if (controller == null)
        {
            return null;
        }

        AnimationClip[] clips = controller.animationClips;
        if (clips == null || clips.Length == 0)
        {
            return null;
        }

        AnimationClip bestClip = null;
        float bestClipLength = 0f;

        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip clip = clips[i];
            if (clip == null)
            {
                continue;
            }

            if (bestClip == null || clip.length > bestClipLength)
            {
                bestClip = clip;
                bestClipLength = clip.length;
            }
        }

        return bestClip;
    }

    void UpdateAnimationControllerState()
    {
        if (animator == null || baseAnimatorController == null)
        {
            return;
        }

        bool shouldUseRunAnimation = false;
        bool canUseRunningAnimation = HasReachedRunningAnimationThreshold();

        if (runningAnimationClip != null && runningOverrideController != null)
        {
            if (canUseRunningAnimation && currentState == MonsterState.Hunting && useRunningAnimationWhenHunting)
            {
                shouldUseRunAnimation = true;
            }
            else if (canUseRunningAnimation && currentState == MonsterState.Stalking && useRunningAnimationWhenStalking)
            {
                shouldUseRunAnimation = true;
            }
        }

        if (shouldUseRunAnimation == usingRunningAnimation)
        {
            return;
        }

        RuntimeAnimatorController targetController = shouldUseRunAnimation && runningOverrideController != null
            ? runningOverrideController
            : baseAnimatorController;

        animator.runtimeAnimatorController = targetController;
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.Normal;
        usingRunningAnimation = shouldUseRunAnimation;
        currentAnimatorPlaybackSpeed = 1f;
        RefreshAnimatorParameterCache();
        CacheAnimationReferenceSpeed();
    }

    bool HasReachedRunningAnimationThreshold()
    {
        if (runningAnimationCandleThreshold <= 0)
        {
            return true;
        }

        if (GameManager.Instance == null)
        {
            return false;
        }

        return GameManager.Instance.GetCandlesLit() >= runningAnimationCandleThreshold;
    }

    void CacheAnimationReferenceSpeed()
    {
        detectedAnimationReferenceSpeed = -1f;

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        if (clips == null || clips.Length == 0)
        {
            return;
        }

        AnimationClip bestClip = GetPrimaryAnimationClip(animator.runtimeAnimatorController);

        if (bestClip == null)
        {
            return;
        }

        float clipAverageSpeed = bestClip.averageSpeed.magnitude;
        if (clipAverageSpeed > 0.01f)
        {
            detectedAnimationReferenceSpeed = clipAverageSpeed;
            Debug.Log($"RandomRoam: Auto-calibrated animation reference speed to {detectedAnimationReferenceSpeed:F2} from clip '{bestClip.name}'.");
        }
    }

    float GetEffectiveAnimationReferenceSpeed()
    {
        if (autoCalibrateAnimationReferenceSpeed && detectedAnimationReferenceSpeed > 0.01f)
        {
            return detectedAnimationReferenceSpeed;
        }

        return Mathf.Max(0.01f, animationReferenceMoveSpeed);
    }

    float GetAnimationSyncSpeed()
    {
        if (agent == null)
        {
            return 0f;
        }

        float actualSpeed = agent.velocity.magnitude;
        if (!useDesiredVelocityForAnimationSync)
        {
            return actualSpeed;
        }

        float desiredSpeed = agent.desiredVelocity.magnitude;

        if (agent.isStopped || !agent.hasPath)
        {
            return actualSpeed;
        }

        return Mathf.Max(actualSpeed, desiredSpeed);
    }

    private sealed class AnimationClipOverrides : List<KeyValuePair<AnimationClip, AnimationClip>>
    {
        public AnimationClipOverrides(int capacity) : base(capacity) { }

        public AnimationClip this[string name]
        {
            set
            {
                for (int i = 0; i < Count; i++)
                {
                    if (this[i].Key != null && this[i].Key.name.Equals(name))
                    {
                        this[i] = new KeyValuePair<AnimationClip, AnimationClip>(this[i].Key, value);
                        return;
                    }
                }
            }
        }
    }

    void SetRandomDestination()
    {
        Vector3 randomDirection = Random.insideUnitSphere * roamRadius;
        randomDirection += startPosition;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, roamRadius, NavMesh.AllAreas))
        {
            agent.isStopped = false;
            bool destinationAccepted = agent.SetDestination(hit.position);
            if (!destinationAccepted)
            {
                Debug.LogWarning("RandomRoam: Agent failed to create a path to the sampled destination.");
                Invoke("SetRandomDestination", 1f);
            }
        }
        else
        {
            // Fallback: try again
            Invoke("SetRandomDestination", 1f);
        }
    }

    void StartWaiting()
    {
        isWaiting = true;
        waitTimer = Random.Range(waitTimeMin, waitTimeMax);
        agent.isStopped = true;

        if (animator != null)
        {
            if (hasWalkingBool)
            {
                animator.SetBool(walkingBoolName, false);
            }

            if (hasSpeedFloat)
            {
                animator.SetFloat(speedFloatName, 0f);
            }

            if (!hasWalkingBool && !hasSpeedFloat)
            {
                animator.speed = 0f;
            }
        }
    }

    void UpdateMonsterState()
    {
        if (GameManager.Instance == null || playerTransform == null)
            return;

        int candlesLit = GameManager.Instance.GetCandlesLit();
        bool ritualActive = GameManager.Instance.IsRitualActive();

        // Update state based on candles lit
        if (candlesLit >= 3 || ritualActive)
        {
            // If we just entered hunting mode and can detect player, start staring
            if (currentState != MonsterState.Hunting && currentState != MonsterState.Staring)
            {
                if (CanDetectPlayer())
                {
                    currentState = MonsterState.Staring;
                    staringTimer = staringDuration;
                    agent.isStopped = true; // Stop moving while staring
                    // ACTIVATE EYE GLOW for horror effect!
                    if (eyeGlow != null)
                        eyeGlow.SetGlowing(true);
                    PlayHorrorScream();
                    Debug.Log("RandomRoam: Monster spotted player - entering staring mode with GLOWING EYES!");
                }
                else
                {
                    currentState = MonsterState.Hunting;
                    agent.speed = reducedChaseSpeed; // Use reduced speed for fairness
                    Debug.Log("RandomRoam: 3+ CANDLES LIT! Entering RELENTLESS HUNTING mode - Monster cannot be escaped!");
                }
            }
        }
        else if (candlesLit >= 2)
        {
            bool canDetectPlayer = CanDetectPlayer();
            float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            bool hasVisualContact = CanSeePlayer(GetBaseDetectionRadius());

            if (canDetectPlayer)
            {
                bool shouldChaseAtTwoCandles = hasVisualContact || distanceToPlayer <= twoCandleChaseTriggerDistance;

                if (shouldChaseAtTwoCandles)
                {
                    if (currentState != MonsterState.Hunting)
                    {
                        currentState = MonsterState.Hunting;
                        agent.isStopped = false;
                        isWaiting = false;
                        PlayHorrorScream();
                        Debug.Log("RandomRoam: 2 candles lit - monster has committed to a chase.");
                    }

                    agent.speed = twoCandleChaseSpeed;
                }
                else
                {
                    if (currentState != MonsterState.Stalking)
                    {
                        currentState = MonsterState.Stalking;
                        agent.isStopped = false;
                        isWaiting = false;
                        PlayHorrorScream();
                        Debug.Log("RandomRoam: 2 candles lit - monster is stalking the player.");
                    }

                    agent.speed = stalkingSpeed;
                }
            }
            else if (currentState != MonsterState.Roaming)
            {
                currentState = MonsterState.Roaming;
                agent.speed = roamSpeed;
                agent.isStopped = false;
                isWaiting = false;
                SetRandomDestination();
                Debug.Log("RandomRoam: 2 candles lit but player not detected - resuming roaming.");
            }
        }
        else
        {
            // Even with 0-1 candles, monster can detect and briefly chase player
            // But only if not already in brief chase mode
            if (currentState != MonsterState.Hunting)
            {
                currentState = MonsterState.Roaming;
                agent.speed = GetRoamSpeedForCandles(candlesLit);
            }

            // If monster detects player while roaming, switch to brief hunting mode
            if (CanDetectPlayer() && currentState == MonsterState.Roaming)
            {
                currentState = MonsterState.Hunting;
                agent.speed = lowCandleChaseSpeed;
                PlayHorrorScream();
                Debug.Log("RandomRoam: Monster detected player while roaming - brief chase mode");
            }
        }
    }

    void HandleRoaming()
    {
        // If we're in brief hunting mode from roaming detection, handle that
        if (currentState == MonsterState.Hunting && GameManager.Instance.GetCandlesLit() < 2)
        {
            HandleBriefChase();
            return;
        }

        // At 3+ candles: dangerous roaming with random relocations near player!
        if (GameManager.Instance != null && GameManager.Instance.GetCandlesLit() >= 3)
        {
            relocationTimer -= Time.deltaTime;
            if (relocationTimer <= 0f)
            {
                // Randomly decide to relocate near player
                if (Random.value < 0.3f) // 30% chance each cooldown period
                {
                    RelocateAroundPlayer();
                    Debug.Log("RandomRoam: DANGEROUS RELOCATION! Monster suddenly appears near player during roaming!");
                }
                relocationTimer = relocationCooldown;
            }
        }

        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                isWaiting = false;
                SetRandomDestination();
            }
        }
        else
        {
            // Check if reached destination or path is invalid
            if (!agent.pathPending && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete || agent.remainingDistance <= agent.stoppingDistance))
            {
                StartWaiting();
            }
        }
    }

    void HandleStalking()
    {
        if (playerTransform == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        bool canDetectPlayer = CanDetectPlayer();

        // If player is out of range/detection, return to roaming
        if (!canDetectPlayer || distanceToPlayer > detectionRadius * 1.2f)
        {
            currentState = MonsterState.Roaming;
            agent.speed = GetRoamSpeedForCandles(GetCandlesLitCount());
            agent.isStopped = false;
            isWaiting = false;
            relocationTimer = relocationCooldown;
            SetRandomDestination();
            Debug.Log("RandomRoam: Player out of range - returning to roaming");
            return;
        }

        bool hasVisualContact = CanSeePlayer(GetBaseDetectionRadius());
        if (hasVisualContact || distanceToPlayer <= twoCandleChaseTriggerDistance)
        {
            currentState = MonsterState.Hunting;
            agent.isStopped = false;
            agent.speed = twoCandleChaseSpeed;
            TrySetDestinationToPlayer();
            Debug.Log("RandomRoam: Stalking escalated into a chase.");
            return;
        }

        if (canDetectPlayer && distanceToPlayer <= detectionRadius)
        {
            // Move closer to the player without backing away when they approach.
            Vector3 directionToPlayer = (playerTransform.position - transform.position).normalized;
            Vector3 targetPos = playerTransform.position - directionToPlayer * (stalkingDistance * 0.5f);

            // Try to find valid navmesh position
            NavMeshHit hit;
            if (NavMesh.SamplePosition(targetPos, out hit, stalkingDistance, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
        }
        else
        {
            // Relocate closer to player periodically
            relocationTimer -= Time.deltaTime;
            if (relocationTimer <= 0f)
            {
                RelocateCloserToPlayer();
                relocationTimer = relocationCooldown;
            }
        }
    }

    void HandleHunting()
    {
        if (playerTransform == null)
            return;

        int candlesLit = (GameManager.Instance != null) ? GameManager.Instance.GetCandlesLit() : 0;
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        // At 3+ candles: monster can still lose player if too far or out of sight
        // But it roams with dangerous random relocations
        if (candlesLit >= 3)
        {
            // Lost player at distance or out of detection range
            if (distanceToPlayer > maxPlayerDistance || !CanDetectPlayer())
            {
                currentState = MonsterState.Roaming;
                agent.speed = GetRoamSpeedForCandles(candlesLit);
                agent.isStopped = false;
                isWaiting = false; // Reset wait state
                relocationTimer = relocationCooldown; // Reset relocation timer
                SetRandomDestination(); // Start roaming with a new destination
                Debug.Log($"RandomRoam: Lost player at {distanceToPlayer:F1}m - returning to ROAMING (but will randomly relocate near player!)");
                return;
            }
            // Can still detect player, keep chasing
            lastKnownPlayerPosition = playerTransform.position;
            agent.isStopped = false;
            bool destinationAccepted = TrySetDestinationToPlayer();
            
            // Check if path is valid - if not, return to roaming
            if (!destinationAccepted || (!agent.pathPending && agent.pathStatus == NavMeshPathStatus.PathInvalid))
            {
                Debug.LogWarning($"RandomRoam: Cannot reach player at {distanceToPlayer:F1}m - path invalid, returning to roaming");
                currentState = MonsterState.Roaming;
                isWaiting = false;
                relocationTimer = relocationCooldown;
                SetRandomDestination();
                return;
            }
        }
        else if (CanDetectPlayer())
        {
            // Regular hunting for 0-2 candles
            lastKnownPlayerPosition = playerTransform.position;
            agent.isStopped = false;
            bool destinationAccepted = TrySetDestinationToPlayer();
            
            // Check if path is valid - if not, return to roaming
            if (!destinationAccepted || (!agent.pathPending && agent.pathStatus == NavMeshPathStatus.PathInvalid))
            {
                Debug.LogWarning($"RandomRoam: Cannot reach player during hunting - path invalid, returning to roaming");
                currentState = MonsterState.Roaming;
                isWaiting = false;
                relocationTimer = relocationCooldown;
                SetRandomDestination();
                return;
            }
        }
        else
        {
            // Lost detection and not at 3+ candles, return to roaming
            currentState = MonsterState.Roaming;
            agent.speed = GetRoamSpeedForCandles(candlesLit);
            agent.isStopped = false;
            isWaiting = false; // Reset wait state
            relocationTimer = relocationCooldown; // Reset relocation timer
            SetRandomDestination(); // Start roaming with a new destination
            Debug.Log("RandomRoam: Lost player detection - returning to roaming");
            return;
        }

        agent.stoppingDistance = Mathf.Min(chaseDistance, catchDistance);

        // ACCELERATE FOR JUMP SCARE when monster gets very close!
        if (distanceToPlayer <= accelerationDistance)
        {
            float accelerationSpeed = candlesLit <= 1 ? lowCandleAccelerationSpeed : acceleratedSpeed;
            agent.speed = accelerationSpeed;
            Debug.Log($"RandomRoam: MONSTER ACCELERATING! Distance: {distanceToPlayer:F1}m - Speed: {accelerationSpeed}");
        }
        else
        {
            agent.speed = candlesLit <= 1 ? lowCandleChaseSpeed : reducedChaseSpeed;
        }
    }

    void HandleStaring()
    {
        if (playerTransform == null)
            return;

        // Face the player while staring
        Vector3 directionToPlayer = playerTransform.position - transform.position;
        directionToPlayer.y = 0; // Keep monster upright
        if (directionToPlayer != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToPlayer);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 3f);
        }

        // Count down staring timer
        staringTimer -= Time.deltaTime;

        // Transition to hunting when timer expires
        if (staringTimer <= 0f)
        {
            currentState = MonsterState.Hunting;
            agent.isStopped = false;
            agent.speed = reducedChaseSpeed; // Use reduced chase speed
            // TURN OFF EYE GLOW when starting chase
            if (eyeGlow != null)
                eyeGlow.SetGlowing(false);
            PlayHorrorScream();
            Debug.Log("RandomRoam: Staring complete - beginning chase! Eyes no longer glowing.");
        }
    }

    void HandleBriefChase()
    {
        if (playerTransform == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        // Brief chase - get closer but not as aggressive as full hunting
        if (CanDetectPlayer() && distanceToPlayer > stalkingDistance)
        {
            agent.isStopped = false;
            agent.SetDestination(playerTransform.position);
            agent.stoppingDistance = stalkingDistance; // Keep some distance

            // ACCELERATE FOR JUMP SCARE even in brief chase!
            if (distanceToPlayer <= accelerationDistance)
            {
                agent.speed = lowCandleAccelerationSpeed;
                Debug.Log($"RandomRoam: MONSTER ACCELERATING IN BRIEF CHASE! Distance: {distanceToPlayer:F1}m");
            }
            else
            {
                agent.speed = lowCandleChaseSpeed;
            }
        }
        else
        {
            // Lost detection or got close enough - return to roaming
            currentState = MonsterState.Roaming;
            agent.speed = GetRoamSpeedForCandles(GetCandlesLitCount());
            Debug.Log("RandomRoam: Brief chase ended - returning to roaming");
        }
    }

    int GetCandlesLitCount()
    {
        return GameManager.Instance != null ? GameManager.Instance.GetCandlesLit() : 0;
    }

    float GetRoamSpeedForCandles(int candlesLit)
    {
        return candlesLit <= 1 ? lowCandleRoamSpeed : roamSpeed;
    }

    void UpdateJumpscareTrigger()
    {
        if (playerTransform == null)
            return;

        bool canJumpscare =
            currentState == MonsterState.Hunting ||
            currentState == MonsterState.Stalking ||
            currentState == MonsterState.Staring;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        bool inJumpscareRange = canJumpscare && distanceToPlayer <= jumpscareTriggerDistance;

        if (inJumpscareRange)
        {
            if (!playerWasInJumpscareRange && jumpscareCooldownTimer <= 0f)
            {
                MonsterJumpscareUI.TriggerJumpscare();
                jumpscareCooldownTimer = jumpscareCooldown;
                Debug.Log($"RandomRoam: Jumpscare triggered at distance {distanceToPlayer:F1}m");
            }

            playerWasInJumpscareRange = true;
        }
        else if (!canJumpscare || distanceToPlayer > jumpscareTriggerDistance + 0.5f)
        {
            playerWasInJumpscareRange = false;
        }
    }

    bool TrySetDestinationToPlayer()
    {
        if (playerTransform == null || agent == null || !agent.isOnNavMesh)
            return false;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(playerTransform.position, out hit, targetSampleRadius, NavMesh.AllAreas))
        {
            return agent.SetDestination(hit.position);
        }

        return agent.SetDestination(playerTransform.position);
    }

    void PlayHorrorScream()
    {
        if (screamAudioSource == null || horrorScreamClip == null || horrorScreamCooldownTimer > 0f)
            return;

        if (playerTransform == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        if (distanceToPlayer > horrorScreamTriggerDistance)
            return;

        bool hasLineOfSight = CanSeePlayer(GetBaseDetectionRadius());
        bool isInCloseRangeOverride = distanceToPlayer <= horrorScreamCloseRangeOverride;

        if (horrorScreamRequiresLineOfSight && !hasLineOfSight && !isInCloseRangeOverride)
            return;

        if (horrorScreamClip.loadState == AudioDataLoadState.Unloaded)
        {
            horrorScreamClip.LoadAudioData();
            return;
        }

        screamAudioSource.PlayOneShot(horrorScreamClip, horrorScreamVolume);
        horrorScreamCooldownTimer = horrorScreamCooldown;
    }

    void TryAssignHorrorScreamClip()
    {
        AudioClip[] loadedClips = Resources.FindObjectsOfTypeAll<AudioClip>();
        for (int i = 0; i < loadedClips.Length; i++)
        {
            AudioClip clip = loadedClips[i];
            if (clip != null && clip.name == "horror_scream")
            {
                horrorScreamClip = clip;
                return;
            }
        }
    }

    bool CanDetectPlayer()
    {
        if (playerTransform == null)
            return false;

        float effectiveDetectionRadius = GetBaseDetectionRadius();
        return CanSeePlayer(effectiveDetectionRadius) || CanHearPlayer(effectiveDetectionRadius);
    }

    float GetBaseDetectionRadius()
    {
        int candlesLit = (GameManager.Instance != null) ? GameManager.Instance.GetCandlesLit() : 0;
        float effectiveDetectionRadius = detectionRadius;

        if (candlesLit >= 3)
        {
            effectiveDetectionRadius = Mathf.Max(effectiveDetectionRadius, detectionRadiusAtThreeCandles);
        }

        return effectiveDetectionRadius;
    }

    bool CanSeePlayer(float baseDetectionRadius)
    {
        Vector3 origin = transform.position + Vector3.up * monsterEyeHeight;
        Vector3 target = playerTransform.position + Vector3.up * playerEyeHeight;
        Vector3 toPlayer = target - origin;
        float distanceToPlayer = toPlayer.magnitude;

        bool lampOn = IsLampOn();
        bool playerMoving = IsPlayerMoving();

        float visionRange = baseDetectionRadius;
        if (lampOn)
        {
            visionRange *= lampDetectionMultiplier;
        }

        if (playerMoving)
        {
            visionRange *= 1f + movingVisionRangeBonus;
        }

        if (distanceToPlayer > visionRange)
            return false;

        float effectiveVisionCone = visionConeAngle;
        if (lampOn)
        {
            effectiveVisionCone += lampVisionConeBonus;
        }

        if (distanceToPlayer > closeVisionDistance)
        {
            float angleToPlayer = Vector3.Angle(transform.forward, toPlayer);
            if (angleToPlayer > effectiveVisionCone * 0.5f)
                return false;
        }

        return HasLineOfSight(origin, target, distanceToPlayer);
    }

    bool CanHearPlayer(float baseDetectionRadius)
    {
        float playerSpeed = GetPlayerHorizontalSpeed();
        if (playerSpeed <= hearingMovementThreshold)
            return false;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        bool sprinting = IsPlayerSprinting(playerSpeed);

        float hearingRadius = sprinting
            ? baseDetectionRadius * sprintHearingMultiplier
            : baseDetectionRadius * walkHearingMultiplier;

        int candlesLit = (GameManager.Instance != null) ? GameManager.Instance.GetCandlesLit() : 0;
        if (candlesLit >= 3)
        {
            hearingRadius += hearingRangeBonusAtThreeCandles;
        }

        return distanceToPlayer <= hearingRadius;
    }

    bool HasLineOfSight(Vector3 origin, Vector3 target, float distanceToPlayer)
    {
        Vector3 direction = (target - origin).normalized;
        RaycastHit[] hits = Physics.RaycastAll(origin, direction, distanceToPlayer, lineOfSightLayers, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0)
        {
            return true;
        }

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            Collider hitCollider = hits[i].collider;
            if (hitCollider == null || IsOwnCollider(hitCollider))
                continue;

            return IsPlayerCollider(hitCollider);
        }

        return true;
    }

    bool IsOwnCollider(Collider collider)
    {
        if (collider == null)
            return false;

        return collider.transform == transform || collider.transform.IsChildOf(transform);
    }

    bool IsPlayerCollider(Collider collider)
    {
        if (collider == null)
            return false;

        if (playerTransform != null && (collider.transform == playerTransform || collider.transform.IsChildOf(playerTransform)))
            return true;

        return collider.GetComponentInParent<CharacterController>() == playerCharacterController;
    }

    float GetPlayerHorizontalSpeed()
    {
        if (playerCharacterController != null)
        {
            Vector3 horizontalVelocity = playerCharacterController.velocity;
            horizontalVelocity.y = 0f;
            return horizontalVelocity.magnitude;
        }

        return 0f;
    }

    bool IsPlayerMoving()
    {
        if (playerInputs != null && playerInputs.move.sqrMagnitude > 0.01f)
            return true;

        return GetPlayerHorizontalSpeed() > hearingMovementThreshold;
    }

    bool IsPlayerSprinting(float playerSpeed)
    {
        if (playerInputs == null)
            return false;

        return playerInputs.sprint && playerSpeed > hearingMovementThreshold;
    }

    bool IsLampOn()
    {
        if (playerLamp == null)
        {
            playerLamp = FindObjectOfType<LampLightController>();
        }

        return playerLamp != null && playerLamp.IsLampOn();
    }

    void RelocateCloserToPlayer()
    {
        if (playerTransform == null)
            return;

        // Get relocation distances based on candle count
        float minRadius, maxRadius;
        GetRelocationRadiusForCandleLevel(out minRadius, out maxRadius);

        // Find a position closer to the player using average of min/max
        float relocationDist = (minRadius + maxRadius) / 2f;
        Vector3 directionToPlayer = (playerTransform.position - transform.position).normalized;
        Vector3 targetPos = playerTransform.position - directionToPlayer * relocationDist;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(targetPos, out hit, maxRadius, NavMesh.AllAreas))
        {
            agent.isStopped = false;
            agent.SetDestination(hit.position);
            isWaiting = false; // Cancel any waiting
        }
    }

    void CheckPlayerDistanceAndRelocate()
    {
        if (playerTransform == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        // If player is too far, relocate monster to a random position around the player
        if (distanceToPlayer > maxPlayerDistance)
        {
            RelocateAroundPlayer();
            Debug.Log($"RandomRoam: Player too far ({distanceToPlayer:F1}m), relocating monster around player");
        }
    }

    void RelocateAroundPlayer()
    {
        if (playerTransform == null)
            return;

        // Get relocation distances based on candle count
        float minRadius, maxRadius;
        GetRelocationRadiusForCandleLevel(out minRadius, out maxRadius);

        // Find a random position around the player within the specified radius range
        Vector2 randomDirection = Random.insideUnitCircle;
        if (randomDirection == Vector2.zero)
            randomDirection = Vector2.right; // Fallback if we get zero vector

        randomDirection = randomDirection.normalized;
        float randomRadius = Random.Range(minRadius, maxRadius);
        Vector3 randomOffset = new Vector3(randomDirection.x, 0f, randomDirection.y) * randomRadius;
        Vector3 targetPos = playerTransform.position + randomOffset;

        // Make sure the position is on the NavMesh
        NavMeshHit hit;
        if (NavMesh.SamplePosition(targetPos, out hit, maxRadius, NavMesh.AllAreas))
        {
            // Teleport monster to the new position
            agent.Warp(hit.position);
            transform.position = hit.position;

            // Cancel any current movement and start fresh
            agent.isStopped = false;
            agent.ResetPath();
            isWaiting = false;

            Debug.Log($"RandomRoam: Monster relocated to {hit.position} (distance from player: {Vector3.Distance(hit.position, playerTransform.position):F1}m) [Candles: {GameManager.Instance.GetCandlesLit()}]");
        }
        else
        {
            Debug.LogWarning("RandomRoam: Could not find valid NavMesh position for relocation - trying fallback");

            // Fallback: try to find any valid position near the player
            for (int attempts = 0; attempts < 10; attempts++)
            {
                Vector2 fallbackDirection = Random.insideUnitCircle.normalized;
                float fallbackRadius = Random.Range(minRadius * 0.5f, minRadius); // Use smaller range for fallback
                Vector3 fallbackPos = playerTransform.position + new Vector3(fallbackDirection.x, 0f, fallbackDirection.y) * fallbackRadius;

                if (NavMesh.SamplePosition(fallbackPos, out hit, minRadius, NavMesh.AllAreas))
                {
                    agent.Warp(hit.position);
                    transform.position = hit.position;
                    agent.isStopped = false;
                    agent.ResetPath();
                    isWaiting = false;
                    Debug.Log($"RandomRoam: Monster relocated to fallback position {hit.position}");
                    return;
                }
            }

            Debug.LogError("RandomRoam: Failed to find any valid NavMesh position for relocation!");
        }
    }

    void GetRelocationRadiusForCandleLevel(out float minRadius, out float maxRadius)
    {
        if (GameManager.Instance == null)
        {
            minRadius = relocation2CandlesMinRadius;
            maxRadius = relocation2CandlesMaxRadius;
            return;
        }

        int candlesLit = GameManager.Instance.GetCandlesLit();

        if (candlesLit >= 3)
        {
            // 3+ Candles: Close (relentless hunt)
            minRadius = relocation3CandlesMinRadius;
            maxRadius = relocation3CandlesMaxRadius;
        }
        else if (candlesLit == 2)
        {
            // 2 Candles: Far but not too far
            minRadius = relocation2CandlesMinRadius;
            maxRadius = relocation2CandlesMaxRadius;
        }
        else if (candlesLit == 1)
        {
            // 1 Candle: Far but can be seen
            minRadius = relocation1CandleMinRadius;
            maxRadius = relocation1CandleMaxRadius;
        }
        else
        {
            // 0 Candles: Too far, chill atmosphere
            minRadius = relocation0CandlesMinRadius;
            maxRadius = relocation0CandlesMaxRadius;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, roamRadius);

        // Draw max player distance
        if (playerTransform != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(playerTransform.position, maxPlayerDistance);

            // Draw relocation radii based on candle level
            int candleLevel = (GameManager.Instance != null) ? GameManager.Instance.GetCandlesLit() : 0;
            float minRadius, maxRadius;

            if (candleLevel >= 3)
            {
                Gizmos.color = Color.magenta;
                minRadius = relocation3CandlesMinRadius;
                maxRadius = relocation3CandlesMaxRadius;
            }
            else if (candleLevel == 2)
            {
                Gizmos.color = Color.cyan;
                minRadius = relocation2CandlesMinRadius;
                maxRadius = relocation2CandlesMaxRadius;
            }
            else if (candleLevel == 1)
            {
                Gizmos.color = new Color(0.5f, 0.5f, 1f); // Light blue
                minRadius = relocation1CandleMinRadius;
                maxRadius = relocation1CandleMaxRadius;
            }
            else
            {
                Gizmos.color = new Color(0f, 1f, 0f, 0.5f); // Green
                minRadius = relocation0CandlesMinRadius;
                maxRadius = relocation0CandlesMaxRadius;
            }

            // Draw min and max relocation spheres
            Gizmos.DrawWireSphere(playerTransform.position, minRadius);
            Gizmos.DrawWireSphere(playerTransform.position, maxRadius);

            // Draw acceleration distance (jump scare zone)
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(playerTransform.position, accelerationDistance);
        }
    }
}
