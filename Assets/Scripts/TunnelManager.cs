using System.Collections.Generic;
using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Endless procedural Subway world generator.
    /// Seamlessly recycles modular 30m tunnel chunks ahead of the player and populates
    /// guaranteed-passable patterns of Low Barriers (Jump), High Barriers (Roll),
    /// Stationary & Moving Trains, Train Ramps, and unlimited Gold Coin trails.
    /// </summary>
    public class TunnelManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private TunnelChunk chunkPrefab;

        [Header("Obstacles & Coins")]
        [SerializeField] private GameObject coinPrefab;
        [SerializeField] private GameObject lowBarrierPrefab;
        [SerializeField] private GameObject highBarrierPrefab;
        [SerializeField] private GameObject[] trainPrefabs;
        [SerializeField] private GameObject trainWithRampPrefab;

        [Header("Pool Settings")]
        [SerializeField] private int initialChunkCount = 7;
        [SerializeField] private float laneDistance = 2.6f;
        [SerializeField] private float chunkLength = 30f;

        private readonly Queue<TunnelChunk> activeChunks = new Queue<TunnelChunk>();
        private float nextSpawnZ;
        private int chunksSpawned;

        private void Start()
        {
            if (player == null && GameManager.Instance != null && GameManager.Instance.Player != null)
                player = GameManager.Instance.Player.transform;

            ResetWorld();
        }

        public void ResetWorld()
        {
            while (activeChunks.Count > 0)
            {
                TunnelChunk c = activeChunks.Dequeue();
                if (c != null) Destroy(c.gameObject);
            }

            nextSpawnZ = -15f; // Start slightly behind player so rear view is enclosed in tunnel
            chunksSpawned = 0;

            for (int i = 0; i < initialChunkCount; i++)
            {
                SpawnNextChunk(i < 1); // First chunk is safe starter runway with welcoming coin line
            }
        }

        private void Update()
        {
            if (player == null || activeChunks.Count == 0) return;

            TunnelChunk oldest = activeChunks.Peek();
            if (player.position.z - oldest.transform.position.z > chunkLength + 12f)
            {
                activeChunks.Dequeue();
                RecycleChunk(oldest, false);
                activeChunks.Enqueue(oldest);
            }
        }

        private void SpawnNextChunk(bool isSafeStarter)
        {
            if (chunkPrefab == null) return;
            TunnelChunk chunk = Instantiate(chunkPrefab, transform);
            RecycleChunk(chunk, isSafeStarter);
            activeChunks.Enqueue(chunk);
        }

        private void RecycleChunk(TunnelChunk chunk, bool isSafeStarter)
        {
            chunk.ClearDynamicContent();
            chunk.transform.position = new Vector3(0f, 0f, nextSpawnZ);
            nextSpawnZ += chunkLength;
            chunksSpawned++;

            if (isSafeStarter)
            {
                // Welcoming straight coin line in center lane
                SpawnCoinLine(chunk, 1, 14f, 5, 2.2f, 0.95f);
                return;
            }

            PopulateChunk(chunk, chunksSpawned);
        }

        private void PopulateChunk(TunnelChunk chunk, int index)
        {
            int pattern = (index == 2) ? 0 : Random.Range(0, 6);
            float distanceMeters = player != null ? Mathf.Max(0f, player.position.z) : 0f;
            bool allowMovingTrains = distanceMeters > 80f;

            switch (pattern)
            {
                case 0:
                    // Pattern: Jump over Low Barrier + Roll under High Barrier + side coin line
                    {
                        int laneA = Random.Range(0, 3);
                        int laneB = (laneA + 1 + Random.Range(0, 2)) % 3;

                        SpawnLowBarrierWithCoinArc(chunk, laneA, 8f);
                        SpawnHighBarrierWithLowCoins(chunk, laneB, 21f);
                        SpawnCoinLine(chunk, (3 - laneA - laneB), 10f, 4, 2.2f, 0.95f);
                    }
                    break;

                case 1:
                    // Pattern: Parked Train in one lane, ramp train or jump hurdle in another, open third
                    {
                        int trainLane = Random.Range(0, 3);
                        int openLane = (trainLane + 1) % 3;
                        int hazardLane = (trainLane + 2) % 3;

                        SpawnTrain(chunk, trainLane, 15f, false);
                        SpawnCoinLine(chunk, openLane, 6f, 7, 2.5f, 0.95f);
                        if (Random.value < 0.55f)
                            SpawnLowBarrierWithCoinArc(chunk, hazardLane, 15f);
                        else
                            SpawnHighBarrierWithLowCoins(chunk, hazardLane, 15f);
                    }
                    break;

                case 2:
                    // Pattern: Double parked trains leaving one exciting gauntlet lane with Jump + Roll
                    {
                        int safeLane = Random.Range(0, 3);
                        for (int l = 0; l < 3; l++)
                        {
                            if (l == safeLane) continue;
                            SpawnTrain(chunk, l, 15f, allowMovingTrains && Random.value < 0.3f && l == ((safeLane + 1) % 3));
                        }
                        SpawnLowBarrierWithCoinArc(chunk, safeLane, 9f);
                        SpawnHighBarrierWithLowCoins(chunk, safeLane, 22f);
                    }
                    break;

                case 3:
                    // Pattern: Train with climbable Ramp + generous Roof Coin trail!
                    {
                        int rampLane = Random.Range(0, 3);
                        int otherLane = (rampLane + 1) % 3;
                        if (trainWithRampPrefab != null)
                        {
                            chunk.SpawnItem(trainWithRampPrefab, new Vector3(LaneX(rampLane), 0f, 15f), Quaternion.identity);
                            // Coin line ascending ramp + across roof
                            SpawnCoinLine(chunk, rampLane, 11f, 6, 2.2f, 4.15f);
                        }
                        else
                        {
                            SpawnTrain(chunk, rampLane, 15f, false);
                        }
                        SpawnCoinLine(chunk, otherLane, 6f, 6, 2.5f, 0.95f);
                    }
                    break;

                case 4:
                    // Pattern: Rhythmic Jump / Roll obstacle course across all lanes
                    {
                        SpawnLowBarrierWithCoinArc(chunk, 0, 7f);
                        SpawnHighBarrierWithLowCoins(chunk, 1, 7f);
                        SpawnLowBarrierWithCoinArc(chunk, 2, 7f);

                        int secondOpen = Random.Range(0, 3);
                        SpawnCoinLine(chunk, secondOpen, 15f, 4, 2.1f, 0.95f);
                        for (int l = 0; l < 3; l++)
                        {
                            if (l == secondOpen) continue;
                            if (l % 2 == 0)
                                SpawnHighBarrierWithLowCoins(chunk, l, 22f);
                            else
                                SpawnLowBarrierWithCoinArc(chunk, l, 22f);
                        }
                    }
                    break;

                default:
                    // Pattern: Oncoming moving train (or fast parked train) + zigzag coins
                    {
                        int oncomingLane = Random.Range(0, 3);
                        int coinLaneA = (oncomingLane + 1) % 3;
                        int coinLaneB = (oncomingLane + 2) % 3;

                        SpawnTrain(chunk, oncomingLane, 16f, allowMovingTrains);
                        SpawnCoinLine(chunk, coinLaneA, 5f, 4, 2.3f, 0.95f);
                        SpawnCoinLine(chunk, coinLaneB, 17f, 4, 2.3f, 0.95f);
                        SpawnLowBarrierWithCoinArc(chunk, coinLaneA, 22f);
                    }
                    break;
            }
        }

        private void SpawnTrain(TunnelChunk chunk, int lane, float localZ, bool isMoving)
        {
            if (trainPrefabs == null || trainPrefabs.Length == 0) return;
            GameObject prefab = trainPrefabs[Random.Range(0, trainPrefabs.Length)];
            GameObject go = chunk.SpawnItem(prefab, new Vector3(LaneX(lane), 0f, localZ), Quaternion.identity);
            if (go != null)
            {
                TunisianMetroSign sign = go.GetComponent<TunisianMetroSign>();
                if (sign != null)
                    sign.ApplyRandomLine();

                if (isMoving)
                {
                    MovingTrain mt = go.GetComponent<MovingTrain>();
                    if (mt == null) mt = go.AddComponent<MovingTrain>();
                    mt.speed = Random.Range(7f, 11f);
                    mt.ResetTrain();
                }
            }
        }

        private void SpawnLowBarrierWithCoinArc(TunnelChunk chunk, int lane, float localZ)
        {
            if (lowBarrierPrefab != null)
                chunk.SpawnItem(lowBarrierPrefab, new Vector3(LaneX(lane), 0f, localZ), Quaternion.identity);

            // Arc of 5 gold coins guiding the player over the hurdle
            if (coinPrefab != null)
            {
                float[] offsetsZ = { -3.6f, -1.8f, 0f, 1.8f, 3.6f };
                float[] heightsY = { 0.95f, 1.9f, 2.45f, 1.9f, 0.95f };
                for (int i = 0; i < offsetsZ.Length; i++)
                {
                    chunk.SpawnItem(coinPrefab, new Vector3(LaneX(lane), heightsY[i], localZ + offsetsZ[i]), Quaternion.identity);
                }
            }
        }

        private void SpawnHighBarrierWithLowCoins(TunnelChunk chunk, int lane, float localZ)
        {
            if (highBarrierPrefab != null)
                chunk.SpawnItem(highBarrierPrefab, new Vector3(LaneX(lane), 0f, localZ), Quaternion.identity);

            // Low crouch trail of coins inviting the player to Roll underneath
            SpawnCoinLine(chunk, lane, localZ - 2.6f, 4, 1.7f, 0.55f);
        }

        private void SpawnCoinLine(TunnelChunk chunk, int lane, float startZ, int count, float spacing, float heightY)
        {
            if (coinPrefab == null) return;
            float x = LaneX(lane);
            for (int i = 0; i < count; i++)
            {
                chunk.SpawnItem(coinPrefab, new Vector3(x, heightY, startZ + i * spacing), Quaternion.identity);
            }
        }

        private float LaneX(int lane)
        {
            return (lane - 1) * laneDistance;
        }
    }
}
