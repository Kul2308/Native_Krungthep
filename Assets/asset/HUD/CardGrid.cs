using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Data for one collected card.
// If you already have a card class (name / HP / description / sprite),
// use it instead: replace CollectedCard with your class name below.
[Serializable]
public class CollectedCard
{
    public string cardName;
    public int hp;
    [TextArea] public string description;
    public Sprite image;
    [NonSerialized] public GameObject prefab;
}

// Card version of ItemGrid: same paging / empty-label / font logic,
// but fills CardSlotUI slots from a list of collected cards.
public class CardGrid : MonoBehaviour
{
    [Header("Slots")]
    public CardSlotUI[] slots;

    [Header("Paging (ว่างได้ ถ้าช่องพอ)")]
    public Button prevButton;
    public Button nextButton;
    public TMP_Text pageText;

    [Header("Empty message (ว่างได้)")]
    public GameObject emptyLabel;

    [Header("Look")]
    public TMP_FontAsset pixelFont;

    [Tooltip("Number of cards shown on each page. Boss collection uses one card per page.")]
    [Min(1)] public int cardsPerPage = 1;

    List<CollectedCard> list = new List<CollectedCard>();
    Action<CollectedCard> onPick;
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
                if (s != null && s.nameText != null) s.nameText.font = pixelFont;
            if (pageText != null) pageText.font = pixelFont;
        }
    }

    // pick = null -> view only
    public void Show(List<CollectedCard> cards, Action<CollectedCard> pick)
    {
        EnsureInit();
        list = cards ?? new List<CollectedCard>();
        onPick = pick;
        page = 0;
        Refresh();
    }

    void ChangePage(int delta)
    {
        ChangeWrap(delta);
    }

    // Looping page change (last -> first). Use from a click on the card.
    public void NextPage() { ChangeWrap(1); }
    public void PreviousPage() { ChangeWrap(-1); }

    void ChangeWrap(int delta)
    {
        int per = Mathf.Max(1, cardsPerPage);
        int pages = Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)per));
        page = (page + delta + pages) % pages;
        Refresh();
    }

    void Refresh()
    {
        int per = Mathf.Max(1, cardsPerPage);
        int pages = Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)per));
        page = Mathf.Clamp(page, 0, pages - 1);

        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot == null) continue;

            if (i >= per) { slot.Hide(); continue; }

            int idx = page * per + i;
            if (idx >= list.Count) { slot.Hide(); continue; }

            slot.Fill(list[idx], onPick);
        }

        bool multi = pages > 1;
        if (prevButton != null) { prevButton.gameObject.SetActive(multi); prevButton.interactable = multi; }
        if (nextButton != null) { nextButton.gameObject.SetActive(multi); nextButton.interactable = multi; }
        if (pageText != null) pageText.text = multi ? $"{page + 1}/{pages}" : "";
        if (emptyLabel != null) emptyLabel.SetActive(list.Count == 0);
    }
}
