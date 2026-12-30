using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Smooth Subway Surfers follow camera: tracks player lane with gentle damping,
    /// follows jumps & train roofs smoothly, widens FOV slightly with speed,
    /// and delivers punchy screen shake on bumps & crashes.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 5.15f, -9.2f);
        [SerializeField] private float lookAheadDistance = 10.5f;
        [SerializeField] private float lookHeightOffset = 1.45f;
        [SerializeField] private float followSmoothX = 8.5f;
        [SerializeField] private float followSmoothY = 5.5f;
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float maxFov = 70f;

        private Camera cam;
        private float currentX;
        private float currentY;
        private float shakeTime;
        private float shakeIntensity;
        private PlayerController playerController;

        private void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
        }

        private void Start()
        {
            if (target != null)
            {
                playerController = target.GetComponent<PlayerController>();
                currentX = target.position.x * 0.65f;
                currentY = target.position.y;
                SnapToTarget();
            }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            playerController = target != null ? target.GetComponent<PlayerController>() : null;
            SnapToTarget();
        }

        private void SnapToTarget()
        {
            if (target == null) return;
            currentX = target.position.x * 0.65f;
            currentY = target.position.y;
            transform.position = new Vector3(currentX + offset.x, currentY + offset.y, target.position.z + offset.z);
            transform.LookAt(new Vector3(currentX, currentY + lookHeightOffset, target.position.z + lookAheadDistance));
        }

        public void TriggerShake(float intensity, float duration)
        {
            shakeIntensity = Mathf.Max(shakeIntensity, intensity);
            shakeTime = Mathf.Max(shakeTime, duration);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            // Smooth horizontal track (keeps tunnel framed nicely while following lane changes)
            float desiredX = target.position.x * 0.68f;
            currentX = Mathf.Lerp(currentX, desiredX, Time.deltaTime * followSmoothX);

            // Smooth vertical track (dampens minor jump hops, lifts onto train roofs)
            float desiredY = target.position.y;
            currentY = Mathf.Lerp(currentY, desiredY, Time.deltaTime * followSmoothY);

            Vector3 desiredPos = new Vector3(
                currentX + offset.x,
                currentY + offset.y,
                target.position.z + offset.z
            );

            // Screen shake
            if (shakeTime > 0f)
            {
                shakeTime -= Time.deltaTime;
                Vector2 rand = Random.insideUnitCircle * shakeIntensity;
                desiredPos += new Vector3(rand.x, rand.y, 0f);
                shakeIntensity = Mathf.Lerp(shakeIntensity, 0f, Time.deltaTime * 8f);
            }

            transform.position = desiredPos;

            Vector3 lookPoint = new Vector3(
                currentX * 0.8f,
                currentY + lookHeightOffset,
                target.position.z + lookAheadDistance
            );
            transform.LookAt(lookPoint);

            // Subtle speed FOV kick
            if (cam != null && playerController != null)
            {
                float speedNorm = Mathf.InverseLerp(12f, 28f, playerController.CurrentSpeed);
                float targetFov = Mathf.Lerp(baseFov, maxFov, speedNorm);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * 4f);
            }
        }
    }
}
