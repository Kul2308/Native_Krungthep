using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class ItemSlotUI
{
    public Button button;
    public Image icon;
    public TMP_Text countText;
    public SkillTooltipTrigger tip;   // ว่างได้ (ไม่มี tooltip)

    public void Hide()
    {
        if (button != null) button.gameObject.SetActive(false);
    }

    // onPick = null -> โหมดดูอย่างเดียว (กดแล้วไม่เกิดอะไร)
    public void Fill(ItemData item, int count, Action<ItemData> onPick, Color typeColor)
    {
        if (button == null) return;
        button.gameObject.SetActive(true);

        if (icon != null) { icon.sprite = item.icon; icon.enabled = item.icon != null; }
        if (countText != null) countText.text = "x" + count;

        button.onClick.RemoveAllListeners();
        if (onPick != null) button.onClick.AddListener(() => onPick(item));
        else button.transition = Selectable.Transition.None;   // โหมดดู: ไม่ให้ปุ่มดูเหมือนกดได้

        if (tip != null)
        {
            tip.skillName = item.itemName;
            tip.description = item.description;
            tip.skillType = SkillType.Custom;
            tip.customTypeLabel = item.CanUseInBattle ? "ITEM" : "KEY ITEM";
            tip.customTypeColor = typeColor;
            tip.showStats = true;
            tip.stats = item.EffectText();
        }
    }
}