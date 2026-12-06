using System.Collections;
using UnityEngine;

public class EdgeTrigger : MonoBehaviour
{
    [Header("พื้นหลัง")]
    public GameObject backgroundToHide;   // พื้นหลัง/กลุ่มเดิม
    public GameObject backgroundToShow;   // พื้นหลัง/กลุ่มใหม่

    [Header("ตำแหน่งที่ผู้เล่นจะไปโผล่")]
    public Transform spawnPoint;          // วางไว้ฝั่งตรงข้าม (ห้ามอยู่ใน trigger อีกอัน)

    [Header("Fade (ไม่ใส่ก็ได้)")]
    public CanvasGroup fadeCanvas;        // Panel สีดำเต็มจอ ใส่ CanvasGroup
    public float fadeTime = 0.25f;

    private bool isTransitioning;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTransitioning || !other.CompareTag("Player"))
            return;

        if (spawnPoint == null)
        {
            Debug.LogWarning("EdgeTrigger: ยังไม่ได้ใส่ spawnPoint", this);
            return;
        }

        StartCoroutine(Transition(other.transform));
    }

    IEnumerator Transition(Transform player)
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

        // สลับพื้นหลัง
        if (backgroundToHide != null) backgroundToHide.SetActive(false);
        if (backgroundToShow != null) backgroundToShow.SetActive(true);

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