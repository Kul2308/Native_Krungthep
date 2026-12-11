using UnityEngine;

public enum ItemEffect { HealHP, RestoreStamina, FillUlti, DamageBoss, DamageBuff, ExtraTurn, None }

// สร้างไอเทมใหม่: คลิกขวาใน Project → Create → Battle → Item
// ต้องเก็บไฟล์ไอเทมไว้ในโฟลเดอร์ Assets/Resources/Items (ระบบเซฟหาไอเทมจากที่นี่)
// ห้ามเปลี่ยนชื่อไฟล์หลังเซฟแล้ว เพราะใช้ชื่อไฟล์เป็น id
[CreateAssetMenu(menuName = "Battle/Item", fileName = "NewItem")]
public class ItemData : ScriptableObject
{
    public string itemName = "M-150";
    [TextArea] public string description;
    public Sprite icon;
    public ItemEffect effect = ItemEffect.RestoreStamina;

    [Tooltip("HP/STM/ULTI/DMG = จำนวนที่ได้   |   DamageBuff = เปอร์เซ็นต์ที่แรงขึ้น (50 = +50%)   |   ExtraTurn/None = ไม่ใช้")]
    public int amount = 30;

    [Tooltip("ใช้กับ DamageBuff เท่านั้น: บัฟอยู่ได้กี่ครั้งของการโจมตี")]
    public int duration = 2;

    [Header("Rules")]
    [Tooltip("ติ๊กออก = ดูได้แต่ใช้ในการต่อสู้ไม่ได้ (ของเควส/ไอเทมกุญแจ) ถ้า Effect = None จะใช้ไม่ได้อยู่แล้ว")]
    public bool usableInBattle = true;
    [Tooltip("ถือได้สูงสุดกี่ชิ้น (0 = ไม่จำกัด)")]
    public int maxStack = 9;

    [Header("Sound")]
    public AudioClip sfx;          // เสียงตอนใช้ (ว่าง = ใช้เสียง Restore ของผู้เล่น)
    public AudioClip pickupSfx;    // เสียงตอนได้ของ (ว่าง = ใช้เสียงกลางของ ItemToast)

    public bool CanUseInBattle => usableInBattle && effect != ItemEffect.None;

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
            case ItemEffect.None: return "Key item";
            default: return "";
        }
    }
}