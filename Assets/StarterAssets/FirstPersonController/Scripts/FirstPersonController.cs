using UnityEngine;
using System;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
	[RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
	[RequireComponent(typeof(PlayerInput))]
#endif
	public class FirstPersonController : MonoBehaviour
	{
		[Header("Player")]
		[Tooltip("Move speed of the character in m/s")]
		public float MoveSpeed = 4.0f;
		[Tooltip("Sprint speed of the character in m/s")]
		public float SprintSpeed = 6.0f;
		[Tooltip("Rotation speed of the character")]
		public float RotationSpeed = 1.0f;
		[Tooltip("Acceleration and deceleration")]
		public float SpeedChangeRate = 10.0f;

		[Space(10)]
		[Tooltip("The height the player can jump")]
		public float JumpHeight = 1.2f;
		[Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
		public float Gravity = -15.0f;

		[Space(10)]
		[Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
		public float JumpTimeout = 0.1f;
		[Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
		public float FallTimeout = 0.15f;

		[Header("Player Grounded")]
		[Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
		public bool Grounded = true;
		[Tooltip("Useful for rough ground")]
		public float GroundedOffset = -0.14f;
		[Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
		public float GroundedRadius = 0.5f;
		[Tooltip("What layers the character uses as ground")]
		public LayerMask GroundLayers;

		[Header("Footsteps")]
		[Tooltip("Default footstep sound played while the player is walking or sprinting")]
		public AudioClip FootstepClip;
		[Tooltip("Grass footstep sounds used when the player is standing on grass")]
		public AudioClip[] GrassFootstepClips;
		[Tooltip("Volume for the footstep sound")]
		[Range(0f, 1f)] public float FootstepVolume = 0.35f;
		[Tooltip("Time between footsteps while walking")]
		public float WalkFootstepInterval = 0.55f;
		[Tooltip("Time between footsteps while sprinting")]
		public float SprintFootstepInterval = 0.38f;
		[Tooltip("How far down to probe to detect the current footstep surface")]
		public float FootstepSurfaceProbeDistance = 2.2f;

		[Header("Cinemachine")]
		[Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
		public GameObject CinemachineCameraTarget;
		[Tooltip("How far in degrees can you move the camera up")]
		public float TopClamp = 90.0f;
		[Tooltip("How far in degrees can you move the camera down")]
		public float BottomClamp = -90.0f;

		// cinemachine
		private float _cinemachineTargetPitch;

		// player
		private float _speed;
		private float _rotationVelocity;
		private float _verticalVelocity;
		private float _terminalVelocity = 53.0f;

		// timeout deltatime
		private float _jumpTimeoutDelta;
		private float _fallTimeoutDelta;

	
#if ENABLE_INPUT_SYSTEM
		private PlayerInput _playerInput;
#endif
		private CharacterController _controller;
		private StarterAssetsInputs _input;
		private GameObject _mainCamera;
		private AudioSource _footstepAudioSource;
		private float _footstepDistanceAccumulator;
		private Vector3 _lastFootstepPosition;
		private int _lastGrassFootstepIndex = -1;

		private const float _threshold = 0.01f;

		private bool IsCurrentDeviceMouse
		{
			get
			{
				#if ENABLE_INPUT_SYSTEM
				return _playerInput.currentControlScheme == "KeyboardMouse";
				#else
				return false;
				#endif
			}
		}

		private void Awake()
		{
			// get a reference to our main camera
			if (_mainCamera == null)
			{
				_mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
			}
		}

		private void Start()
		{
			_controller = GetComponent<CharacterController>();
			_input = GetComponent<StarterAssetsInputs>();
			_footstepAudioSource = GetComponent<AudioSource>();
			if (_footstepAudioSource == null)
			{
				_footstepAudioSource = gameObject.AddComponent<AudioSource>();
			}

			_footstepAudioSource.playOnAwake = false;
			_footstepAudioSource.loop = false;
			_footstepAudioSource.spatialBlend = 0f;
			_footstepAudioSource.minDistance = 1f;
			_footstepAudioSource.maxDistance = 15f;
			_footstepAudioSource.volume = FootstepVolume;

			if (FootstepClip == null)
			{
				TryAssignFootstepClip();
			}

			if (GrassFootstepClips == null || GrassFootstepClips.Length == 0)
			{
				TryAssignGrassFootstepClips();
			}

			if (FootstepClip != null && FootstepClip.loadState == AudioDataLoadState.Unloaded)
			{
				FootstepClip.LoadAudioData();
			}

			if (GrassFootstepClips != null)
			{
				for (int i = 0; i < GrassFootstepClips.Length; i++)
				{
					if (GrassFootstepClips[i] != null && GrassFootstepClips[i].loadState == AudioDataLoadState.Unloaded)
					{
						GrassFootstepClips[i].LoadAudioData();
					}
				}
			}

			if (FootstepClip == null && !HasGrassFootstepClips())
			{
				Debug.LogWarning("FirstPersonController: No footstep clip assigned or found. Footsteps will be silent.");
			}

			_lastFootstepPosition = transform.position;
#if ENABLE_INPUT_SYSTEM
			_playerInput = GetComponent<PlayerInput>();
#else
			Debug.LogError( "Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

			// reset our timeouts on start
			_jumpTimeoutDelta = JumpTimeout;
			_fallTimeoutDelta = FallTimeout;
		}

		private void Update()
		{
			if (ReadableDocumentUI.IsDocumentOpen)
			{
				_input.ClearInputs();
				_footstepDistanceAccumulator = 0f;
				_lastFootstepPosition = transform.position;
				if (_footstepAudioSource != null && _footstepAudioSource.isPlaying)
				{
					_footstepAudioSource.Stop();
				}
				return;
			}

			JumpAndGravity();
			GroundedCheck();
			Move();
			UpdateFootsteps();
		}

		private void LateUpdate()
		{
			if (ReadableDocumentUI.IsDocumentOpen)
			{
				return;
			}

			CameraRotation();
		}

		private void GroundedCheck()
		{
			// set sphere position, with offset
			Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
			Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);
		}

		private void CameraRotation()
		{
			// if there is an input
			if (_input.look.sqrMagnitude >= _threshold)
			{
				//Don't multiply mouse input by Time.deltaTime
				float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;
				
				_cinemachineTargetPitch += _input.look.y * RotationSpeed * deltaTimeMultiplier;
				_rotationVelocity = _input.look.x * RotationSpeed * deltaTimeMultiplier;

				// clamp our pitch rotation
				_cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

				// Update Cinemachine camera target pitch
				CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_cinemachineTargetPitch, 0.0f, 0.0f);

				// rotate the player left and right
				transform.Rotate(Vector3.up * _rotationVelocity);
			}
		}

		private void Move()
		{
			// set target speed based on move speed, sprint speed and if sprint is pressed
			float targetSpeed = _input.sprint ? SprintSpeed : MoveSpeed;

			// a simplistic acceleration and deceleration designed to be easy to remove, replace, or iterate upon

			// note: Vector2's == operator uses approximation so is not floating point error prone, and is cheaper than magnitude
			// if there is no input, set the target speed to 0
			if (_input.move == Vector2.zero) targetSpeed = 0.0f;

			// a reference to the players current horizontal velocity
			float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;

			float speedOffset = 0.1f;
			float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

			// accelerate or decelerate to target speed
			if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
			{
				// creates curved result rather than a linear one giving a more organic speed change
				// note T in Lerp is clamped, so we don't need to clamp our speed
				_speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate);

				// round speed to 3 decimal places
				_speed = Mathf.Round(_speed * 1000f) / 1000f;
			}
			else
			{
				_speed = targetSpeed;
			}

			// normalise input direction
			Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

			// note: Vector2's != operator uses approximation so is not floating point error prone, and is cheaper than magnitude
			// if there is a move input rotate player when the player is moving
			if (_input.move != Vector2.zero)
			{
				// move
				inputDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
			}

			// move the player
			_controller.Move(inputDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);
		}

		private void UpdateFootsteps()
		{
			if (_controller == null || _footstepAudioSource == null)
			{
				_lastFootstepPosition = transform.position;
				return;
			}

			Vector3 currentPosition = transform.position;
			Vector3 horizontalDelta = currentPosition - _lastFootstepPosition;
			horizontalDelta.y = 0f;
			_lastFootstepPosition = currentPosition;

			float horizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
			bool isGroundedForFootsteps = Grounded || _controller.isGrounded;
			bool hasMoveInput = _input.move.sqrMagnitude > 0.01f;
			bool isMovingOnGround = isGroundedForFootsteps && hasMoveInput && horizontalSpeed > 0.05f;

			if (!isMovingOnGround || horizontalDelta.sqrMagnitude <= 0.000001f)
			{
				_footstepDistanceAccumulator = 0f;
				if (_footstepAudioSource.isPlaying)
				{
					_footstepAudioSource.Stop();
				}
				return;
			}

			bool useSprintFootsteps = _input.sprint && horizontalSpeed > MoveSpeed * 1.05f;
			float walkStepDistance = Mathf.Max(0.1f, MoveSpeed * Mathf.Max(0.1f, WalkFootstepInterval));
			float sprintStepDistance = Mathf.Max(0.1f, SprintSpeed * Mathf.Max(0.1f, SprintFootstepInterval));
			float speedLerp = Mathf.InverseLerp(MoveSpeed, Mathf.Max(MoveSpeed + 0.01f, SprintSpeed), horizontalSpeed);
			float stepDistance = useSprintFootsteps
				? sprintStepDistance
				: Mathf.Lerp(walkStepDistance, sprintStepDistance, speedLerp);

			_footstepDistanceAccumulator += horizontalDelta.magnitude;

			if (_footstepDistanceAccumulator < stepDistance)
			{
				return;
			}

			AudioClip clipToPlay = GetCurrentFootstepClip();
			if (clipToPlay == null)
			{
				return;
			}

			if (clipToPlay.loadState == AudioDataLoadState.Unloaded)
			{
				clipToPlay.LoadAudioData();
				return;
			}

			_footstepAudioSource.pitch = useSprintFootsteps
				? UnityEngine.Random.Range(1.0f, 1.08f)
				: UnityEngine.Random.Range(0.92f, 1.0f);
			_footstepAudioSource.volume = FootstepVolume;
			_footstepAudioSource.PlayOneShot(clipToPlay, FootstepVolume);
			_footstepDistanceAccumulator = Mathf.Repeat(_footstepDistanceAccumulator, stepDistance);
		}

		private AudioClip GetCurrentFootstepClip()
		{
			if (IsStandingOnGrassSurface() && HasGrassFootstepClips())
			{
				return GetRandomGrassFootstepClip();
			}

			return FootstepClip;
		}

		private bool HasGrassFootstepClips()
		{
			if (GrassFootstepClips == null || GrassFootstepClips.Length == 0)
			{
				return false;
			}

			for (int i = 0; i < GrassFootstepClips.Length; i++)
			{
				if (GrassFootstepClips[i] != null)
				{
					return true;
				}
			}

			return false;
		}

		private AudioClip GetRandomGrassFootstepClip()
		{
			if (!HasGrassFootstepClips())
			{
				return null;
			}

			List<AudioClip> validClips = new List<AudioClip>();
			List<int> validIndices = new List<int>();

			for (int i = 0; i < GrassFootstepClips.Length; i++)
			{
				if (GrassFootstepClips[i] != null)
				{
					validClips.Add(GrassFootstepClips[i]);
					validIndices.Add(i);
				}
			}

			if (validClips.Count == 0)
			{
				return null;
			}

			if (validClips.Count == 1)
			{
				_lastGrassFootstepIndex = validIndices[0];
				return validClips[0];
			}

			int selection = UnityEngine.Random.Range(0, validClips.Count);
			while (validIndices[selection] == _lastGrassFootstepIndex)
			{
				selection = UnityEngine.Random.Range(0, validClips.Count);
			}

			_lastGrassFootstepIndex = validIndices[selection];
			return validClips[selection];
		}

		private bool IsStandingOnGrassSurface()
		{
			Vector3 origin = transform.position + Vector3.up * 0.25f;
			float rayDistance = Mathf.Max(1f, FootstepSurfaceProbeDistance);
			int surfaceMask = GroundLayers.value != 0 ? GroundLayers.value : Physics.DefaultRaycastLayers;
			RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, rayDistance, surfaceMask, QueryTriggerInteraction.Ignore);
			if (hits == null || hits.Length == 0)
			{
				return false;
			}

			Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

			for (int i = 0; i < hits.Length; i++)
			{
				RaycastHit hit = hits[i];
				if (hit.collider == null)
				{
					continue;
				}

				if (IsGrassNamedObject(hit.collider.gameObject.name))
				{
					return true;
				}

				string layerName = LayerMask.LayerToName(hit.collider.gameObject.layer);
				if (IsGrassNamedObject(layerName))
				{
					return true;
				}

				PhysicsMaterial physicsMaterial = hit.collider.sharedMaterial;
				if (physicsMaterial != null && IsGrassNamedObject(physicsMaterial.name))
				{
					return true;
				}

				Renderer hitRenderer = hit.collider.GetComponent<Renderer>() ?? hit.collider.GetComponentInParent<Renderer>();
				if (hitRenderer != null)
				{
					Material[] sharedMaterials = hitRenderer.sharedMaterials;
					for (int materialIndex = 0; materialIndex < sharedMaterials.Length; materialIndex++)
					{
						Material material = sharedMaterials[materialIndex];
						if (material == null)
						{
							continue;
						}

						if (IsGrassNamedObject(material.name))
						{
							return true;
						}

						Texture mainTexture = material.mainTexture;
						if (mainTexture != null && IsGrassNamedObject(mainTexture.name))
						{
							return true;
						}
					}
				}

				Terrain terrain = hit.collider.GetComponent<Terrain>() ??
					hit.collider.GetComponentInParent<Terrain>();
				if (terrain == null && hit.collider is TerrainCollider)
				{
					terrain = Terrain.activeTerrain;
				}
				if (terrain != null)
				{
					if (IsGrassTerrainLayer(terrain, hit.point))
					{
						return true;
					}

					if (TerrainHasAnyGrassLayer(terrain.terrainData))
					{
						return true;
					}
				}
			}

			return false;
		}

		private bool IsGrassTerrainLayer(Terrain terrain, Vector3 worldPosition)
		{
			if (terrain == null || terrain.terrainData == null)
			{
				return false;
			}

			TerrainData terrainData = terrain.terrainData;
			if (terrainData.alphamapWidth <= 0 || terrainData.alphamapHeight <= 0)
			{
				return false;
			}

			Vector3 terrainLocal = worldPosition - terrain.transform.position;
			int mapX = Mathf.Clamp((int)((terrainLocal.x / terrainData.size.x) * terrainData.alphamapWidth), 0, terrainData.alphamapWidth - 1);
			int mapZ = Mathf.Clamp((int)((terrainLocal.z / terrainData.size.z) * terrainData.alphamapHeight), 0, terrainData.alphamapHeight - 1);

			float[,,] splat = terrainData.GetAlphamaps(mapX, mapZ, 1, 1);
			int dominantLayerIndex = -1;
			float dominantWeight = -1f;

			for (int i = 0; i < splat.GetLength(2); i++)
			{
				float weight = splat[0, 0, i];
				if (weight > dominantWeight)
				{
					dominantWeight = weight;
					dominantLayerIndex = i;
				}
			}

			if (dominantLayerIndex < 0 || dominantLayerIndex >= terrainData.terrainLayers.Length)
			{
				return false;
			}

			TerrainLayer terrainLayer = terrainData.terrainLayers[dominantLayerIndex];
			return IsGrassTerrainLayer(terrainLayer);
		}

		private bool IsGrassTerrainLayer(TerrainLayer terrainLayer)
		{
			if (terrainLayer == null)
			{
				return false;
			}

			if (IsGrassNamedObject(terrainLayer.name))
			{
				return true;
			}

			if (terrainLayer.diffuseTexture != null && IsGrassNamedObject(terrainLayer.diffuseTexture.name))
			{
				return true;
			}

			if (terrainLayer.normalMapTexture != null && IsGrassNamedObject(terrainLayer.normalMapTexture.name))
			{
				return true;
			}

			if (terrainLayer.maskMapTexture != null && IsGrassNamedObject(terrainLayer.maskMapTexture.name))
			{
				return true;
			}

			return false;
		}

		private bool TerrainHasAnyGrassLayer(TerrainData terrainData)
		{
			if (terrainData == null || terrainData.terrainLayers == null)
			{
				return false;
			}

			for (int i = 0; i < terrainData.terrainLayers.Length; i++)
			{
				if (IsGrassTerrainLayer(terrainData.terrainLayers[i]))
				{
					return true;
				}
			}

			return false;
		}

		private bool IsGrassNamedObject(string value)
		{
			return !string.IsNullOrWhiteSpace(value) &&
				value.IndexOf("grass", StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private void TryAssignFootstepClip()
		{
			AudioClip[] loadedClips = Resources.FindObjectsOfTypeAll<AudioClip>();
			AudioClip fallbackClip = null;
			for (int i = 0; i < loadedClips.Length; i++)
			{
				AudioClip clip = loadedClips[i];
				if (clip == null)
				{
					continue;
				}

				if (clip.name == "footsteps_sound_trimmed")
				{
					FootstepClip = clip;
					return;
				}

				if (fallbackClip == null && clip.name == "Footsteps Sound Effect")
				{
					fallbackClip = clip;
				}
			}

			FootstepClip = fallbackClip;
		}

		private void TryAssignGrassFootstepClips()
		{
			AudioClip[] loadedClips = Resources.FindObjectsOfTypeAll<AudioClip>();
			List<AudioClip> grassClips = new List<AudioClip>(7);

			for (int i = 1; i <= 7; i++)
			{
				string clipName = $"Foostep_Grass_{i:00}";
				for (int clipIndex = 0; clipIndex < loadedClips.Length; clipIndex++)
				{
					AudioClip clip = loadedClips[clipIndex];
					if (clip != null && string.Equals(clip.name, clipName, StringComparison.OrdinalIgnoreCase))
					{
						grassClips.Add(clip);
						break;
					}
				}
			}

			GrassFootstepClips = grassClips.ToArray();
		}

		private void JumpAndGravity()
		{
			if (Grounded)
			{
				// reset the fall timeout timer
				_fallTimeoutDelta = FallTimeout;

				// stop our velocity dropping infinitely when grounded
				if (_verticalVelocity < 0.0f)
				{
					_verticalVelocity = -2f;
				}

				// Jump
				if (_input.jump && _jumpTimeoutDelta <= 0.0f)
				{
					// the square root of H * -2 * G = how much velocity needed to reach desired height
					_verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
				}

				// jump timeout
				if (_jumpTimeoutDelta >= 0.0f)
				{
					_jumpTimeoutDelta -= Time.deltaTime;
				}
			}
			else
			{
				// reset the jump timeout timer
				_jumpTimeoutDelta = JumpTimeout;

				// fall timeout
				if (_fallTimeoutDelta >= 0.0f)
				{
					_fallTimeoutDelta -= Time.deltaTime;
				}

				// if we are not grounded, do not jump
				_input.jump = false;
			}

			// apply gravity over time if under terminal (multiply by delta time twice to linearly speed up over time)
			if (_verticalVelocity < _terminalVelocity)
			{
				_verticalVelocity += Gravity * Time.deltaTime;
			}
		}

		private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
		{
			if (lfAngle < -360f) lfAngle += 360f;
			if (lfAngle > 360f) lfAngle -= 360f;
			return Mathf.Clamp(lfAngle, lfMin, lfMax);
		}

		private void OnDrawGizmosSelected()
		{
			Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
			Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

			if (Grounded) Gizmos.color = transparentGreen;
			else Gizmos.color = transparentRed;

			// when selected, draw a gizmo in the position of, and matching radius of, the grounded collider
			Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
		}
	}
}
