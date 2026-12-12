using System.Collections.Generic;
using UnityEngine;

public enum MoveType { Attack, Charge }

[System.Serializable]
public class BossMove
{
    public string moveName = "Normal hit";
    public MoveType type = MoveType.Attack;
    public int damage = 15;                          // ใช้เฉพาะ Attack
    [Min(0)] public int weight = 1;                  // ยิ่งสูงยิ่งใช้บ่อย
    public HitStrength strength = HitStrength.Light; // ระดับเอฟเฟกต์ตอนโดน

    [Header("Optional (ว่าง = ใช้ค่าเริ่มต้นของ Fighter)")]
    public string animTrigger;
    public AudioClip sfx;
}

[CreateAssetMenu(menuName = "Battle/Boss Data", fileName = "NewBoss")]
public class BossData : ScriptableObject
{
    public string bossName = "Thug";
    public int maxHP = 200;
    public Sprite sprite;                                  // ว่างไว้ = ใช้ sprite เดิมในซีน
    public RuntimeAnimatorController animatorController;   // ว่างไว้ = ใช้ Animator เดิมของบอส
    public List<BossMove> moves = new List<BossMove>();

    [Header("Reward (ว่าง = ไม่ให้ของ)")]
    public ItemData rewardItem;
    public int rewardAmount = 1;

    [Header("Card collection reward")]
    [Tooltip("Card added to the collection after defeating this boss.")]
    public CardData rewardCard;
}
