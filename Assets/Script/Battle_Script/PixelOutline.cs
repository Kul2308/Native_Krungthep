using System.Collections.Generic;
using TMPro;
using UnityEngine;

// ขอบพิกเซลสำหรับ TextMeshPro: วางตัวอักษรสีขอบ 8 ชุดไว้ด้านหลังตัวหลัก
[RequireComponent(typeof(TMP_Text))]
public class PixelOutline : MonoBehaviour
{
    static readonly Vector2[] dirs =
    {
        new Vector2( 1,  0), new Vector2(-1,  0), new Vector2( 0,  1), new Vector2( 0, -1),
        new Vector2( 1,  1), new Vector2( 1, -1), new Vector2(-1,  1), new Vector2(-1, -1)
    };

    TMP_Text main;
    readonly List<TMP_Text> copies = new List<TMP_Text>();

    public void Build(Color color, float size)
    {
        if (main == null) main = GetComponent<TMP_Text>();
        Clear();
        if (size <= 0f) return;

        var mainRt = (RectTransform)main.transform;
        int index = main.transform.GetSiblingIndex();

        for (int i = 0; i < dirs.Length; i++)
        {
            var go = new GameObject("Outline_" + i, typeof(RectTransform));
            go.transform.SetParent(main.transform.parent, false);
            go.transform.SetSiblingIndex(index);          // ให้อยู่หลังตัวหลัก (วาดก่อน)

            var rt = (RectTransform)go.transform;
            rt.anchorMin = mainRt.anchorMin;
            rt.anchorMax = mainRt.anchorMax;
            rt.pivot = mainRt.pivot;
            rt.offsetMin = mainRt.offsetMin;
            rt.offsetMax = mainRt.offsetMax;
            rt.localScale = mainRt.localScale;
            rt.anchoredPosition += dirs[i] * size;

            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = main.font;
            t.fontSharedMaterial = main.fontSharedMaterial;
            t.fontSize = main.fontSize;
            t.fontStyle = main.fontStyle;
            t.alignment = main.alignment;
            t.richText = main.richText;

            // ก๊อปการจัดข้อความจากตัวหลัก ให้ตัดบรรทัดตรงกันเป๊ะ
            t.enableWordWrapping = main.enableWordWrapping;
            t.overflowMode = main.overflowMode;
            t.lineSpacing = main.lineSpacing;
            t.paragraphSpacing = main.paragraphSpacing;
            t.characterSpacing = main.characterSpacing;
            t.wordSpacing = main.wordSpacing;
            t.margin = main.margin;
            t.enableAutoSizing = main.enableAutoSizing;
            if (main.enableAutoSizing)
            {
                t.fontSizeMin = main.fontSizeMin;
                t.fontSizeMax = main.fontSizeMax;
            }

            t.color = color;
            t.raycastTarget = false;
            t.text = main.text;
            copies.Add(t);
        }
    }

    void LateUpdate()
    {
        if (main == null) return;
        bool show = main.gameObject.activeInHierarchy;
        foreach (var c in copies)
        {
            if (c == null) continue;
            if (c.gameObject.activeSelf != show) c.gameObject.SetActive(show);
            if (c.text != main.text) c.text = main.text;
        }
    }

    void Clear()
    {
        foreach (var c in copies) if (c != null) Destroy(c.gameObject);
        copies.Clear();
    }

    void OnDestroy() => Clear();
}