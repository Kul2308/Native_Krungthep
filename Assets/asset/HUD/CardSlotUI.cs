using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One slot in the card collection grid (the card version of ItemSlotUI).
// Put this on the CardSlot prefab and assign the fields in the Inspector.
public class CardSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]
    [SerializeField] private RectTransform cardFrame;
    public Image cardImage;
    public TMP_Text nameText;   // optional
    public TMP_Text hpText;     // optional
    public TMP_Text descriptionText; // optional
    public Button button;       // optional, used for click

    CollectedCard current;
    GameObject displayedPrefab;
    RectTransform displayedCard;
    bool tooltipShown;

    public void Fill(CollectedCard card, Action<CollectedCard> onPick)
    {
        current = card;
        gameObject.SetActive(true);

        if (!ShowCardPrefab(card.prefab))
        {
            if (cardImage != null)
            {
                cardImage.sprite = card.image;
                cardImage.enabled = card.image != null;
            }

            if (nameText != null) nameText.text = card.cardName;
            if (hpText != null) hpText.text = "HP " + card.hp;
            if (descriptionText != null) descriptionText.text = card.description;
        }

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            if (onPick != null)
                button.onClick.AddListener(() => onPick(card));
            button.interactable = onPick != null;
        }
    }

    bool ShowCardPrefab(GameObject prefab)
    {
        if (cardFrame == null) return false;

        if (displayedPrefab != prefab)
        {
            if (displayedCard != null)
            {
                displayedCard.gameObject.SetActive(false);
                Destroy(displayedCard.gameObject);
            }

            displayedPrefab = prefab;
            displayedCard = null;
            if (prefab != null && prefab.TryGetComponent(out RectTransform cardRect))
            {
                displayedCard = Instantiate(cardRect, cardFrame.parent, false);
                displayedCard.anchoredPosition = cardFrame.anchoredPosition;
                displayedCard.localScale = cardFrame.localScale;
                foreach (Graphic graphic in displayedCard.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
            }
        }

        bool hasPrefab = displayedCard != null;
        cardFrame.gameObject.SetActive(!hasPrefab);
        if (nameText != null) nameText.enabled = !hasPrefab;
        return hasPrefab;
    }

    public void Hide()
    {
        current = null;
        HideTooltip();
        gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (current == null || SkillTooltip.Instance == null) return;

        string text = $"{current.cardName} <color=#B04DFF>[ CARD ]</color>\nHP {current.hp}";
        SkillTooltip.Instance.Show(text, (RectTransform)transform);
        tooltipShown = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    void OnDisable()
    {
        HideTooltip();
    }

    void HideTooltip()
    {
        if (!tooltipShown) return;
        tooltipShown = false;
        if (SkillTooltip.Instance != null)
            SkillTooltip.Instance.Hide();
    }
}