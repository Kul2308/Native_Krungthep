using UnityEngine;

public class MovingObstacle : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("ความเร็วในการวิ่ง (หน่วย/วินาที)")]
    public float moveSpeed = 4f;
    [Tooltip("ติ๊กถูก = วิ่งสวนทางมาหาลุงซิ่ง (ไปทางซ้าย) | เอาออก = วิ่งหนีไปทางขวา")]
    public bool moveLeft = true;
    [Tooltip("กลับด้าน Sprite อัตโนมัติตามทิศทางวิ่ง")]
    public bool autoFlipSprite = true;
    [SerializeField] private bool sourceFacesRight;

    [Header("Cleanup Settings")]
    [Tooltip("ระยะห่างด้านหลังกล้องก่อนทำลายตัวเองทิ้ง")]
    public float destroyOffsetBehindCamera = 15f;

    private SpriteRenderer spriteRenderer;
    private Camera mainCam;
    private bool hasHitPlayer = false;

    void Start()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        mainCam = Camera.main;

        // หันสไปร์ทให้ตรงกับทิศทางการเคลื่อนที่ โดยคำนึงถึงทิศในภาพต้นฉบับ
        if (autoFlipSprite && spriteRenderer != null)
        {
            spriteRenderer.flipX = moveLeft == sourceFacesRight;
        }
    }

    void Update()
    {
        // เคลื่อนที่ไปทางซ้าย (สวนทาง) หรือทางขวา (วิ่งตามทางเดียวกับลุง)
        Vector2 dir = moveLeft ? Vector2.left : Vector2.right;
        transform.Translate(dir * moveSpeed * Time.deltaTime, Space.World);

        // ลบตัวเองทิ้งเมื่อวิ่งเลยหลังกล้องไปไกลแล้ว เพื่อประหยัดหน่วยความจำ
        if (mainCam != null && transform.position.x < mainCam.transform.position.x - destroyOffsetBehindCamera)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHitPlayer) return;

        // เช็กว่าชนตัวผู้เล่น (ลุงซิ่ง) หรือไม่
        LungZingChasePhase player = other.GetComponent<LungZingChasePhase>();
        if (player == null) player = other.GetComponentInParent<LungZingChasePhase>();

        if (player != null)
        {
            hasHitPlayer = true;

            // ถ้าลุงซิ่งไม่อยู่ในช่วงอมตะ (กำลังกระพริบ) ให้บันทึกการชนและสั่งกระพริบ
            if (!player.IsInvincible)
            {
                player.TriggerHitInvincibility();

                if (ChaseGameManager.Instance != null)
                {
                    ChaseGameManager.Instance.RegisterObstacleHit();
                }
            }
        }
    }
}
