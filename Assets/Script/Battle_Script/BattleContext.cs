using UnityEngine;
using UnityEngine.SceneManagement;

public enum BattleResult { None, Won, Lost }

// ตัวกลางส่งข้อมูลข้ามซีน: เกมหลัก <-> ซีนต่อสู้
public static class BattleContext
{
    public const string BattleSceneName = "Battle";   // ชื่อซีนต่อสู้ (ต้องอยู่ใน Build Settings)

    // ขาเข้า (เกมหลักตั้ง)
    public static BossData Boss;
    public static string ReturnScene;
    public static int PlayerStartHP = -1;             // -1 = เลือดเต็ม

    // ขาออก (ซีนต่อสู้ตั้ง เกมหลักอ่าน)
    public static BattleResult Result = BattleResult.None;
    public static int PlayerHPLeft;
    public static int PendingQuizUltiBonus;

    private static string chaseBattleScene;
    private static float chaseHpMultiplier = 1f;

    internal static void PrepareChaseBattle(string sceneName, float hpMultiplier)
    {
        chaseBattleScene = sceneName;
        chaseHpMultiplier = Mathf.Clamp01(hpMultiplier);
    }

    internal static int ResolveStartingHP(string sceneName, int maxHP)
    {
        bool enteredFromChase = chaseBattleScene == sceneName;
        chaseBattleScene = null;

        if (enteredFromChase)
            return Mathf.Max(1, Mathf.RoundToInt(maxHP * chaseHpMultiplier));

        return PlayerStartHP >= 0 ? PlayerStartHP : maxHP;
    }

    public static void AwardQuizUlti(int amount)
    {
        PendingQuizUltiBonus = Mathf.Max(0, PendingQuizUltiBonus + amount);
    }

    // เกมหลักเรียกอันนี้เพื่อเริ่มสู้
    public static void Begin(BossData boss, string returnScene, int playerHP = -1)
    {
        chaseBattleScene = null;
        Boss = boss;
        ReturnScene = returnScene;
        PlayerStartHP = playerHP;
        Result = BattleResult.None;
        SceneManager.LoadScene(BattleSceneName);
    }

    // เกมหลักเรียกหลังอ่านผลเสร็จ
    public static void Clear()
    {
        chaseBattleScene = null;
        Boss = null;
        ReturnScene = null;
        PlayerStartHP = -1;
        Result = BattleResult.None;
    }
}
