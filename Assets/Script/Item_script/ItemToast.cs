using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// แถบ "ได้รับไอเทม" ในซีนสำรวจ: เลื่อนขึ้น ค้าง แล้วจางหาย (ใช้เวลาแบบ unscaled ทำงานได้ตอนเกมหยุด)
public class ItemToast : MonoBehaviour
{
    public static ItemToast Instance;

    [Header("References")]
    public RectTransform panel;     // แถบ (ลูกของ object นี้ เปิดอยู่ตอนตั้งค่า โค้ดจะซ่อนให้เอง)
    public CanvasGroup group;       // CanvasGroup บน panel (ใช้จางหาย)
    public Image icon;              // ไอคอนไอเทม (ว่างได้)
    public TMP_Text label;          // ข้อความ

    [Header("Sound")]
    public AudioClip pickupSfx;     // เสียงตอนได้ของ (ว่าง = ไม่มีเสียง)
    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("Timing")]
    public float slideTime = 0.25f;
    public float holdTime = 1.5f;
    public float fadeTime = 0.35f;
    public float slideDistance = 60f;   // เลื่อนขึ้นมาจากข้างล่างกี่หน่วย canvas

    [Header("Look")]
    public Color textColor = new Color(1f, 0.85f, 0.3f);
    public Color outlineColor = Color.black;
    public float outlineSize = 3f;      // 0 = ไม่มีขอบ

    struct Entry { public string text; public Sprite icon; public AudioClip sfx; }
    readonly Queue<Entry> queue = new Queue<Entry>();
    Vector2 restPos;
    bool running;
    AudioSource audioSource;

    void Awake()
    {
        Instance = this;
        restPos = panel.anchoredPosition;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;                  // เสียง 2D ไม่ขึ้นกับตำแหน่ง
        audioSource.ignoreListenerPause = true;         // เล่นได้แม้เกมสั่งพักเสียงตอนเมนู/คุย

        label.color = textColor;
        if (outlineSize > 0f)
        {
            var po = label.GetComponent<PixelOutline>();
            if (po == null) po = label.gameObject.AddComponent<PixelOutline>();
            po.Build(outlineColor, outlineSize);
        }

        panel.gameObject.SetActive(false);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    // ---------- เรียกจากที่ไหนก็ได้ ----------
    public static void Show(ItemData item, int amount = 1, string followUp = null)
    {
        if (item == null) return;
        string text = $"Got {item.itemName} x{amount}";

        string fx = item.EffectText();
        if (!string.IsNullOrEmpty(fx)) text += $"\n<size=70%>{fx}</size>";

        if (!string.IsNullOrEmpty(followUp)) text += "\n" + followUp;
        Show(text, item.icon, item.pickupSfx);
    }

    public static void Show(string text, Sprite icon = null, AudioClip sfx = null)
    {
        if (Instance == null)
        {
            Debug.LogWarning("ItemToast: no ItemToast in this scene.");
            return;
        }
        Instance.queue.Enqueue(new Entry { text = text, icon = icon, sfx = sfx });
        if (!Instance.running) Instance.StartCoroutine(Instance.Run());
    }

    IEnumerator Run()
    {
        running = true;
        while (queue.Count > 0)
        {
            var e = queue.Dequeue();

            label.text = e.text;
            if (icon != null)
            {
                icon.sprite = e.icon;
                icon.enabled = e.icon != null;
            }

            panel.gameObject.SetActive(true);
            AudioClip clip = e.sfx != null ? e.sfx : pickupSfx;   // เสียงของไอเทมก่อน ไม่มีค่อยใช้เสียงกลาง
            if (GameplayAudioManager.Instance != null)
                GameplayAudioManager.Instance.PlayPickup(clip);
            else if (clip != null)
                audioSource.PlayOneShot(clip, sfxVolume);

            Vector2 from = restPos + Vector2.down * slideDistance;

            // เลื่อนขึ้น + ค่อยๆ ชัด
            float t = 0f;
            while (t < slideTime)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / slideTime);
                float ease = 1f - (1f - k) * (1f - k);
                panel.anchoredPosition = Vector2.Lerp(from, restPos, ease);
                group.alpha = k;
                yield return null;
            }
            panel.anchoredPosition = restPos;
            group.alpha = 1f;

            yield return new WaitForSecondsRealtime(holdTime);

            // จางหาย
            t = 0f;
            while (t < fadeTime)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / fadeTime);
                yield return null;
            }

            panel.gameObject.SetActive(false);
        }
        running = false;
    }
}
