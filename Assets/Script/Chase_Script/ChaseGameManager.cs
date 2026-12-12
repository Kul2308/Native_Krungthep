using UnityEngine;
using UnityEngine.SceneManagement;

public class ChaseGameManager : MonoBehaviour
{
    public static ChaseGameManager Instance;

    // ตัวแปรกลางสำหรับส่งค่าข้ามไปฉาก Turn-based ของเพื่อน
    // ฝั่งเพื่อนเรียกใช้ด้วย: ChaseGameManager.StartingHpMultiplier (จะได้ค่า 0.65f - 1.0f)
    public static float StartingHpMultiplier = 1.0f;
    public static int TotalHitsTaken = 0;

    [Header("Chase Rules")]
    [Tooltip("เวลาที่ต้องวิ่งหนีให้รอด (วินาที)")]
    public float surviveDuration = 20f;
    [Tooltip("จำนวนครั้งที่ชนสูงสุดก่อนตัดเข้าฉากบอสทันที")]
    public int maxHits = 3;

    [Header("HP Remaining Settings (0.0 - 1.0)")]
    [Tooltip("เปอร์เซ็นต์เลือดที่เหลือตามจำนวนครั้งที่ชน [0 ครั้ง, 1 ครั้ง, 2 ครั้ง, 3 ครั้ง]")]
    public float[] hpPercentByHits = new float[] { 1.0f, 0.9f, 0.8f, 0.65f };

    [Header("Scene Transition")]
    [Tooltip("ชื่อ Scene ฉากสู้บอสของเพื่อน (ต้องใส่ใน Build Profiles ด้วย)")]
    public string bossBattleSceneName = "BossBattle";
    [Tooltip("หน่วงเวลาเล็กน้อยก่อนตัดฉาก (วินาที)")]
    public float transitionDelay = 0.8f;

    private float timeRemaining;
    private int currentHits = 0;
    private bool isPhaseEnded = false;

    public float TimeRemaining => timeRemaining;
    public int CurrentHits => currentHits;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        timeRemaining = surviveDuration;
        currentHits = 0;
        TotalHitsTaken = 0;
        StartingHpMultiplier = 1.0f;
    }

    void Update()
    {
        if (isPhaseEnded) return;

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            EndChasePhase("รอดจนหมดเวลา!");
        }
    }

    // ฟังก์ชันนี้จะถูกเรียกจาก Obstacle เมื่อชนลุงซิ่งสำเร็จ
    public void RegisterObstacleHit()
    {
        if (isPhaseEnded) return;

        currentHits++;
        TotalHitsTaken = currentHits;

        int index = Mathf.Clamp(currentHits, 0, hpPercentByHits.Length - 1);
        float currentPercent = hpPercentByHits[index];

        Debug.Log($"ชนครั้งที่ {currentHits}/{maxHits} | เลือดที่จะเหลือเข้าฉากบอส: {currentPercent * 100f}%");

        if (currentHits >= maxHits)
        {
            EndChasePhase("ชนครบ 3 ครั้ง! ตัดเข้าฉากบอส");
        }
    }

    private void EndChasePhase(string reason)
    {
        if (isPhaseEnded) return;
        isPhaseEnded = true;

        int index = Mathf.Clamp(currentHits, 0, hpPercentByHits.Length - 1);
        StartingHpMultiplier = hpPercentByHits[index];

        Debug.Log($"จบ Chase Phase ({reason}) -> ส่งค่าเลือด {StartingHpMultiplier * 100f}% ไปฉาก {bossBattleSceneName}");

        Invoke(nameof(LoadBossScene), transitionDelay);
    }

    private void LoadBossScene()
    {
        if (!string.IsNullOrEmpty(bossBattleSceneName))
        {
            SceneManager.LoadScene(bossBattleSceneName);
        }
    }
}