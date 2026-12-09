using UnityEngine;

public enum ItemEffect { HealHP, RestoreStamina, FillUlti, DamageBoss, DamageBuff, ExtraTurn }

// สร้างไอเทมใหม่: คลิกขวาใน Project → Create → Battle → Item
[CreateAssetMenu(menuName = "Battle/Item", fileName = "NewItem")]
public class ItemData : ScriptableObject
{
    public string itemName = "M-150";
    [TextArea] public string description;
    public Sprite icon;
    public ItemEffect effect = ItemEffect.RestoreStamina;

    [Tooltip("HP/STM/ULTI/DMG = จำนวนที่ได้   |   DamageBuff = เปอร์เซ็นต์ที่แรงขึ้น (50 = +50%)   |   ExtraTurn = ไม่ใช้")]
    public int amount = 30;

    [Tooltip("ใช้กับ DamageBuff เท่านั้น: บัฟอยู่ได้กี่ครั้งของการโจมตี")]
    public int duration = 2;

    public AudioClip sfx;     // ว่าง = ใช้เสียง Restore ของผู้เล่น

    public string EffectText()
    {
        switch (effect)
        {
            case ItemEffect.HealHP: return $"HP +{amount}";
            case ItemEffect.RestoreStamina: return $"STM +{amount}";
            case ItemEffect.FillUlti: return $"ULTI +{amount}";
            case ItemEffect.DamageBoss: return $"DMG {amount}";
            case ItemEffect.DamageBuff: return $"ATK +{amount}% | next {duration} hits";
            case ItemEffect.ExtraTurn: return "Act twice | Free action";
            default: return "";
        }
    }
}