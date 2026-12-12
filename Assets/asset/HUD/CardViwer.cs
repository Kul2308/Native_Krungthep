using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Big single-card view. Click anywhere on the panel -> next card.
// Right-click or Left Arrow -> previous card. Esc -> close.
//
// Put this on the ROOT of the viewer panel (the object with a full-size Image
// that has Raycast Target ON, so it can receive clicks).
// Tip: duplicate NativeCardPanel and use the copy, so the quiz reward screen is untouched.
public class CardViewer : MonoBehaviour, IPointerClickHandler
{
    [Header("References (leave empty what you don't use)")]
    public TMP_Text nameText;
    public TMP_Text hpText;
    public TMP_Text descriptionText;
    public Image cardImage;          // MonsterImage
    public TMP_Text counterText;     // optional, shows "2/5"

    [Header("Behaviour")]
    [Tooltip("After the last card, go back to the first. Off = close after the last card.")]
    public bool loop = true;

    List<CollectedCard> cards = new List<CollectedCard>();
    int index;

    public bool IsOpen { get; private set; }

    public void Open(List<CollectedCard> list, int startIndex)
    {
        if (list == null || list.Count == 0) return;

        cards = list;
        index = Mathf.Clamp(startIndex, 0, cards.Count - 1);
        IsOpen = true;
        gameObject.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        IsOpen = false;
        gameObject.SetActive(false);
    }

    public void Next()
    {
        if (cards.Count == 0) return;

        index++;
        if (index >= cards.Count)
        {
            if (loop) index = 0;
            else { Close(); return; }
        }
        Refresh();
    }

    public void Previous()
    {
        if (cards.Count == 0) return;

        index--;
        if (index < 0) index = loop ? cards.Count - 1 : 0;
        Refresh();
    }

    void Refresh()
    {
        var c = cards[index];

        if (nameText != null) nameText.text = c.cardName;
        if (hpText != null) hpText.text = "HP " + c.hp;
        if (descriptionText != null) descriptionText.text = c.description;
        if (cardImage != null)
        {
            cardImage.sprite = c.image;
            cardImage.enabled = c.image != null;
        }
        if (counterText != null) counterText.text = $"{index + 1}/{cards.Count}";
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Right) Previous();
        else Next();
    }

    void Update()
    {
        if (!IsOpen) return;

        if (Input.GetKeyDown(KeyCode.RightArrow)) Next();
        else if (Input.GetKeyDown(KeyCode.LeftArrow)) Previous();
        else if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }
}