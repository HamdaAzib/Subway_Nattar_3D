using System.Collections.Generic;
using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Chubby Tunisian Police Officer (Al-Chorta / الشرطة) who chases the player along the tracks.
    /// - Starts close behind the player blowing his whistle!
    /// - Gradually falls back to a visible pursuit distance if you run cleanly.
    /// - Surges back right on your heels (blowing his whistle!) when you side-bump/stumble on a metro.
    /// - Catches you if you stumble again while he's already close, or rushes up to grab you on a crash!
    /// - Features heavy comedic waddle, belly jiggle, puffing dust, and delayed heavy jumps.
    /// </summary>
    public class PoliceChaser : MonoBehaviour
    {
        public static PoliceChaser Instance { get; private set; }

        [Header("Target")]
        [SerializeField] private PlayerController player;

        [Header("Chase Distances (behind player)")]
        [SerializeField] private float closeDistance = 1.95f;
        [SerializeField] private float normalDistance = 4.35f;
        [SerializeField] private float farDistance = 5.75f;
        [SerializeField] private float catchDistance = 0.85f;
        [SerializeField] private float closeDurationAfterStumble = 7.5f;
        [SerializeField] private float startCloseDuration = 5.0f;

        [Header("Follow Movement")]
        [SerializeField] private float followSpeedX = 7.6f;
        [SerializeField] private float followSpeedY = 9.0f;
        [SerializeField] private float distanceLerpSpeed = 2.6f;
        [SerializeField] private float rushCatchSpeed = 12.0f;

        [Header("Heavy Jump Echo")]
        [SerializeField] private float jumpDelay = 0.16f;
        [SerializeField] private float jumpHeight = 1.85f;
        [SerializeField] private float jumpDuration = 0.56f;

        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform bellyTransform;
        [SerializeField] private ParticleSystem runDustParticles;

        private static readonly int HashIsRunning = Animator.StringToHash("IsRunning");
        private static readonly int HashJump = Animator.StringToHash("Jump");
        private static readonly int HashCatch = Animator.StringToHash("Catch");
        private static readonly int HashSpeedMult = Animator.StringToHash("SpeedMultiplier");

        private float currentFollowDist;
        private float targetFollowDist;
        private float closeTimer;
        private float currentX;
        private float currentY;
        private float waddlePhase;
        private bool isChasing;
        private bool hasCaught;
        private bool isPaused;
        private bool isJumping;
        private float jumpTimer;

        private Vector3 baseBellyScale = Vector3.one;
        private readonly Queue<float> pendingJumpTimes = new Queue<float>();

        public bool IsClose => closeTimer > 0f || currentFollowDist < (closeDistance + 0.9f);
        public bool HasCaught => hasCaught;

        private void Awake()
        {
            Instance = this;
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (visualRoot == null && animator != null)
                visualRoot = animator.transform;
            if (bellyTransform != null)
                baseBellyScale = bellyTransform.localScale;
        }

        private void Start()
        {
            if (player == null && GameManager.Instance != null)
                player = GameManager.Instance.Player;
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();

            BeginChase();
        }

        public void BeginChase()
        {
            if (player == null) return;

            isChasing = true;
            hasCaught = false;
            isPaused = false;
            isJumping = false;
            jumpTimer = 0f;
            pendingJumpTimes.Clear();

            currentFollowDist = closeDistance + 0.35f;
            targetFollowDist = closeDistance;
            closeTimer = startCloseDuration;

            currentX = player.transform.position.x;
            currentY = player.transform.position.y;
            transform.position = new Vector3(currentX, currentY, player.transform.position.z - currentFollowDist);
            transform.rotation = Quaternion.identity;

            if (animator != null)
            {
                animator.speed = 1f;
                animator.ResetTrigger(HashJump);
                animator.ResetTrigger(HashCatch);
                animator.SetBool(HashIsRunning, true);
                animator.SetFloat(HashSpeedMult, 1.05f);
            }

            if (runDustParticles != null)
                runDustParticles.Play();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayPoliceWhistle();
        }

        public void SetPaused(bool paused)
        {
            isPaused = paused;
            if (animator != null)
                animator.speed = paused ? 0f : 1f;
            if (runDustParticles != null)
            {
                if (paused) runDustParticles.Pause();
                else if (isChasing && !hasCaught) runDustParticles.Play();
            }
        }

        /// <summary>
        /// Called when the player jumps so the officer hops shortly after (heavy waddle jump).
        /// </summary>
        public void OnPlayerJump()
        {
            if (!isChasing || hasCaught) return;
            pendingJumpTimes.Enqueue(Time.time + jumpDelay);
        }

        /// <summary>
        /// Called when the player side-bumps a metro while changing lanes.
        /// Returns true if the officer was already close and catches the player!
        /// </summary>
        public bool OnPlayerStumble()
        {
            if (!isChasing || hasCaught) return false;

            if (IsClose && closeTimer > 0f && closeTimer < (closeDurationAfterStumble - 0.55f))
            {
                TriggerCatch();
                return true;
            }

            // First stumble: officer surges right up close & blows his whistle!
            closeTimer = closeDurationAfterStumble;
            targetFollowDist = closeDistance;
            currentFollowDist = Mathf.Min(currentFollowDist, closeDistance + 1.1f);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayPoliceWhistle();

            return false;
        }

        /// <summary>
        /// Called when the player crashes straight into a barrier or metro.
        /// Officer rushes forward to grab/stand over the player.
        /// </summary>
        public void OnPlayerCrash()
        {
            if (hasCaught) return;
            TriggerCatch();
        }

        public void TriggerCatch()
        {
            if (hasCaught) return;
            hasCaught = true;
            isChasing = false;
            pendingJumpTimes.Clear();

            if (runDustParticles != null)
                runDustParticles.Stop();

            if (animator != null)
            {
                animator.SetBool(HashIsRunning, false);
                animator.ResetTrigger(HashJump);
                animator.SetTrigger(HashCatch);
            }

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayPoliceWhistle();
        }

        private void Update()
        {
            if (isPaused || player == null) return;

            if (hasCaught)
            {
                UpdateCaughtPose();
                return;
            }

            if (!isChasing) return;

            // Update pursuit distance timer (falls back gently if player runs cleanly)
            if (closeTimer > 0f)
            {
                closeTimer -= Time.deltaTime;
                targetFollowDist = closeDistance;
            }
            else
            {
                float speedNorm = Mathf.InverseLerp(12f, 28f, player.CurrentSpeed);
                targetFollowDist = Mathf.Lerp(normalDistance, farDistance, speedNorm);
            }

            currentFollowDist = Mathf.Lerp(currentFollowDist, targetFollowDist, Time.deltaTime * distanceLerpSpeed);

            // Slightly sluggish heavy lane tracking
            float desiredX = player.transform.position.x;
            float dx = desiredX - currentX;
            currentX = Mathf.Lerp(currentX, desiredX, Time.deltaTime * followSpeedX);

            // Check queued delayed jumps
            while (pendingJumpTimes.Count > 0 && Time.time >= pendingJumpTimes.Peek())
            {
                pendingJumpTimes.Dequeue();
                if (!isJumping)
                {
                    isJumping = true;
                    jumpTimer = 0f;
                    if (animator != null)
                        animator.SetTrigger(HashJump);
                }
            }

            float jumpOffsetY = 0f;
            if (isJumping)
            {
                jumpTimer += Time.deltaTime;
                float u = Mathf.Clamp01(jumpTimer / jumpDuration);
                jumpOffsetY = Mathf.Sin(u * Mathf.PI) * jumpHeight;
                if (u >= 1f)
                    isJumping = false;
            }

            float baseGroundY = player.transform.position.y;
            currentY = Mathf.Lerp(currentY, baseGroundY, Time.deltaTime * followSpeedY);

            float targetZ = player.transform.position.z - currentFollowDist;
            transform.position = new Vector3(currentX, currentY + jumpOffsetY, targetZ);

            // Heavy side-to-side waddle lean & belly jiggle!
            float speedFactor = Mathf.Clamp(player.CurrentSpeed / 12f, 0.9f, 1.85f);
            waddlePhase += Time.deltaTime * (10.5f * speedFactor);

            if (visualRoot != null)
            {
                float waddleRoll = Mathf.Sin(waddlePhase) * 6.5f;
                float laneTilt = Mathf.Clamp(-dx * 8.5f, -15f, 15f);
                visualRoot.localRotation = Quaternion.Euler(4f, 0f, laneTilt + waddleRoll);
            }

            if (bellyTransform != null)
            {
                // Comedic breathing / running pot-belly bounce!
                float bounce = Mathf.Sin(waddlePhase * 2f) * 0.055f;
                float sway = Mathf.Cos(waddlePhase) * 0.035f;
                bellyTransform.localScale = new Vector3(
                    baseBellyScale.x * (1f + bounce),
                    baseBellyScale.y * (1f - bounce * 0.55f),
                    baseBellyScale.z * (1f + bounce + sway)
                );
            }

            if (animator != null)
            {
                animator.SetFloat(HashSpeedMult, speedFactor * 1.04f);
            }
        }

        private void UpdateCaughtPose()
        {
            // Rush straight up right behind the player and hold triumphant catch pose!
            Vector3 targetPos = new Vector3(
                player.transform.position.x,
                player.transform.position.y,
                player.transform.position.z - catchDistance
            );
            transform.position = Vector3.MoveTowards(transform.position, targetPos, Time.deltaTime * rushCatchSpeed);

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            }

            if (bellyTransform != null)
            {
                // Heavy panting belly after catching the runner!
                float pant = Mathf.Sin(Time.time * 9.5f) * 0.045f;
                bellyTransform.localScale = new Vector3(
                    baseBellyScale.x * (1f + pant),
                    baseBellyScale.y,
                    baseBellyScale.z * (1f + pant * 1.3f)
                );
            }
        }
    }
}
