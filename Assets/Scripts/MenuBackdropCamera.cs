using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Smooth looping flythrough camera for the live 3D Subway tunnel Main Menu backdrop.
    /// </summary>
    public class MenuBackdropCamera : MonoBehaviour
    {
        public float speed = 5.5f;
        public float loopLength = 30f;
        public float swayAmount = 0.65f;
        public float swayFrequency = 0.45f;

        private float startZ;
        private float baseY;
        private float baseX;

        private void Start()
        {
            startZ = transform.position.z;
            baseX = transform.position.x;
            baseY = transform.position.y;
        }

        private void Update()
        {
            float z = startZ + Mathf.Repeat(Time.time * speed, loopLength);
            float x = baseX + Mathf.Sin(Time.time * swayFrequency) * swayAmount;
            float y = baseY + Mathf.Cos(Time.time * swayFrequency * 0.7f) * 0.14f;
            transform.position = new Vector3(x, y, z);
            transform.LookAt(new Vector3(0f, 2.0f, z + 18f));
        }
    }
}
