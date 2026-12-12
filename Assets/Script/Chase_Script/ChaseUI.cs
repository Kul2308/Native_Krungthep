using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChaseUI : MonoBehaviour
{
    [Header("Timer UI")]
    [Tooltip("ลาก TextMeshPro ที่ใช้แสดงเวลาถอยหลังมาใส่")]
    public TextMeshProUGUI timerText;

    [Header("Hearts UI (3 ดวง)")]
    [Tooltip("ลาก Image รูปหัวใจ 3 ดวงมาใส่เรียงจากซ้ายไปขวา")]
    public Image[] heartIcons;
    [Tooltip("ภาพหัวใจเต็มดวง")]
    public Sprite fullHeartSprite;
    [Tooltip("ภาพหัวใจว่าง/แตก (ถ้าไม่มี ปล่อยว่างไว้ ระบบจะเปลี่ยนเป็นสีเทาจางให้อัตโนมัติ)")]
    public Sprite emptyHeartSprite;

    void Update()
    {
        if (ChaseGameManager.Instance == null) return;

        // 1. อัปเดตตัวเลขเวลาถอยหลัง (ทศนิยม 1 ตำแหน่ง เช่น 15.4s)
        if (timerText != null)
        {
            float time = Mathf.Max(0f, ChaseGameManager.Instance.TimeRemaining);
            timerText.text = $"{time:F1}s";

            // เปลี่ยนตัวเลขเป็นสีแดงเมื่อเหลือเวลา 5 วินาทีสุดท้าย
            timerText.color = (time <= 5f) ? Color.red : Color.white;
        }

        // 2. อัปเดตสถานะหัวใจ 3 ดวงตามจำนวนครั้งที่ชน
        int hitsTaken = ChaseGameManager.Instance.CurrentHits;
        int remainingHearts = heartIcons.Length - hitsTaken;

        for (int i = 0; i < heartIcons.Length; i++)
        {
            if (heartIcons[i] == null) continue;

            if (i < remainingHearts)
            {
                // หัวใจที่ยังเหลืออยู่
                if (fullHeartSprite != null) heartIcons[i].sprite = fullHeartSprite;
                heartIcons[i].color = Color.white;
            }
            else
            {
                // หัวใจที่เสียไปแล้ว
                if (emptyHeartSprite != null)
                {
                    heartIcons[i].sprite = emptyHeartSprite;
                    heartIcons[i].color = Color.white;
                }
                else
                {
                    // ถ้ายังไม่ได้วาดรูปหัวใจแตก ใช้การหรี่สีให้จางลงแทน
                    heartIcons[i].color = new Color(0.3f, 0.3f, 0.3f, 0.5f);
                }
            }
        }
    }
}