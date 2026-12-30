using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Moves an oncoming train smoothly down its lane toward the player
    /// once the player approaches within activation distance.
    /// </summary>
    public class MovingTrain : MonoBehaviour
    {
        public float speed = 11f;
        public float activateDistance = 95f;

        private Vector3 initialLocalPos;
        private bool hasInitialPos;
        private bool isMoving;
        private Transform playerTransform;

        private void Awake()
        {
            initialLocalPos = transform.localPosition;
            hasInitialPos = true;
        }

        public void ResetTrain()
        {
            if (hasInitialPos)
                transform.localPosition = initialLocalPos;
            isMoving = false;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                return;

            if (playerTransform == null)
            {
                PlayerController pc = GameManager.Instance.Player;
                if (pc != null) playerTransform = pc.transform;
                else return;
            }

            float dz = transform.position.z - playerTransform.position.z;
            if (!isMoving && dz > 0f && dz < activateDistance)
            {
                isMoving = true;
            }

            if (isMoving)
            {
                transform.position += Vector3.back * (speed * Time.deltaTime);
            }
        }
    }
}
