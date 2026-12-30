using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Spins and bobs a 3D gold coin, handles player pickup, plays coin sound,
    /// spawns sparkle VFX, and notifies GameManager.
    /// </summary>
    public class CoinItem : MonoBehaviour
    {
        [SerializeField] private float rotateSpeed = 165f;
        [SerializeField] private float bobHeight = 0.14f;
        [SerializeField] private float bobFrequency = 3.2f;
        [SerializeField] private int coinValue = 1;
        [SerializeField] private GameObject pickupVfxPrefab;

        private Vector3 baseLocalPosition;
        private bool cachedBase;
        private float phaseOffset;
        private bool collected;

        private void Awake()
        {
            baseLocalPosition = transform.localPosition;
            cachedBase = true;
            phaseOffset = transform.position.z * 0.45f;
        }

        public void ResetCoin()
        {
            collected = false;
            if (cachedBase)
                transform.localPosition = baseLocalPosition;
            phaseOffset = transform.position.z * 0.45f;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (collected) return;

            transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);
            float yOffset = Mathf.Sin(Time.time * bobFrequency + phaseOffset) * bobHeight;
            Vector3 p = cachedBase ? baseLocalPosition : transform.localPosition;
            transform.localPosition = new Vector3(p.x, p.y + yOffset, p.z);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected) return;
            if (!other.CompareTag("Player")) return;

            collected = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCoin(coinValue);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCoinPickup();
            }

            if (pickupVfxPrefab != null)
            {
                GameObject vfx = Instantiate(pickupVfxPrefab, transform.position, Quaternion.identity);
                Destroy(vfx, 1.2f);
            }

            gameObject.SetActive(false);
        }
    }
}
