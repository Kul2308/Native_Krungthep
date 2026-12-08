using UnityEngine;

public class EndlessChunkLooper : MonoBehaviour
{
    [Header("Loop Settings")]
    [Tooltip("จำนวนชิ้นส่วนฉากที่วางต่อกันทั้งหมด (แนะนำ 3 ชิ้น)")]
    public int totalChunks = 3;
    public SpriteRenderer backgroundRenderer;

    private Camera mainCam;
    private float chunkWidth;

    void Start()
    {
        mainCam = Camera.main;

        if (backgroundRenderer == null)
            backgroundRenderer = GetComponentInChildren<SpriteRenderer>();

        if (backgroundRenderer != null)
            chunkWidth = backgroundRenderer.bounds.size.x;
    }

    void Update()
    {
        if (mainCam == null || backgroundRenderer == null) return;

        // คำนวณพิกัดขอบซ้ายสุดของหน้าจอกล้องปัจจุบัน
        float camLeftEdge = mainCam.transform.position.x - (mainCam.orthographicSize * mainCam.aspect);

        // ถ้าขอบขวาสุดของฉากชิ้นนี้พ้นขอบซ้ายจอไปแล้ว ให้วาร์ปไปต่อท้ายแถวทางขวา
        if (backgroundRenderer.bounds.max.x < camLeftEdge)
        {
            transform.position += new Vector3(chunkWidth * totalChunks, 0f, 0f);
        }
    }
}