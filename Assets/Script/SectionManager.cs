using System.Collections;
using UnityEngine;

public class SectionManager : MonoBehaviour
{
    public static SectionManager Instance { get; private set; }

    [Header("ช่วงของด่านทั้งหมด (ลำดับ 0, 1, 2, ...)")]
    public GameObject[] sections;
    public int startIndex = 0;

    [Header("Fade (ไม่ใส่ก็ได้)")]
    public CanvasGroup fadeCanvas;
    public float fadeTime = 0.25f;

    private int currentIndex;
    private bool isTransitioning;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // เปิดเฉพาะช่วงเริ่มต้น ปิดที่เหลือทั้งหมด
        currentIndex = startIndex;
        for (int i = 0; i < sections.Length; i++)
            sections[i].SetActive(i == startIndex);
    }

    public void GoTo(int index, Transform spawnPoint, Transform player)
    {
        if (isTransitioning || index == currentIndex)
            return;
        if (index < 0 || index >= sections.Length || spawnPoint == null)
            return;

        StartCoroutine(Transition(index, spawnPoint, player));
    }

    IEnumerator Transition(int index, Transform spawnPoint, Transform player)
    {
        isTransitioning = true;

        yield return Fade(0f, 1f);

        // ย้ายผู้เล่น และหยุดความเร็วเดิม
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = spawnPoint.position;
        }
        player.position = spawnPoint.position;

        // ซ่อนทุกช่วง เปิดเฉพาะช่วงเป้าหมาย
        for (int i = 0; i < sections.Length; i++)
            sections[i].SetActive(i == index);
        currentIndex = index;

        yield return Fade(1f, 0f);

        isTransitioning = false;
    }

    IEnumerator Fade(float from, float to)
    {
        if (fadeCanvas == null)
            yield break;

        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            fadeCanvas.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        fadeCanvas.alpha = to;
    }
}