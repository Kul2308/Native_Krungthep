using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillTooltip : MonoBehaviour
{
    public static SkillTooltip Instance;

    public RectTransform panel;     // กล่องพื้นหลัง (ลูกของ Canvas ที่ไหนก็ได้)
    public TMP_Text label;          // ข้อความ (ฟอนต์พิกเซล)
    public float gap = 10f;         // ระยะห่างจากปุ่ม (หน่วย canvas)

    Canvas canvas;
    RectTransform canvasRect;
    readonly Vector3[] btnCorners = new Vector3[4];
    readonly Vector3[] canvasCorners = new Vector3[4];

    void Awake()
    {
        Instance = this;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        canvasRect = (RectTransform)canvas.transform;

        // ให้กล่องวาดทับ UI อื่นทั้งหมดแน่ๆ
        var c = panel.GetComponent<Canvas>();
        if (c == null) c = panel.gameObject.AddComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 100;

        panel.gameObject.SetActive(false);
    }

    public void Show(string text, RectTransform target)
    {
        if (string.IsNullOrEmpty(text) || target == null) return;

        label.text = text;
        panel.gameObject.SetActive(true);
        panel.pivot = new Vector2(0.5f, 0f);          // จุดยึด = กึ่งกลางขอบล่างของกล่อง
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);

        target.GetWorldCorners(btnCorners);           // 0=ซ้ายล่าง 1=ซ้ายบน 2=ขวาบน 3=ขวาล่าง
        canvasRect.GetWorldCorners(canvasCorners);

        Vector3 top = (btnCorners[1] + btnCorners[2]) * 0.5f;
        Vector3 bottom = (btnCorners[0] + btnCorners[3]) * 0.5f;

        Vector3 s = panel.lossyScale;
        Vector2 size = new Vector2(panel.rect.width * s.x, panel.rect.height * s.y);
        float g = gap * s.y;

        // กึ่งกลางเหนือปุ่ม กันหลุดซ้าย/ขวา
        float x = Mathf.Clamp(top.x,
                              canvasCorners[0].x + size.x * 0.5f,
                              canvasCorners[2].x - size.x * 0.5f);
        float y = top.y + g;

        // ถ้าเหนือปุ่มไม่พอที่ ให้ไปขึ้นใต้ปุ่มแทน
        if (y + size.y > canvasCorners[2].y)
        {
            panel.pivot = new Vector2(0.5f, 1f);
            y = bottom.y - g;
        }

        panel.position = new Vector3(x, y, top.z);
    }

    public void Hide()
    {
        if (panel != null) panel.gameObject.SetActive(false);
    }
}