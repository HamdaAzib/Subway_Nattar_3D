using UnityEngine;
using UnityEngine.InputSystem;

namespace SubwayRunner
{
    /// <summary>
    /// 3-lane Subway Runner player controller with Animator integration,
    /// jump buffering, coyote time, fast-drop rolling, swipe & keyboard controls,
    /// and fair Jump / Roll / Train collision detection.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Lane Settings")]
        [SerializeField] private float laneDistance = 2.6f;
        [SerializeField] private float laneSwitchSpeed = 14f;
        [SerializeField] private float maxTiltAngle = 14f;

        [Header("Forward Speed")]
        [SerializeField] private float startSpeed = 12f;
        [SerializeField] private float maxSpeed = 28f;
        [SerializeField] private float speedIncreasePerSecond = 0.22f;

        [Header("Jump & Roll")]
        [SerializeField] private float jumpForce = 12.8f;
        [SerializeField] private float gravity = 33f;
        [SerializeField] private float fastDropGravity = 68f;
        [SerializeField] private float rollDuration = 0.68f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.14f;

        [Header("Collider Dimensions")]
        [SerializeField] private float standHeight = 1.9f;
        [SerializeField] private Vector3 standCenter = new Vector3(0f, 0.95f, 0f);
        [SerializeField] private float rollHeight = 0.85f;
        [SerializeField] private Vector3 rollCenter = new Vector3(0f, 0.425f, 0f);

        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private ParticleSystem runDustParticles;

        // Animator parameter hashes
        private static readonly int HashIsRunning = Animator.StringToHash("IsRunning");
        private static readonly int HashIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int HashJump = Animator.StringToHash("Jump");
        private static readonly int HashRoll = Animator.StringToHash("Roll");
        private static readonly int HashHit = Animator.StringToHash("Hit");
        private static readonly int HashSpeedMult = Animator.StringToHash("SpeedMultiplier");

        private CharacterController controller;
        private int currentLane = 1;      // 0 = left, 1 = center, 2 = right
        private int previousLane = 1;
        private float currentSpeed;
        private float verticalVelocity;
        private bool isRolling;
        private float rollTimer;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private bool isAlive = true;
        private bool isRunning;
        private float currentTilt;
        private float lastLaneBumpTime = -10f;

        // Swipe detection
        private Vector2 pointerStart;
        private bool pointerTracking;
        private const float SwipeThresholdPixels = 45f;

        public float CurrentSpeed => currentSpeed;
        public int CurrentLane => currentLane;
        public bool IsRolling => isRolling;
        public bool IsAlive => isAlive;
        public float LaneDistance => laneDistance;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (visualRoot == null && animator != null)
                visualRoot = animator.transform;

            SetStandingCollider();
        }

        public void BeginRun()
        {
            isAlive = true;
            isRunning = true;
            currentLane = 1;
            previousLane = 1;
            currentSpeed = startSpeed;
            verticalVelocity = 0f;
            isRolling = false;
            rollTimer = 0f;
            jumpBufferTimer = 0f;
            coyoteTimer = coyoteTime;
            SetStandingCollider();

            if (animator != null)
            {
                animator.ResetTrigger(HashHit);
                animator.ResetTrigger(HashJump);
                animator.ResetTrigger(HashRoll);
                animator.SetBool(HashIsRunning, true);
                animator.SetBool(HashIsGrounded, true);
                animator.SetFloat(HashSpeedMult, 1f);
            }

            if (runDustParticles != null)
                runDustParticles.Play();
        }

        public void SetPaused(bool paused)
        {
            if (animator != null)
                animator.speed = paused ? 0f : 1f;
            if (runDustParticles != null)
            {
                if (paused) runDustParticles.Pause();
                else if (isAlive && isRunning && controller.isGrounded) runDustParticles.Play();
            }
            if (PoliceChaser.Instance != null)
                PoliceChaser.Instance.SetPaused(paused);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                return;

            if (!isAlive || !isRunning)
            {
                if (runDustParticles != null && runDustParticles.isPlaying)
                    runDustParticles.Stop();
                return;
            }

            ReadInput();
            UpdateSpeed();
            UpdateTimers();
            MovePlayer();
            UpdateAnimator();
        }

        private void ReadInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                    ChangeLane(-1);
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                    ChangeLane(1);

                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                    RequestJump();

                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame)
                    RequestRoll();
            }

            // Touch swipe (mobile / tablet)
            Touchscreen ts = Touchscreen.current;
            if (ts != null)
            {
                var touch = ts.primaryTouch;
                if (touch.press.wasPressedThisFrame)
                {
                    pointerStart = touch.position.ReadValue();
                    pointerTracking = true;
                }
                else if (pointerTracking && touch.press.wasReleasedThisFrame)
                {
                    EvaluateSwipe(touch.position.ReadValue() - pointerStart);
                    pointerTracking = false;
                }
            }

            // Mouse swipe (for easy desktop testing)
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    pointerStart = mouse.position.ReadValue();
                    pointerTracking = true;
                }
                else if (pointerTracking && mouse.leftButton.wasReleasedThisFrame)
                {
                    EvaluateSwipe(mouse.position.ReadValue() - pointerStart);
                    pointerTracking = false;
                }
            }
        }

        private void EvaluateSwipe(Vector2 delta)
        {
            if (delta.magnitude < SwipeThresholdPixels) return;

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                ChangeLane(delta.x > 0f ? 1 : -1);
            else if (delta.y > 0f)
                RequestJump();
            else
                RequestRoll();
        }

        public void ChangeLane(int delta)
        {
            int target = Mathf.Clamp(currentLane + delta, 0, 2);
            if (target == currentLane) return;

            previousLane = currentLane;
            currentLane = target;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayLaneSwitch();
        }

        public void RequestJump()
        {
            jumpBufferTimer = jumpBufferTime;
        }

        public void RequestRoll()
        {
            if (isRolling && controller.isGrounded)
            {
                rollTimer = rollDuration;
                return;
            }

            if (!controller.isGrounded && verticalVelocity > -18f)
            {
                // Classic Subway Surfers fast-drop straight into a roll
                verticalVelocity = -22f;
            }

            isRolling = true;
            rollTimer = rollDuration;
            SetRollingCollider();

            if (animator != null)
            {
                animator.ResetTrigger(HashJump);
                animator.SetTrigger(HashRoll);
            }

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayRoll();
        }

        private void UpdateSpeed()
        {
            currentSpeed = Mathf.Min(maxSpeed, currentSpeed + speedIncreasePerSecond * Time.deltaTime);
        }

        private void UpdateTimers()
        {
            if (controller.isGrounded)
                coyoteTimer = coyoteTime;
            else
                coyoteTimer -= Time.deltaTime;

            if (jumpBufferTimer > 0f)
                jumpBufferTimer -= Time.deltaTime;

            if (isRolling)
            {
                rollTimer -= Time.deltaTime;
                if (rollTimer <= 0f)
                {
                    isRolling = false;
                    SetStandingCollider();
                }
            }
        }

        private void MovePlayer()
        {
            // Execute buffered jump if grounded (or within coyote time)
            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;

                if (isRolling)
                {
                    isRolling = false;
                    SetStandingCollider();
                }

                verticalVelocity = jumpForce;

                if (animator != null)
                {
                    animator.ResetTrigger(HashRoll);
                    animator.SetTrigger(HashJump);
                }

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayJump();

                if (PoliceChaser.Instance != null)
                    PoliceChaser.Instance.OnPlayerJump();
            }

            // Gravity
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2.2f;
            }
            else
            {
                float g = (isRolling && verticalVelocity < 0f) ? fastDropGravity : gravity;
                verticalVelocity -= g * Time.deltaTime;
            }

            // Target X for active lane
            float targetX = (currentLane - 1) * laneDistance;
            float dx = targetX - transform.position.x;
            float moveX = dx * laneSwitchSpeed;

            // Clamp step so we never overshoot target lane on lag spikes
            float maxStep = Mathf.Abs(dx) / Mathf.Max(Time.deltaTime, 0.0001f);
            moveX = Mathf.Clamp(moveX, -maxStep, maxStep);

            Vector3 velocity = new Vector3(moveX, verticalVelocity, currentSpeed);
            controller.Move(velocity * Time.deltaTime);

            // Subtle banking tilt when shifting lanes
            if (visualRoot != null)
            {
                float desiredTilt = Mathf.Clamp(-dx * 6.5f, -maxTiltAngle, maxTiltAngle);
                currentTilt = Mathf.Lerp(currentTilt, desiredTilt, Time.deltaTime * 14f);
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, currentTilt);
            }

            // Dust particle feedback on ground
            if (runDustParticles != null)
            {
                bool shouldEmit = controller.isGrounded && isRunning && isAlive;
                if (shouldEmit && !runDustParticles.isPlaying) runDustParticles.Play();
                else if (!shouldEmit && runDustParticles.isPlaying) runDustParticles.Stop();
            }
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;
            animator.SetBool(HashIsRunning, isRunning && isAlive);
            animator.SetBool(HashIsGrounded, controller.isGrounded);
            float speedRatio = Mathf.Clamp(currentSpeed / startSpeed, 0.85f, 1.85f);
            animator.SetFloat(HashSpeedMult, speedRatio);
        }

        private void SetStandingCollider()
        {
            controller.height = standHeight;
            controller.center = standCenter;
            controller.radius = 0.34f;
        }

        private void SetRollingCollider()
        {
            controller.height = rollHeight;
            controller.center = rollCenter;
            controller.radius = 0.34f;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!isAlive) return;

            SubwayObstacle obs = hit.collider.GetComponentInParent<SubwayObstacle>();
            if (obs == null) return;

            // Climbing/standing on top of a ramp or train roof is safe!
            if (obs.kind == ObstacleKind.Ramp || hit.normal.y > 0.55f)
                return;

            // Check if player hit the side of a train while switching lanes -> forgiving bump back (and police surge!)
            if (obs.kind == ObstacleKind.Train && Mathf.Abs(hit.normal.x) > 0.6f && hit.normal.z > -0.35f)
            {
                if (Time.time - lastLaneBumpTime > 0.35f)
                {
                    lastLaneBumpTime = Time.time;
                    currentLane = previousLane;
                    if (CameraFollow.Instance != null)
                        CameraFollow.Instance.TriggerShake(0.24f, 0.24f);
                    if (AudioManager.Instance != null)
                        AudioManager.Instance.PlayLaneSwitch();

                    if (PoliceChaser.Instance != null && PoliceChaser.Instance.OnPlayerStumble())
                    {
                        TriggerCrash();
                    }
                }
                return;
            }

            // Rolling cleanly under high barrier: ignore if collider is already shrunk
            if (obs.kind == ObstacleKind.HighBarrier && isRolling)
                return;

            TriggerCrash();
        }

        public void TriggerCrash()
        {
            if (!isAlive) return;

            isAlive = false;
            isRunning = false;
            SetStandingCollider();

            if (runDustParticles != null)
                runDustParticles.Stop();

            if (animator != null)
            {
                animator.SetBool(HashIsRunning, false);
                animator.SetTrigger(HashHit);
            }

            if (CameraFollow.Instance != null)
                CameraFollow.Instance.TriggerShake(0.42f, 0.38f);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCrash();

            if (PoliceChaser.Instance != null)
                PoliceChaser.Instance.OnPlayerCrash();

            if (GameManager.Instance != null)
                GameManager.Instance.OnPlayerCrash();
        }
    }
}
