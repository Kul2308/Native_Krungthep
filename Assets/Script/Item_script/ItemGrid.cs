using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ตารางไอเทมที่ใช้ซ้ำได้ทั้งในซีนสู้และกระเป๋านอกด่าน
public class ItemGrid : MonoBehaviour
{
    [Header("Slots")]
    public ItemSlotUI[] slots;

    [Header("Paging (ว่างได้ ถ้าช่องพอ)")]
    public Button prevButton;
    public Button nextButton;
    public TMP_Text pageText;

    [Header("Empty message (ว่างได้)")]
    public GameObject emptyLabel;

    [Header("Look")]
    public TMP_FontAsset pixelFont;
    public Color itemTypeColor = new Color(1f, 0.85f, 0.3f);      // สีป้าย [ ITEM ]
    public Color keyItemTypeColor = new Color(0.4f, 0.8f, 1f);    // สีป้าย [ KEY ITEM ]

    List<KeyValuePair<ItemData, int>> list = new List<KeyValuePair<ItemData, int>>();
    Action<ItemData> onPick;
    int page;
    bool init;

    void EnsureInit()
    {
        if (init) return;
        init = true;

        if (prevButton != null) prevButton.onClick.AddListener(() => ChangePage(-1));
        if (nextButton != null) nextButton.onClick.AddListener(() => ChangePage(1));

        if (pixelFont != null)
        {
            foreach (var s in slots)
                if (s != null && s.countText != null) s.countText.font = pixelFont;
            if (pageText != null) pageText.font = pixelFont;
        }
    }

    // pick = null -> โหมดดูอย่างเดียว
    public void Show(List<KeyValuePair<ItemData, int>> items, Action<ItemData> pick)
    {
        EnsureInit();
        list = items;
        onPick = pick;
        page = 0;
        Refresh();
    }

    void ChangePage(int delta)
    {
        page += delta;
        Refresh();
    }

    void Refresh()
    {
        int per = Mathf.Max(1, slots.Length);
        int pages = Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)per));
        page = Mathf.Clamp(page, 0, pages - 1);

        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot == null) continue;

            int idx = page * per + i;
            if (idx >= list.Count) { slot.Hide(); continue; }

            var item = list[idx].Key;
            slot.Fill(item, list[idx].Value, onPick, item.CanUseInBattle ? itemTypeColor : keyItemTypeColor);
        }

        bool multi = pages > 1;
        if (prevButton != null) { prevButton.gameObject.SetActive(multi); prevButton.interactable = page > 0; }
        if (nextButton != null) { nextButton.gameObject.SetActive(multi); nextButton.interactable = page < pages - 1; }
        if (pageText != null) pageText.text = multi ? $"{page + 1}/{pages}" : "";
        if (emptyLabel != null) emptyLabel.SetActive(list.Count == 0);
    }
}