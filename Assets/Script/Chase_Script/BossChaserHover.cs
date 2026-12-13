using UnityEngine;

public class BossChaserHover : MonoBehaviour
{
    [Header("Entrance Settings (เปิดตัวบินเข้าฉาก)")]
    [Tooltip("ระยะห่างจากตำแหน่งเป้าหมายไปทางซ้ายตอนเริ่ม (ติดลบเพื่อให้อยู่นอกจอซ้าย)")]
    public float startOffsetX = -6f;
    [Tooltip("หน่วงเวลากี่วินาทีก่อนบอสจะบินโผล่เข้ามา")]
    public float enterDelay = 0.8f;
    [Tooltip("ความเร็วตอนบินพุ่งเข้าฉาก")]
    public float enterSpeed = 3f;

    [Header("Hover Settings (จังหวะบินลอยขึ้นลง)")]
    public float floatAmplitude = 0.25f;
    public float floatFrequency = 3f;
    [SerializeField] private float spinDegreesPerSecond;

    [Header("Optional: ขยับเข้ามาใกล้ขึ้นทุกครั้งที่ลุงซิ่งชน")]
    public bool moveCloserOnHit = true;
    public float stepCloserDistance = 0.6f;
    public float lerpSpeed = 5f;

    private Vector3 targetBaseLocalPos;
    private int lastKnownHits = 0;
    private float elapsedTime = 0f;
    private bool chaseCuePlayed;

    void Start()
    {
        // จุดที่วางไว้ใน Scene คือตำแหน่ง "เป้าหมาย" ที่บอสจะบินมาหยุดไล่ตาม
        targetBaseLocalPos = transform.localPosition;

        // ย้ายบอสไปซ่อนไว้นอกขอบจอฝั่งซ้ายตอนเริ่มเกมทันที
        transform.localPosition = new Vector3(
            targetBaseLocalPos.x + startOffsetX,
            targetBaseLocalPos.y,
            targetBaseLocalPos.z
        );
    }

    void Update()
    {
        elapsedTime += Time.deltaTime;

        // รอให้พ้นช่วงหน่วงเวลาก่อนค่อยบินโผล่เข้ามา
        if (elapsedTime < enterDelay) return;

        if (!chaseCuePlayed)
        {
            chaseCuePlayed = true;
            if (GameplayAudioManager.Instance != null)
                GameplayAudioManager.Instance.PlayChaseWarning();
        }

        // เช็กการชนสิ่งกีดขวางเพื่อขยับบอสเข้ามาใกล้ขึ้น
        if (moveCloserOnHit && ChaseGameManager.Instance != null)
        {
            int currentHits = ChaseGameManager.Instance.CurrentHits;
            if (currentHits > lastKnownHits)
            {
                targetBaseLocalPos.x += stepCloserDistance * (currentHits - lastKnownHits);
                lastKnownHits = currentHits;
            }
        }

        // คำนวณระยะลอยขึ้นลง
        float hoverY = Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
        Vector3 desiredPos = new Vector3(targetBaseLocalPos.x, targetBaseLocalPos.y + hoverY, targetBaseLocalPos.z);

        // ช่วงเพิ่งบินเข้าฉากใช้ enterSpeed หลังจากเข้าที่แล้วใช้ lerpSpeed
        float currentSpeed = (elapsedTime < enterDelay + 1.5f) ? enterSpeed : lerpSpeed;
        transform.localPosition = Vector3.Lerp(transform.localPosition, desiredPos, Time.deltaTime * currentSpeed);
        if (!Mathf.Approximately(spinDegreesPerSecond, 0f))
            transform.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime);
    }
}
