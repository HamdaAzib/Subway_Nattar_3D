using System.Collections.Generic;
using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Represents a single 30m modular Subway tunnel segment.
    /// Holds spawned obstacles and coins so they can be cleanly recycled infinitely.
    /// </summary>
    public class TunnelChunk : MonoBehaviour
    {
        public float chunkLength = 30f;
        public Transform dynamicContainer;

        private readonly List<GameObject> spawnedItems = new List<GameObject>();

        public void ClearDynamicContent()
        {
            for (int i = 0; i < spawnedItems.Count; i++)
            {
                if (spawnedItems[i] != null)
                    Destroy(spawnedItems[i]);
            }
            spawnedItems.Clear();

            if (dynamicContainer != null)
            {
                for (int i = dynamicContainer.childCount - 1; i >= 0; i--)
                {
                    Destroy(dynamicContainer.GetChild(i).gameObject);
                }
            }
        }

        public GameObject SpawnItem(GameObject prefab, Vector3 localPos, Quaternion localRot)
        {
            if (prefab == null) return null;
            Transform parent = dynamicContainer != null ? dynamicContainer : transform;
            GameObject go = Instantiate(prefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            spawnedItems.Add(go);
            return go;
        }
    }
}
