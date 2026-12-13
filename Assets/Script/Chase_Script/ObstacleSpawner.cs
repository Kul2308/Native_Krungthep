using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("Obstacle Prefabs")]
    public GameObject[] obstaclePrefabs;
    [SerializeField] private bool spawnInOrder;

    [Header("Spawn Position")]
    [Tooltip("ความสูงแกน Y ที่สิ่งกีดขวางจะวางบนพื้นพอดี")]
    public float groundY = -3.6f;
    [Tooltip("ระยะห่างนอกขอบขวาจอที่จะเสกสิ่งกีดขวางล่วงหน้า")]
    public float spawnOffsetX = 2f;

    [Header("Cluster / Group Settings (สุ่มเกิดติดกันเป็นชุด)")]
    [Tooltip("จำนวนสิ่งกีดขวางสูงสุดที่จะเกิดติดกันใน 1 ชุด (เช่น 3 อัน)")]
    [Range(1, 4)]
    public int maxClusterSize = 3;
    [Tooltip("ระยะห่างระหว่างแต่ละอันในชุดเดียวกัน (ยิ่งน้อยยิ่งชิด กระโดดข้ามทีเดียวได้)")]
    public float clusterSpacing = 1.0f;

    [Header("Spawn Timing (วินาทีระหว่างแต่ละชุด)")]
    public float minSpawnInterval = 1.5f;
    public float maxSpawnInterval = 3.0f;

    private Camera mainCam;
    private float nextSpawnTime;
    private int nextPrefabIndex;

    void Start()
    {
        mainCam = Camera.main;
        ScheduleNextSpawn(1);
    }

    void Update()
    {
        if (mainCam == null || obstaclePrefabs.Length == 0) return;

        if (Time.time >= nextSpawnTime)
        {
            int spawnedCount = SpawnObstacleCluster();
            ScheduleNextSpawn(spawnedCount);
        }
    }

    int SpawnObstacleCluster()
    {
        // สุ่มว่าจะเสกกี่อันติดกันในรอบนี้ (1 ถึง maxClusterSize)
        int clusterCount = Random.Range(1, maxClusterSize + 1);

        float camRightEdge = mainCam.transform.position.x + (mainCam.orthographicSize * mainCam.aspect);
        float baseSpawnX = camRightEdge + spawnOffsetX;

        for (int i = 0; i < clusterCount; i++)
        {
            int prefabIndex = spawnInOrder ? nextPrefabIndex : Random.Range(0, obstaclePrefabs.Length);
            GameObject selectedPrefab = obstaclePrefabs[prefabIndex];
            nextPrefabIndex = (prefabIndex + 1) % obstaclePrefabs.Length;

            // วางเรียงต่อกันไปทางขวาตามระยะ clusterSpacing
            Vector3 spawnPos = new Vector3(baseSpawnX + (i * clusterSpacing), groundY, 0f);
            Instantiate(selectedPrefab, spawnPos, Quaternion.identity);
        }

        return clusterCount;
    }

    void ScheduleNextSpawn(int lastClusterCount)
    {
        // บวกเวลาเผื่อเพิ่มตามความกว้างของชุดที่เพิ่งเสกไป กันชุดถัดไปโผล่ใกล้จุดลงพื้นเกินไป
        float extraSafeTime = (lastClusterCount - 1) * 0.25f;
        nextSpawnTime = Time.time + Random.Range(minSpawnInterval, maxSpawnInterval) + extraSafeTime;
    }
}
