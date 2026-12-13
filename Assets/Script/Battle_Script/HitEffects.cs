using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum HitStrength { Light, Heavy, Ultimate }

// เอฟเฟกต์ตอนโดนตี: กล้องสั่น + ตัวกระพริบ/สั่น + ตัวเลขดาเมจลอย
public class HitEffects : MonoBehaviour
{
    [Header("References")]
    public Canvas canvas;        // ลาก Canvas ใส่ (ต้องไม่ว่าง)
    public Camera cam;           // ว่างไว้ = ใช้ Main Camera
    public RectTransform uiRoot; // Panel ที่ครอบ UI ทั้งหมด (ให้ UI สั่นตาม) ว่างไว้ = UI ไม่สั่น

    [Header("Camera shake (หน่วย world)")]
    public float lightShake = 0.08f;
    public float heavyShake = 0.2f;
    public float ultiShake = 0.4f;

    [Header("UI shake (หน่วย canvas pixel, 0 = ไม่สั่น)")]
    public float lightUiShake = 0f;
    public float heavyUiShake = 8f;
    public float ultiUiShake = 30f;

    [Header("Popup")]
    public TMP_FontAsset popupFont;     // ฟอนต์พิกเซล (ว่างไว้ = ฟอนต์เดิม)
    public float popupHeight = 120f;    // ลอยขึ้นกี่หน่วย canvas
    public float popupTime = 0.9f;
    public float popupStartYOffset = -60f;   // ลบ = เริ่มต่ำลง (หน่วย canvas pixel) ค่าบวก = เริ่มสูงขึ้น
    public float screenMargin = 80f;    // กันตัวเลขชิดขอบจอ (pixel)
    public bool debugPopup = false;     // ติ๊กเพื่อดูตำแหน่งที่ตัวเลขขึ้นใน Console

    [Header("Popup outline")]
    public Color popupOutlineColor = Color.black;
    public float popupOutlineSize = 3f;   // ใช้เลขเต็ม 2, 3, 4 (0 = ไม่มีขอบ)

    static readonly Vector2[] outlineDirs =
    {
        new Vector2( 1,  0), new Vector2(-1,  0), new Vector2( 0,  1), new Vector2( 0, -1),
        new Vector2( 1,  1), new Vector2( 1, -1), new Vector2(-1,  1), new Vector2(-1, -1)
    };

    [Header("Damage text")]
    public Color playerDamageColor = new Color(1f, 0.2f, 0.2f);   // ตอนผู้เล่นโดนตี (แดง)
    public Color staminaCostColor = new Color(0.99f, 0.67f, 0f);  // ตอนเสีย STM (ตรงกับแถบ)
    public float staminaPopupSize = 40f;
    public float staminaPopupYOffset = -30f;                      // จุดเริ่มของ -STM (ลบ = ต่ำกว่าหัว)
    public float staminaFallDistance = 80f;                       // -STM ร่วงลงกี่หน่วย canvas

    [Header("Hit flash")]
    public Color flashColor = new Color(1f, 0.25f, 0.25f, 1f);
    [Range(0f, 1f)] public float blinkDimAlpha = 0.35f;
    public int blinkCount = 3;
    public float blinkInterval = 0.06f;
    public float flashJitter = 0.06f;

    Vector3 camOrigin;
    Vector2 uiOrigin;
    Coroutine shakeRoutine;
    readonly Dictionary<SpriteRenderer, Color> originalColors = new Dictionary<SpriteRenderer, Color>();
    readonly Dictionary<SpriteRenderer, Vector3> originalPos = new Dictionary<SpriteRenderer, Vector3>();
    readonly Dictionary<SpriteRenderer, Coroutine> flashRoutines = new Dictionary<SpriteRenderer, Coroutine>();

    void Awake()
    {
        if (cam == null) cam = Camera.main;
        if (canvas == null) Debug.LogError("HitEffects: ช่อง Canvas ว่าง ตัวเลขดาเมจจะไม่ขึ้น (ลาก Canvas ใส่)", this);
        camOrigin = cam.transform.position;
        if (uiRoot != null) uiOrigin = uiRoot.anchoredPosition;
    }

    // ---------- เรียกจาก BattleManager ----------
    // damageToPlayer = true -> ตัวเลขแดง "-50 HP"
    public void Hit(Fighter target, int damage, HitStrength strength = HitStrength.Light, bool damageToPlayer = false)
    {
        float shake = strength == HitStrength.Light ? lightShake
                    : strength == HitStrength.Heavy ? heavyShake : ultiShake;
        float shakeTime = strength == HitStrength.Light ? 0.15f : strength == HitStrength.Heavy ? 0.3f : 0.5f;
        float uiShake = strength == HitStrength.Light ? lightUiShake
                      : strength == HitStrength.Heavy ? heavyUiShake : ultiUiShake;
        Shake(shake, shakeTime, uiShake);
        Flash(target);

        Color color;
        if (damageToPlayer)
        {
            color = playerDamageColor;
        }
        else
        {
            color = strength == HitStrength.Light ? Color.white
                  : strength == HitStrength.Heavy ? new Color(1f, 0.85f, 0.2f)
                  : new Color(1f, 0.45f, 0.1f);
        }
        string text = $"-{damage} HP";

        float size = strength == HitStrength.Light ? 56f
                   : strength == HitStrength.Heavy ? 76f : 100f;
        Popup(target, text, color, size);
    }

    // ตอนใช้สกิลแล้วเสีย Stamina (ร่วงลง)
    public void StaminaCost(Fighter target, int amount)
    {
        if (amount <= 0) return;
        Popup(target, $"-{amount} STM", staminaCostColor, staminaPopupSize, staminaPopupYOffset, true);
    }

    // fall = true -> ร่วงลงแทนลอยขึ้น
    public void Popup(Fighter target, string text, Color color, float size = 56f, float yOffset = 0f, bool fall = false)
    {
        if (target == null || canvas == null) return;

        Transform parent = uiRoot != null ? (Transform)uiRoot : canvas.transform;
        var parentRect = (RectTransform)parent;

        // ตำแหน่งบนจอ (pixel) ของจุดที่ตัวเลขจะลอยออกมา
        Vector3 world = GetPopupWorldPos(target);
        Vector2 screen = cam.WorldToScreenPoint(world);
        screen.x += Random.Range(-30f, 30f);           // กันตัวเลขทับกันพอดี

        // บังคับให้อยู่ในจอเสมอ
        screen.x = Mathf.Clamp(screen.x, screenMargin, Screen.width - screenMargin);
        screen.y = Mathf.Clamp(screen.y, screenMargin, Screen.height - screenMargin);

        // object แม่: ตัวที่ลอย/ร่วง/เด้ง/จาง (ข้อความกับขอบอยู่ข้างใน)
        var go = new GameObject("Popup", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(500f, 120f);

        // วางด้วยพิกัดโลก แล้วอ่านกลับเป็น anchoredPosition (ถูกต้องไม่ว่า parent จะตั้ง Anchor/Pivot อย่างไร)
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parentRect, screen, uiCam, out Vector3 uiWorld))
            rt.position = uiWorld;
        Vector2 start = rt.anchoredPosition;
        start.y += yOffset + popupStartYOffset;
        rt.anchoredPosition = start;

        if (debugPopup)
            Debug.Log($"[Popup] '{text}' target={target.name} world={world} screen={screen} anchored={start} " +
                      $"anchor={(target.popupAnchor != null ? target.popupAnchor.name : "none")}", this);

        // ขอบ 8 ทิศ (สร้างก่อน = วาดอยู่หลัง)
        if (popupOutlineSize > 0f)
            foreach (var d in outlineDirs)
                CreatePopupText(rt, text, popupOutlineColor, size, d * popupOutlineSize);

        // ข้อความหลัก (วาดทับบนสุด)
        CreatePopupText(rt, text, color, size, Vector2.zero);

        StartCoroutine(PopupRoutine(rt, go.GetComponent<CanvasGroup>(), start, fall));
    }

    // จุดบนหัวของตัวละคร: Popup Anchor ก่อน ไม่งั้นรวมขอบเขตของทุก SpriteRenderer ที่มองเห็น
    Vector3 GetPopupWorldPos(Fighter target)
    {
        if (target.popupAnchor != null) return target.popupAnchor.position;

        Bounds b = default;
        bool has = false;
        foreach (var sr in target.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!sr.enabled || sr.sprite == null) continue;
            if (!has) { b = sr.bounds; has = true; }
            else b.Encapsulate(sr.bounds);
        }
        if (has) return new Vector3(b.center.x, b.max.y + target.popupYOffset, target.transform.position.z);

        return target.transform.position + Vector3.up;   // หาไม่เจอจริงๆ
    }

    TextMeshProUGUI CreatePopupText(RectTransform parent, string text, Color color, float size, Vector2 offset)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = offset;

        var t = go.AddComponent<TextMeshProUGUI>();
        if (popupFont != null) t.font = popupFont;
        t.text = text;
        t.color = color;
        t.fontSize = size;
        t.fontStyle = FontStyles.Normal;   // ฟอนต์พิกเซลไม่ควรใช้ตัวหนา
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public void Shake(float intensity, float duration, float uiPixels = 0f)
    {
        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        shakeRoutine = StartCoroutine(ShakeRoutine(intensity, duration, uiPixels));
    }

    // ---------- ข้างใน ----------
    void Flash(Fighter target)
    {
        var sr = target.GetComponentInChildren<SpriteRenderer>();
        if (sr == null) return;

        if (!originalColors.ContainsKey(sr))
        {
            originalColors[sr] = sr.color;
            originalPos[sr] = sr.transform.localPosition;
        }

        if (flashRoutines.TryGetValue(sr, out var running) && running != null)
            StopCoroutine(running);

        flashRoutines[sr] = StartCoroutine(FlashRoutine(sr));
    }

    IEnumerator FlashRoutine(SpriteRenderer sr)
    {
        Color orig = originalColors[sr];
        Vector3 pos = originalPos[sr];
        Color hit = flashColor;
        Color dim = new Color(flashColor.r, flashColor.g, flashColor.b, blinkDimAlpha);

        for (int i = 0; i < blinkCount; i++)
        {
            sr.color = hit;
            sr.transform.localPosition = pos + (Vector3)(Random.insideUnitCircle * flashJitter);
            yield return new WaitForSeconds(blinkInterval);

            sr.color = dim;
            sr.transform.localPosition = pos;
            yield return new WaitForSeconds(blinkInterval);
        }

        sr.color = orig;
        sr.transform.localPosition = pos;
    }

    IEnumerator ShakeRoutine(float intensity, float duration, float uiPixels)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float fade = 1f - t / duration;
            Vector2 o = Random.insideUnitCircle * intensity * fade;
            cam.transform.position = camOrigin + new Vector3(o.x, o.y, 0f);
            if (uiRoot != null && uiPixels > 0f)
                uiRoot.anchoredPosition = uiOrigin + Random.insideUnitCircle * uiPixels * fade;
            yield return null;
        }
        cam.transform.position = camOrigin;
        if (uiRoot != null) uiRoot.anchoredPosition = uiOrigin;
    }

    IEnumerator PopupRoutine(RectTransform rt, CanvasGroup group, Vector2 start, bool fall)
    {
        float time = 0f;
        while (time < popupTime)
        {
            time += Time.deltaTime;
            float k = time / popupTime;

            if (fall)
            {
                float ease = k * k;                                       // ช้าก่อนแล้วเร่ง เหมือนร่วง
                rt.anchoredPosition = start + Vector2.down * staminaFallDistance * ease;
            }
            else
            {
                float ease = 1f - (1f - k) * (1f - k);                    // ลอยเร็วแล้วช้าลง
                rt.anchoredPosition = start + Vector2.up * popupHeight * ease;
            }

            float pop = k < 0.15f ? Mathf.Lerp(1.6f, 1f, k / 0.15f) : 1f; // เด้งใหญ่แล้วหดลง
            rt.localScale = Vector3.one * pop;
            group.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;         // จางตอนท้าย
            yield return null;
        }
        Destroy(rt.gameObject);
    }
}