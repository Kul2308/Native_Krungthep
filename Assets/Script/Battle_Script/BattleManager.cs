using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum BattleState { PlayerTurn, Busy, Won, Lost }

public class BattleManager : MonoBehaviour
{
    [Header("References")]
    public Fighter player;
    public Fighter boss;
    public BattleUI ui;
    public HitEffects fx;

    [Header("Results")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private bool showGameOverOnLoss;

    [Header("Testing / fallback")]
    public BossData defaultBoss;          // ใช้ตอนเปิดซีนนี้ตรงๆ (ไม่ได้มาจากเกมหลัก)
    public string fallbackReturnScene;    // ว่างไว้ = สู้จบแล้วค้างอยู่หน้าเดิม
    public float endDelay = 2f;           // รอกี่วิหลังจบก่อนกลับเกมหลัก
    public ItemData[] testItems;          // ใส่ไอเทมทดสอบ (ใช้เมื่อกระเป๋าว่าง)

    [Header("Player skill values (tune balance here)")]
    public int attackCost = 10; public int attackDmg = 10; public int attackUlti = 15;
    public int heavyCost = 30; public int heavyDmg = 28; public int heavyUlti = 25;
    public int restoreAmount = 40;
    public int ultiDmg = 60;
    public int guardCost = 10;
    [Range(0f, 1f)] public float guardReduction = 0.6f;

    [Header("Attack motion (พุ่งเข้าหาเป้า)")]
    public bool attackLunges = true;
    public bool heavyLunges = true;
    public bool ultiLunges = true;
    public bool bossLunges = true;
    [Tooltip("เวลาจากเริ่มเล่นท่า ถึงเฟรมที่ตีโดน (ปรับตามอนิเมชัน)")]
    public float attackHitDelay = 0.2f;
    public float heavyHitDelay = 0.3f;
    public float ultiHitDelay = 0.4f;
    public float bossHitDelay = 0.25f;
    [Tooltip("รอให้ท่าเล่นจบหลังตีโดน ก่อนวิ่งกลับ")]
    public float recoverTime = 0.3f;

    [Header("Items")]
    public int maxItemUsesPerBattle = 3;  // ใช้ได้กี่ครั้งต่อด่าน
    public bool itemsCostTurn = false;   // ติ๊กเปิด = ใช้ไอเทมแล้วเสียเทิร์น (บอสตีกลับ) | ปิด = ใช้ฟรี

    [Header("Boss shared values")]
    public int ultiGainWhenHit = 10;
    public int chargeMultiplier = 2;

    [Header("Boss move rules")]
    public bool noConsecutiveCharge = true;   // ติ๊กออก = บอสชาร์จติดกันได้เหมือนเดิม

    public BattleState State { get; private set; }

    BossData bossData;
    BossMove move;       // ท่าที่บอสจะใช้เทิร์นหน้า (intent)
    bool bossCharged;
    bool guarding;
    int itemUses;
    Dictionary<ItemData, int> startInventory;

    // บัฟ / เทิร์นพิเศษ
    int buffHitsLeft;
    float buffMultiplier = 1f;
    int extraActions;

    void Start()
    {
        if (winPanel != null) winPanel.SetActive(false);

        bossData = BattleContext.Boss != null ? BattleContext.Boss : defaultBoss;
        if (bossData == null || bossData.moves.Count == 0)
        {
            Debug.LogError("BattleManager: no BossData (or it has no moves). Assign Default Boss or start via BattleContext.Begin().");
            enabled = false;
            return;
        }
        BattleContext.Result = BattleResult.None;

        // กระเป๋าว่าง = ใส่ไอเทมทดสอบให้
        if (Inventory.TotalCount == 0 && testItems != null)
            foreach (var it in testItems) Inventory.Add(it);
        startInventory = Inventory.Snapshot();   // เก็บไว้คืนให้ตอนแพ้แล้วเล่นซ้ำ

        boss.Setup(bossData.bossName, bossData.maxHP);
        var sr = boss.GetComponentInChildren<SpriteRenderer>();
        if (bossData.sprite != null && sr != null) sr.sprite = bossData.sprite;

        // สลับ Animator Controller ตามบอส (ว่างไว้ = ใช้ของเดิมในซีน)
        if (bossData.animatorController != null && boss.animator != null)
            boss.animator.runtimeAnimatorController = bossData.animatorController;

        player.SetHP(BattleContext.ResolveStartingHP(gameObject.scene.name, player.maxHP));

        ui.SetSkillLabels(
            $"Normal Attack\nDMG {attackDmg} | STM -{attackCost}",
            $"Heavy Attack\nDMG {heavyDmg} | STM -{heavyCost}",
            $"Re_Stamina\nSTM +{restoreAmount}",
            $"Ultimate\nDMG {ultiDmg} | Needs full gauge",
            $"Guard\nBlock {Mathf.RoundToInt(guardReduction * 100)}% | STM -{guardCost}");

        PickBossMove();
        State = BattleState.PlayerTurn;
        RefreshUI();
        ui.Log("Fight!");
    }

    // ---------- Buff helper ----------
    // คืนดาเมจหลังคูณบัฟ และใช้บัฟไป 1 ครั้ง
    int ApplyBuff(int baseDmg, out bool buffed)
    {
        buffed = buffHitsLeft > 0;
        if (!buffed) return baseDmg;

        int dmg = Mathf.RoundToInt(baseDmg * buffMultiplier);
        buffHitsLeft--;
        if (buffHitsLeft <= 0) buffMultiplier = 1f;
        return dmg;
    }

    // ---------- Player buttons ----------
    public void OnAttack()
    {
        if (State != BattleState.PlayerTurn || player.Stamina < attackCost) return;
        State = BattleState.Busy;

        int dmg = ApplyBuff(attackDmg, out bool buffed);
        player.UseStamina(attackCost);
        fx.StaminaCost(player, attackCost);

        StartCoroutine(PlayerStrike(attackLunges, player.animAttack, player.sfxAttack, attackHitDelay, () =>
        {
            boss.TakeDamage(dmg);
            fx.Hit(boss, dmg, HitStrength.Light);
            player.AddUlti(attackUlti);
            ui.Log($"{player.displayName} used Normal Attack  -{dmg} HP{(buffed ? " (ATK UP!)" : "")}");
        }));
    }

    public void OnHeavy()
    {
        if (State != BattleState.PlayerTurn || player.Stamina < heavyCost) return;
        State = BattleState.Busy;

        int dmg = ApplyBuff(heavyDmg, out bool buffed);
        player.UseStamina(heavyCost);
        fx.StaminaCost(player, heavyCost);

        StartCoroutine(PlayerStrike(heavyLunges, player.animHeavy, player.sfxHeavy, heavyHitDelay, () =>
        {
            boss.TakeDamage(dmg);
            fx.Hit(boss, dmg, HitStrength.Heavy);
            player.AddUlti(heavyUlti);
            ui.Log($"{player.displayName} used Heavy Attack  -{dmg} HP{(buffed ? " (ATK UP!)" : "")}");
        }));
    }

    public void OnRestore()
    {
        if (State != BattleState.PlayerTurn) return;
        State = BattleState.Busy;

        player.Act(player.animRestore, player.sfxRestore);
        player.AddStamina(restoreAmount);
        fx.Popup(player, $"+{restoreAmount} STM", new Color(1f, 0.85f, 0.2f));
        ui.Log($"{player.displayName} rested  STM +{restoreAmount}");
        StartCoroutine(EndPlayerTurn());
    }

    public void OnUlti()
    {
        if (State != BattleState.PlayerTurn || player.Ulti < player.maxUlti) return;
        State = BattleState.Busy;

        int dmg = ApplyBuff(ultiDmg, out bool buffed);
        player.ResetUlti();

        StartCoroutine(PlayerStrike(ultiLunges, player.animUlti, player.sfxUlti, ultiHitDelay, () =>
        {
            boss.TakeDamage(dmg);
            fx.Hit(boss, dmg, HitStrength.Ultimate);
            ui.Log($"{player.displayName} used ULTI!!  -{dmg} HP{(buffed ? " (ATK UP!)" : "")}");
        }));
    }

    public void OnGuard()
    {
        if (State != BattleState.PlayerTurn || player.Stamina < guardCost) return;
        State = BattleState.Busy;

        player.Act(player.animGuard, player.sfxGuard);
        player.SetGuarding(true);                       // คงท่า Guard จนบอสตีเสร็จ
        player.UseStamina(guardCost);
        fx.StaminaCost(player, guardCost);
        guarding = true;
        fx.Popup(player, "GUARD", new Color(0.4f, 0.8f, 1f));
        ui.Log($"{player.displayName} is guarding!  Damage -{Mathf.RoundToInt(guardReduction * 100)}% this turn");
        StartCoroutine(EndPlayerTurn());
    }

    // พุ่งเข้าหาบอส -> เล่นท่า -> รอเฟรมตี -> ลงดาเมจ -> รอท่าจบ -> วิ่งกลับ -> ต่อเทิร์นบอส
    IEnumerator PlayerStrike(bool lunge, string trigger, AudioClip sfx, float hitDelay, System.Action onHit)
    {
        State = BattleState.Busy;
        RefreshUI();

        if (lunge) yield return player.LungeTo(boss);

        player.Act(trigger, sfx);
        yield return new WaitForSeconds(hitDelay);

        onHit();
        RefreshUI();
        yield return new WaitForSeconds(recoverTime);

        if (lunge) yield return player.ReturnHome();

        yield return StartCoroutine(EndPlayerTurn(0.3f));
    }

    // ---------- Items ----------
    // ผูกกับ OnClick ของปุ่ม Item
    public void OnItemButton()
    {
        if (State != BattleState.PlayerTurn) return;
        if (ui.ItemsOpen) { ui.HideItems(); return; }
        ui.ShowItems(Inventory.All(true), OnUseItem);
    }

    bool CanUseItem(ItemData item, out string reason)
    {
        reason = "";
        switch (item.effect)
        {
            case ItemEffect.HealHP:
                if (player.HP >= player.maxHP) { reason = "HP is already full!"; return false; }
                break;
            case ItemEffect.RestoreStamina:
                if (player.Stamina >= player.maxStamina) { reason = "Stamina is already full!"; return false; }
                break;
            case ItemEffect.FillUlti:
                if (player.Ulti >= player.maxUlti) { reason = "ULTI is already full!"; return false; }
                break;
            case ItemEffect.DamageBuff:
                if (buffHitsLeft > 0) { reason = "ATK UP is already active!"; return false; }
                break;
            case ItemEffect.ExtraTurn:
                if (extraActions > 0) { reason = "Extra turn is already active!"; return false; }
                break;
        }
        return true;   // ใช้ไม่ได้เฉพาะกรณีไม่มีประโยชน์ (กันเสียของ/เสียเทิร์นฟรี)
    }

    // การใช้ไอเทมไม่เล่นอนิเมชันของสกิล (มีแค่เสียงกับตัวเลขลอย)
    // การใช้ไอเทมไม่เล่นอนิเมชันของสกิล (มีแค่เสียงกับตัวเลขลอย)
    void OnUseItem(ItemData item)
    {
        if (State != BattleState.PlayerTurn || item == null) return;
        if (itemUses >= maxItemUsesPerBattle) return;
        if (!item.CanUseInBattle) { ui.Log("Can't use this in battle!"); return; }
        if (!CanUseItem(item, out string reason)) { ui.Log(reason); return; }
        if (!Inventory.Remove(item)) return;

        itemUses++;
        ui.HideItems();

        bool endsTurn = itemsCostTurn;

        switch (item.effect)
        {
            case ItemEffect.HealHP:
                player.SetHP(player.HP + item.amount);
                fx.Popup(player, $"+{item.amount} HP", new Color(0.35f, 1f, 0.45f));
                break;
            case ItemEffect.RestoreStamina:
                player.AddStamina(item.amount);
                fx.Popup(player, $"+{item.amount} STM", new Color(1f, 0.85f, 0.2f));
                break;
            case ItemEffect.FillUlti:
                player.AddUlti(item.amount);
                fx.Popup(player, $"+{item.amount} ULTI", new Color(0.8f, 0.5f, 1f));
                break;
            case ItemEffect.DamageBoss:
                boss.TakeDamage(item.amount);
                fx.Hit(boss, item.amount, HitStrength.Heavy);
                break;
            case ItemEffect.DamageBuff:
                buffMultiplier = 1f + item.amount / 100f;
                buffHitsLeft = Mathf.Max(1, item.duration);
                fx.Popup(player, $"ATK +{item.amount}%", new Color(1f, 0.5f, 0.2f));
                break;
            case ItemEffect.ExtraTurn:
                extraActions += 1;
                endsTurn = false;                     // ไอเทมนี้ไม่เสียเทิร์นอยู่แล้ว
                fx.Popup(player, "EXTRA TURN!", new Color(0.4f, 1f, 1f));
                break;
        }

        ui.Log($"{player.displayName} used {item.itemName}  ({item.EffectText()})");

        // ไอเทมโจมตีฆ่าบอสได้ แม้ตั้งให้ใช้ฟรี ต้องส่งเข้าเช็คชนะ
        if (endsTurn || boss.IsDead)
        {
            State = BattleState.Busy;
            StartCoroutine(EndPlayerTurn());
        }
        else
        {
            RefreshUI();   // ยังเป็นเทิร์นเรา เลือกสกิลหรือไอเทมต่อได้เลย
        }
    }
    // ---------- Turn flow ----------
    IEnumerator EndPlayerTurn(float firstWait = 0.9f)
    {
        State = BattleState.Busy;
        RefreshUI();
        yield return new WaitForSeconds(firstWait);

        if (boss.IsDead) { Finish(BattleState.Won); yield break; }

        // มีเทิร์นพิเศษ: ข้ามการตอบโต้ของบอส ให้ผู้เล่นลงมืออีกครั้ง
        if (extraActions > 0)
        {
            extraActions--;
            State = BattleState.PlayerTurn;
            ui.Log("Extra turn! Act again!");
            RefreshUI();
            yield break;
        }

        yield return StartCoroutine(BossActionRoutine());
        RefreshUI();

        if (player.IsDead) { Finish(BattleState.Lost); yield break; }

        PickBossMove();
        State = BattleState.PlayerTurn;
        RefreshUI();
    }

    void PickBossMove()
    {
        // บอสชาร์จค้างอยู่ (เทิร์นก่อนใช้ Charge) -> ห้ามเลือก Charge ซ้ำ
        bool blockCharge = noConsecutiveCharge && bossCharged;

        int total = SumWeights(blockCharge);
        if (total <= 0)                    // ไม่เหลือท่าให้เลือก (เช่นมีแต่ท่า Charge) ให้เลือกแบบปกติ
        {
            blockCharge = false;
            total = SumWeights(false);
        }

        int r = Random.Range(0, Mathf.Max(1, total));
        foreach (var m in bossData.moves)
        {
            if (blockCharge && m.type == MoveType.Charge) continue;
            r -= Mathf.Max(0, m.weight);
            if (r < 0) { move = m; return; }
        }
        move = bossData.moves[0];
    }

    int SumWeights(bool excludeCharge)
    {
        int sum = 0;
        foreach (var m in bossData.moves)
        {
            if (excludeCharge && m.type == MoveType.Charge) continue;
            sum += Mathf.Max(0, m.weight);
        }
        return sum;
    }

    IEnumerator BossActionRoutine()
    {
        // ----- ชาร์จ -----
        if (move.type == MoveType.Charge)
        {
            bossCharged = true;
            guarding = false;
            player.SetGuarding(false);

            boss.Act(string.IsNullOrEmpty(move.animTrigger) ? boss.animCharge : move.animTrigger,
                     move.sfx != null ? move.sfx : boss.sfxCharge);
            boss.SetCharging(true);                     // คงท่าชาร์จจนกว่าจะตี
            fx.Popup(boss, "CHARGING!", new Color(1f, 0.5f, 0.1f));
            ui.Log($"{boss.displayName} is charging up! Next hit x{chargeMultiplier}");
            RefreshUI();
            yield return new WaitForSeconds(0.9f);
            yield break;
        }

        // ----- โจมตี -----
        int dmg = move.damage;
        bool wasCharged = bossCharged;
        if (bossCharged)
        {
            dmg *= chargeMultiplier;
            bossCharged = false;
            boss.SetCharging(false);
        }

        string blockText = "";
        if (guarding)
        {
            int blocked = Mathf.RoundToInt(dmg * guardReduction);
            dmg -= blocked;
            blockText = $" (Guard blocked {blocked})";
        }

        bool lunge = bossLunges;
        if (lunge) yield return boss.LungeTo(player);

        boss.Act(string.IsNullOrEmpty(move.animTrigger) ? boss.animAttack : move.animTrigger,
                 move.sfx != null ? move.sfx : boss.sfxAttack);
        yield return new WaitForSeconds(bossHitDelay);

        player.TakeDamage(dmg);                         // การ์ดอยู่ = ไม่เล่น Hurt
        fx.Hit(player, dmg, wasCharged ? HitStrength.Ultimate : move.strength, true);
        player.AddUlti(ultiGainWhenHit);
        ui.Log($"{boss.displayName} used {move.moveName}  You lose {dmg} HP{blockText} (ULTI +{ultiGainWhenHit})");
        RefreshUI();
        yield return new WaitForSeconds(recoverTime);

        if (lunge) yield return boss.ReturnHome();

        // บอสตีเสร็จ ค่อยปล่อยท่า Guard
        if (guarding)
        {
            guarding = false;
            if (!player.IsDead) player.SetGuarding(false);
        }
        yield return new WaitForSeconds(0.3f);
    }

    void Finish(BattleState result)
    {
        State = result;
        BattleContext.Result = result == BattleState.Won ? BattleResult.Won : BattleResult.Lost;
        BattleContext.PlayerHPLeft = player.HP;
        RefreshUI();

        if (result == BattleState.Won)
        {
            if (bossData.rewardCard != null)
                CardCollectionManager.AwardBossCard(bossData.rewardCard);

            GiveBossReward();
        }
        StartCoroutine(ReturnToMain());
    }

    void GiveBossReward()
    {
        if (bossData == null || bossData.rewardItem == null) return;

        string id = "bossreward_" + bossData.name;
        if (Inventory.HasCollected(id)) return;   // เคยได้ไปแล้ว ไม่ให้ซ้ำ

        int added = Inventory.Add(bossData.rewardItem, Mathf.Max(1, bossData.rewardAmount));
        if (added <= 0) { ui.Log("YOU WIN!\nBag is full - no reward"); return; }

        Inventory.MarkCollected(id);
        ui.Log($"YOU WIN!\nGot {bossData.rewardItem.itemName} x{added}");
    }

    IEnumerator ReturnToMain()
    {
        yield return new WaitForSeconds(endDelay);

        if (State == BattleState.Lost)
        {
            // แพ้ = เล่นใหม่ และคืนไอเทมให้เท่าก่อนเริ่มสู้
            Inventory.Restore(startInventory);
            if (showGameOverOnLoss) GameOverScene.Trigger(restartFromLevel1: true);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            yield break;
        }

        if (winPanel != null)
        {
            winPanel.transform.SetAsLastSibling();
            winPanel.SetActive(true);
            yield break;
        }

        // ชนะ = ไปต่อ (กลับซีนเกมหลัก) ไอเทมที่ใช้ไปแล้วหายถาวร
        string scene = !string.IsNullOrEmpty(BattleContext.ReturnScene) ? BattleContext.ReturnScene : fallbackReturnScene;
        if (!string.IsNullOrEmpty(scene)) SceneManager.LoadScene(scene);
    }

    // ---------- Feed UI ----------
    string IntentText()
    {
        if (move.type == MoveType.Charge)
            return $"NEXT: {move.moveName} (next hit x{chargeMultiplier})";
        int dmg = bossCharged ? move.damage * chargeMultiplier : move.damage;
        return $"NEXT: {move.moveName} {dmg} dmg";
    }

    string StatusText()
    {
        string s = "";
        if (buffHitsLeft > 0)
            s += $"ATK UP +{Mathf.RoundToInt((buffMultiplier - 1f) * 100f)}% ({buffHitsLeft})";
        if (extraActions > 0)
            s += (s.Length > 0 ? "   " : "") + "EXTRA TURN";
        return s;
    }

    void RefreshUI()
    {
        bool myTurn = State == BattleState.PlayerTurn;
        ui.Refresh(player, boss, IntentText(), State);
        ui.SetButtons(
            myTurn && player.Stamina >= attackCost,
            myTurn && player.Stamina >= heavyCost,
            myTurn,
            myTurn && player.Ulti >= player.maxUlti,
            myTurn && player.Stamina >= guardCost);

        ui.SetItemButton(myTurn && Inventory.UsableCount > 0 && itemUses < maxItemUsesPerBattle);
        ui.SetStatus(StatusText());
        if (!myTurn) ui.HideItems();
    }
}
