using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
    [RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
    [RequireComponent(typeof(PlayerInput))]
#endif
    public class ThirdPersonController : MonoBehaviour
    {
        [Header("Player")]
        public float MoveSpeed = 2.0f;
        public float SprintSpeed = 5.335f;
        [Range(0.0f, 0.3f)] public float RotationSmoothTime = 0.12f;
        public float SpeedChangeRate = 10.0f;
        public AudioClip LandingAudioClip;
        public AudioClip[] FootstepAudioClips;
        [Range(0, 1)] public float FootstepAudioVolume = 0.5f;

        [Space(10)]
        public float JumpHeight = 1.2f;
        public float Gravity = -15.0f;

        [Space(10)]
        public float JumpTimeout = 0.50f;
        public float FallTimeout = 0.15f;

        [Header("Player Grounded")]
        public bool Grounded = true;
        public float GroundedOffset = -0.14f;
        public float GroundedRadius = 0.28f;
        public LayerMask GroundLayers;

        [Header("Cinemachine")]
        public GameObject CinemachineCameraTarget;
        public float TopClamp = 70.0f;
        public float BottomClamp = -30.0f;
        public float CameraAngleOverride = 0.0f;
        public bool LockCameraPosition = false;

        [Header("Sword Animations & Audio")]
        public KeyCode RaiseSwordKey = KeyCode.Alpha1;
        public KeyCode lightSwordAttack = KeyCode.Alpha2;
        public KeyCode heavySwordAttack = KeyCode.Alpha3;
        public AudioClip RaiseSwordAudioClip;
        public AudioClip LightSwingAudioClip;
        public AudioClip HeavySwingAudioClip;
        [Range(0f, 1f)] public float SwordAudioVolume = 0.7f;

        [Header("Ragdoll")]
        public KeyCode RagdollKey = KeyCode.Q;
        public Transform RagdollPelvis;
        public Vector3 RagdollCameraOffset = new Vector3(0.0f, 1.5f, 0.0f);

        private Vector3 _defaultCameraTargetLocalPos;
        private float _cinemachineTargetYaw;
        private float _cinemachineTargetPitch;
        private float _speed;
        private float _animationBlend;
        private float _targetRotation;
        private float _rotationVelocity;
        private float _verticalVelocity;
        private readonly float _terminalVelocity = 53.0f;
        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;

        private int _animIDSpeed;
        private int _animIDGrounded;
        private int _animIDJump;
        private int _animIDFreeFall;
        private int _animIDMotionSpeed;
        private int _animIDRaiseSword;
        private int _animIDIsRaisingSword;
        private int _animIDLightSwingSword;
        private int _animIDHeavySwingSword;

        private bool _isRagdoll;
        private Rigidbody[] _ragdollBodies;
        private Collider[] _ragdollColliders;
        private Animator[] _animators;

#if ENABLE_INPUT_SYSTEM
        private PlayerInput _playerInput;
#endif
        private Animator _animator;
        private CharacterController _controller;
        private StarterAssetsInputs _input;
        private GameObject _mainCamera;
        private bool _hasAnimator;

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
            if (_mainCamera == null) _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");

            _animator = GetComponentInChildren<Animator>();
            _hasAnimator = _animator != null;
            _animators = GetComponentsInChildren<Animator>(true);
            _ragdollBodies = GetComponentsInChildren<Rigidbody>(true);
            _ragdollColliders = GetComponentsInChildren<Collider>(true);

            SetRagdollActive(false);
        }

        private void Start()
        {
            _cinemachineTargetYaw = CinemachineCameraTarget.transform.rotation.eulerAngles.y;
            _defaultCameraTargetLocalPos = new Vector3(0.0f, 1.5f, 0.0f);
            CinemachineCameraTarget.transform.localPosition = _defaultCameraTargetLocalPos;

            _controller = GetComponent<CharacterController>();
            _input = GetComponent<StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM
            _playerInput = GetComponent<PlayerInput>();
#endif
            AssignAnimationIDs();
            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;
        }

        private void Update()
        {
            newInputsMethod();
            if (_isRagdoll) return;

            JumpAndGravity();
            GroundedCheck();
            Move();
        }

        private void LateUpdate()
        {
            if (_isRagdoll && RagdollPelvis != null)
            {
                CinemachineCameraTarget.transform.position = RagdollPelvis.position + RagdollCameraOffset;
            }
            CameraRotation();
        }

        private void AssignAnimationIDs()
        {
            _animIDSpeed = Animator.StringToHash("Speed");
            _animIDGrounded = Animator.StringToHash("Grounded");
            _animIDJump = Animator.StringToHash("Jump");
            _animIDFreeFall = Animator.StringToHash("FreeFall");
            _animIDMotionSpeed = Animator.StringToHash("MotionSpeed");

            _animIDRaiseSword = Animator.StringToHash("RaiseSword");
            _animIDIsRaisingSword = Animator.StringToHash("IsRaisingSword");
            _animIDLightSwingSword = Animator.StringToHash("LightSwingSword");
            _animIDHeavySwingSword = Animator.StringToHash("HeavySwingSword");
        }

        public void TriggerRaiseSword()
        {
            if (!_isRagdoll && _hasAnimator) _animator.SetTrigger(_animIDRaiseSword);
        }

        public void SetRaisingSword(bool isRaising)
        {
            if (_hasAnimator) _animator.SetBool(_animIDIsRaisingSword, !_isRagdoll && isRaising);
        }

        public void TriggerLightSwingSword()
        {
            if (!_isRagdoll && _hasAnimator) _animator.SetTrigger(_animIDLightSwingSword);
        }

        public void TriggerHeavySwingSword()
        {
            if (!_isRagdoll && _hasAnimator) _animator.SetTrigger(_animIDHeavySwingSword);
        }

        private void newInputsMethod()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null && keyboard.qKey.wasPressedThisFrame)
                SetRagdollActive(!_isRagdoll);

            if (_isRagdoll || !_hasAnimator) return;

            if (keyboard != null && keyboard.digit1Key.wasPressedThisFrame)
                TriggerRaiseSword();

            bool lightPressed = (keyboard != null && keyboard.digit2Key.wasPressedThisFrame) ||
                                (mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (lightPressed) TriggerLightSwingSword();

            bool heavyPressed = (keyboard != null && keyboard.digit3Key.wasPressedThisFrame) ||
                                (mouse != null && mouse.rightButton.wasPressedThisFrame);
            if (heavyPressed) TriggerHeavySwingSword();
#else
            if (Input.GetKeyDown(RagdollKey))
                SetRagdollActive(!_isRagdoll);

            if (_isRagdoll || !_hasAnimator) return;

            if (Input.GetKeyDown(RaiseSwordKey)) TriggerRaiseSword();
            if (Input.GetKeyDown(lightSwordAttack) || Input.GetMouseButtonDown(0)) TriggerLightSwingSword();
            if (Input.GetKeyDown(heavySwordAttack) || Input.GetMouseButtonDown(1)) TriggerHeavySwingSword();
#endif
        }

        public void SetRagdollActive(bool active)
        {
            _isRagdoll = active;
            if (active) SetRaisingSword(false);

            Vector3 carryVelocity = (_controller != null && _controller.enabled) ? _controller.velocity : Vector3.zero;

            if (!active && RagdollPelvis != null)
            {
                Vector3 standPos = RagdollPelvis.position;
                if (Physics.Raycast(standPos + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2.0f, GroundLayers, QueryTriggerInteraction.Ignore))
                {
                    standPos.y = hit.point.y;
                }

                transform.position = standPos;
                CinemachineCameraTarget.transform.localPosition = _defaultCameraTargetLocalPos;
            }

            foreach (Animator anim in _animators)
                if (anim != null) anim.enabled = !active;

            if (_controller != null) _controller.enabled = !active;

            foreach (Rigidbody rb in _ragdollBodies)
            {
                if (rb == null || rb.gameObject == gameObject) continue;
                rb.isKinematic = !active;
                rb.useGravity = true;
                rb.detectCollisions = active;
                if (active)
                {
                    rb.linearVelocity = carryVelocity;
                    rb.angularVelocity = Vector3.zero;
                    rb.WakeUp();
                }
            }

            foreach (Collider col in _ragdollColliders)
            {
                if (col == null) continue;
                col.enabled = (col.gameObject == gameObject) ? (col == _controller && !active) : active;
            }
        }

        private void GroundedCheck()
        {
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);
            if (_hasAnimator) _animator.SetBool(_animIDGrounded, Grounded);
        }

        private void CameraRotation()
        {
            if (_input.look.sqrMagnitude >= 0.01f && !LockCameraPosition)
            {
                float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;
                _cinemachineTargetYaw += _input.look.x * deltaTimeMultiplier;
                _cinemachineTargetPitch += _input.look.y * deltaTimeMultiplier;
            }

            _cinemachineTargetYaw = ClampAngle(_cinemachineTargetYaw, float.MinValue, float.MaxValue);
            _cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);
            CinemachineCameraTarget.transform.rotation = Quaternion.Euler(_cinemachineTargetPitch + CameraAngleOverride, _cinemachineTargetYaw, 0.0f);
        }

        private void Move()
        {
            float targetSpeed = _input.move == Vector2.zero ? 0.0f : (_input.sprint ? SprintSpeed : MoveSpeed);
            float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;
            float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

            if (Mathf.Abs(currentHorizontalSpeed - targetSpeed) > 0.1f)
            {
                _speed = Mathf.Round(Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate) * 1000f) / 1000f;
            }
            else
            {
                _speed = targetSpeed;
            }

            _animationBlend = Mathf.Lerp(_animationBlend, targetSpeed, Time.deltaTime * SpeedChangeRate);
            if (_animationBlend < 0.01f) _animationBlend = 0f;

            if (_input.move != Vector2.zero)
            {
                Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;
                _targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg + _mainCamera.transform.eulerAngles.y;
                float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, _targetRotation, ref _rotationVelocity, RotationSmoothTime);
                transform.rotation = Quaternion.Euler(0.0f, rotation, 0.0f);
            }

            Vector3 targetDirection = Quaternion.Euler(0.0f, _targetRotation, 0.0f) * Vector3.forward;
            if (_controller != null && _controller.enabled)
            {
                _controller.Move(targetDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);
            }

            if (_hasAnimator)
            {
                _animator.SetFloat(_animIDSpeed, _animationBlend);
                _animator.SetFloat(_animIDMotionSpeed, inputMagnitude);
            }
        }

        private void JumpAndGravity()
        {
            if (Grounded)
            {
                _fallTimeoutDelta = FallTimeout;
                if (_hasAnimator)
                {
                    _animator.SetBool(_animIDJump, false);
                    _animator.SetBool(_animIDFreeFall, false);
                }

                if (_verticalVelocity < 0.0f) _verticalVelocity = -2f;

                if (_input.jump && _jumpTimeoutDelta <= 0.0f)
                {
                    _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                    if (_hasAnimator) _animator.SetBool(_animIDJump, true);
                }

                if (_jumpTimeoutDelta >= 0.0f) _jumpTimeoutDelta -= Time.deltaTime;
            }
            else
            {
                _jumpTimeoutDelta = JumpTimeout;
                if (_fallTimeoutDelta >= 0.0f) _fallTimeoutDelta -= Time.deltaTime;
                else if (_hasAnimator) _animator.SetBool(_animIDFreeFall, true);
                _input.jump = false;
            }

            if (_verticalVelocity < _terminalVelocity) _verticalVelocity += Gravity * Time.deltaTime;
        }

        private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Grounded ? new Color(0.0f, 1.0f, 0.0f, 0.35f) : new Color(1.0f, 0.0f, 0.0f, 0.35f);
            Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
        }

        private void PlaySwordClip(AudioClip clip, AnimationEvent animationEvent)
        {
            if (clip != null && animationEvent.animatorClipInfo.weight > 0.1f)
            {
                AudioSource.PlayClipAtPoint(clip, transform.position, SwordAudioVolume);
            }
        }

        private void OnRaiseSword(AnimationEvent animationEvent) => PlaySwordClip(RaiseSwordAudioClip, animationEvent);
        private void OnLightSwing(AnimationEvent animationEvent) => PlaySwordClip(LightSwingAudioClip, animationEvent);
        private void OnHeavySwing(AnimationEvent animationEvent) => PlaySwordClip(HeavySwingAudioClip, animationEvent);

        private void OnFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f && FootstepAudioClips.Length > 0)
            {
                int index = Random.Range(0, FootstepAudioClips.Length);
                AudioSource.PlayClipAtPoint(FootstepAudioClips[index], transform.TransformPoint(_controller.center), FootstepAudioVolume);
            }
        }

        private void OnLand(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                AudioSource.PlayClipAtPoint(LandingAudioClip, transform.TransformPoint(_controller.center), FootstepAudioVolume);
            }
        }
    }
}