using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public enum BattleState { PlayerTurn, Busy, Won, Lost }

public class BattleManager : MonoBehaviour
{
    [Header("References")]
    public Fighter player;
    public Fighter boss;
    public BattleUI ui;
    public HitEffects fx;

    [Header("Win Panel")]
    public GameObject winPanel;
    public TMP_Text winRewardText;

    [Header("Testing / fallback")]
    public BossData defaultBoss;          // ใช้ตอนเปิดซีนนี้ตรงๆ (ไม่ได้มาจากเกมหลัก)
    public string fallbackReturnScene;    // ว่างไว้ = สู้จบแล้วค้างอยู่หน้าเดิม
    public float endDelay = 2f;           // รอกี่วิหลังจบก่อนกลับเกมหลัก
    public ItemData[] testItems;          // ใส่ไอเทมทดสอบ (ใช้เมื่อกระเป๋าว่าง เช่นเปิดซีนนี้ตรงๆ)

    [Header("Player skill values (tune balance here)")]
    public int attackCost = 10; public int attackDmg = 10; public int attackUlti = 15;
    public int heavyCost = 30; public int heavyDmg = 28; public int heavyUlti = 25;
    public int restoreAmount = 40;
    public int ultiDmg = 60;
    public int guardCost = 10;
    [Range(0f, 1f)] public float guardReduction = 0.6f;

    [Header("Items")]
    public int maxItemUsesPerBattle = 3;  // ใช้ได้กี่ครั้งต่อด่าน

    [Header("Boss shared values")]
    public int ultiGainWhenHit = 10;
    public int chargeMultiplier = 2;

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

    string winMessage = "";
    bool leavingScene;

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

        if (BattleContext.PlayerStartHP >= 0) {
            player.SetHP(BattleContext.PlayerStartHP);
        }
        else if (ChaseGameManager.StartingHpMultiplier < 1.0f) {
            int startHP = Mathf.Max(1, Mathf.RoundToInt(player.maxHP * ChaseGameManager.StartingHpMultiplier));
            player.SetHP(startHP);
        }

        if (BattleContext.PendingQuizUltiBonus > 0)
        {
            player.AddUlti(BattleContext.PendingQuizUltiBonus);
            BattleContext.PendingQuizUltiBonus = 0;
        }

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
        int dmg = ApplyBuff(attackDmg, out bool buffed);
        player.Act(player.animAttack, player.sfxAttack);
        player.UseStamina(attackCost);
        fx.StaminaCost(player, attackCost);
        boss.TakeDamage(dmg);
        fx.Hit(boss, dmg, HitStrength.Light);
        player.AddUlti(attackUlti);
        ui.Log($"{player.displayName} used Normal Attack  -{dmg} HP{(buffed ? " (ATK UP!)" : "")}");
        StartCoroutine(EndPlayerTurn());
    }

    public void OnHeavy()
    {
        if (State != BattleState.PlayerTurn || player.Stamina < heavyCost) return;
        int dmg = ApplyBuff(heavyDmg, out bool buffed);
        player.Act(player.animHeavy, player.sfxHeavy);
        player.UseStamina(heavyCost);
        fx.StaminaCost(player, heavyCost);
        boss.TakeDamage(dmg);
        fx.Hit(boss, dmg, HitStrength.Heavy);
        player.AddUlti(heavyUlti);
        ui.Log($"{player.displayName} used Heavy Attack  -{dmg} HP{(buffed ? " (ATK UP!)" : "")}");
        StartCoroutine(EndPlayerTurn());
    }

    public void OnRestore()
    {
        if (State != BattleState.PlayerTurn) return;
        player.Act(player.animRestore, player.sfxRestore);
        player.AddStamina(restoreAmount);
        fx.Popup(player, $"+{restoreAmount} STM", new Color(1f, 0.85f, 0.2f));
        ui.Log($"{player.displayName} rested  STM +{restoreAmount}");
        StartCoroutine(EndPlayerTurn());
    }

    public void OnUlti()
    {
        if (State != BattleState.PlayerTurn || player.Ulti < player.maxUlti) return;
        int dmg = ApplyBuff(ultiDmg, out bool buffed);
        player.Act(player.animUlti, player.sfxUlti);
        player.ResetUlti();
        boss.TakeDamage(dmg);
        fx.Hit(boss, dmg, HitStrength.Ultimate);
        ui.Log($"{player.displayName} used ULTI!!  -{dmg} HP{(buffed ? " (ATK UP!)" : "")}");
        StartCoroutine(EndPlayerTurn());
    }

    public void OnGuard()
    {
        if (State != BattleState.PlayerTurn || player.Stamina < guardCost) return;
        player.Act(player.animGuard, player.sfxGuard);
        player.UseStamina(guardCost);
        fx.StaminaCost(player, guardCost);
        guarding = true;
        fx.Popup(player, "GUARD", new Color(0.4f, 0.8f, 1f));
        ui.Log($"{player.displayName} is guarding!  Damage -{Mathf.RoundToInt(guardReduction * 100)}% this turn");
        StartCoroutine(EndPlayerTurn());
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

    void OnUseItem(ItemData item)
    {
        if (State != BattleState.PlayerTurn || item == null) return;
        if (itemUses >= maxItemUsesPerBattle) return;
        if (!item.CanUseInBattle) { ui.Log("Can't use this in battle!"); return; }
        if (!CanUseItem(item, out string reason)) { ui.Log(reason); return; }
        if (!Inventory.Remove(item)) return;

        itemUses++;
        ui.HideItems();
        player.PlaySfx(item.sfx != null ? item.sfx : player.sfxRestore);

        bool endsTurn = true;

        switch (item.effect)
        {
            case ItemEffect.HealHP:
                player.Act(player.animRestore, null);
                player.SetHP(player.HP + item.amount);
                fx.Popup(player, $"+{item.amount} HP", new Color(0.35f, 1f, 0.45f));
                break;
            case ItemEffect.RestoreStamina:
                player.Act(player.animRestore, null);
                player.AddStamina(item.amount);
                fx.Popup(player, $"+{item.amount} STM", new Color(1f, 0.85f, 0.2f));
                break;
            case ItemEffect.FillUlti:
                player.Act(player.animRestore, null);
                player.AddUlti(item.amount);
                fx.Popup(player, $"+{item.amount} ULTI", new Color(0.8f, 0.5f, 1f));
                break;
            case ItemEffect.DamageBoss:
                player.Act(player.animAttack, null);
                boss.TakeDamage(item.amount);
                fx.Hit(boss, item.amount, HitStrength.Heavy);
                break;
            case ItemEffect.DamageBuff:
                player.Act(player.animRestore, null);
                buffMultiplier = 1f + item.amount / 100f;
                buffHitsLeft = Mathf.Max(1, item.duration);
                fx.Popup(player, $"ATK +{item.amount}%", new Color(1f, 0.5f, 0.2f));
                break;
            case ItemEffect.ExtraTurn:
                player.Act(player.animRestore, null);
                extraActions += 1;
                endsTurn = false;                     // ไม่เสียเทิร์น: เลือกสกิลต่อได้เลย
                fx.Popup(player, "EXTRA TURN!", new Color(0.4f, 1f, 1f));
                break;
        }

        ui.Log($"{player.displayName} used {item.itemName}  ({item.EffectText()})");

        if (endsTurn) StartCoroutine(EndPlayerTurn());
        else RefreshUI();
    }

    // ---------- Turn flow ----------
    IEnumerator EndPlayerTurn()
    {
        State = BattleState.Busy;
        RefreshUI();
        yield return new WaitForSeconds(0.9f);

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

        DoBossAction();
        RefreshUI();
        yield return new WaitForSeconds(0.9f);

        if (player.IsDead) { Finish(BattleState.Lost); yield break; }

        PickBossMove();
        State = BattleState.PlayerTurn;
        RefreshUI();
    }

    void PickBossMove()
    {
        int total = 0;
        foreach (var m in bossData.moves) total += Mathf.Max(0, m.weight);
        int r = Random.Range(0, total);
        foreach (var m in bossData.moves)
        {
            r -= Mathf.Max(0, m.weight);
            if (r < 0) { move = m; return; }
        }
        move = bossData.moves[0];
    }

    void DoBossAction()
    {
        if (move.type == MoveType.Charge)
        {
            bossCharged = true;
            guarding = false;
            boss.Act(string.IsNullOrEmpty(move.animTrigger) ? boss.animCharge : move.animTrigger,
                     move.sfx != null ? move.sfx : boss.sfxCharge);
            fx.Popup(boss, "CHARGING!", new Color(1f, 0.5f, 0.1f));
            ui.Log($"{boss.displayName} is charging up! Next hit x{chargeMultiplier}");
            return;
        }

        int dmg = move.damage;
        bool wasCharged = bossCharged;
        if (bossCharged) { dmg *= chargeMultiplier; bossCharged = false; }

        string blockText = "";
        if (guarding)
        {
            int blocked = Mathf.RoundToInt(dmg * guardReduction);
            dmg -= blocked;
            blockText = $" (Guard blocked {blocked})";
            guarding = false;
        }

        boss.Act(string.IsNullOrEmpty(move.animTrigger) ? boss.animAttack : move.animTrigger,
                 move.sfx != null ? move.sfx : boss.sfxAttack);
        player.TakeDamage(dmg);
        fx.Hit(player, dmg, wasCharged ? HitStrength.Ultimate : move.strength, true);
        player.AddUlti(ultiGainWhenHit);
        ui.Log($"{boss.displayName} used {move.moveName}  You lose {dmg} HP{blockText} (ULTI +{ultiGainWhenHit})");
    }

    void Finish(BattleState result)
    {
        State = result;
        BattleContext.Result = result == BattleState.Won ? BattleResult.Won : BattleResult.Lost;
        BattleContext.PlayerHPLeft = player.HP;
        RefreshUI();

        if (result == BattleState.Won) GiveBossReward();
        StartCoroutine(ReturnToMain());
    }

    void GiveBossReward()
    {
        winMessage = "";
        if (bossData == null) return;

        if (bossData.rewardItem != null)
        {
            string id = "bossreward_" + bossData.name;
            if (!Inventory.HasCollected(id))
            {
                int added = Inventory.Add(bossData.rewardItem, Mathf.Max(1, bossData.rewardAmount));
                if (added <= 0)
                    winMessage = "Bag is full - no item reward";
                else
                {
                    Inventory.MarkCollected(id);
                    winMessage = $"Got {bossData.rewardItem.itemName} x{added}";
                }
            }
        }

        if (bossData.rewardCard != null && CardCollectionManager.Instance != null)
        {
            bool isNewCard = !CardCollectionManager.Instance.unlockedCards.Contains(bossData.rewardCard);
            CardCollectionManager.Instance.UnlockCard(bossData.rewardCard);
            if (isNewCard)
            {
                if (GameplayAudioManager.Instance != null)
                    GameplayAudioManager.Instance.PlayPickup();
                AppendWinMessage($"Card unlocked: {bossData.rewardCard.cardID}");
            }
        }

        if (!string.IsNullOrEmpty(winMessage))
            ui.Log($"YOU WIN!\n{winMessage}");
    }

    IEnumerator ReturnToMain()
    {
        yield return new WaitForSeconds(endDelay);

        if (State == BattleState.Lost)
        {
            // แพ้ = เล่นใหม่ และคืนไอเทมให้เท่าก่อนเริ่มสู้
            Inventory.Restore(startInventory);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            yield break;
        }

        ShowWinPanel();
    }

    void AppendWinMessage(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        winMessage = string.IsNullOrEmpty(winMessage) ? message : winMessage + "\n" + message;
    }

    void ShowWinPanel()
    {
        if (winPanel == null)
        {
            OnWinContinue();
            return;
        }

        if (winRewardText != null)
        {
            winRewardText.text = winMessage;
            winRewardText.gameObject.SetActive(!string.IsNullOrEmpty(winMessage));
        }
        winPanel.SetActive(true);
    }

    public void OnWinContinue()
    {
        if (leavingScene) return;
        leavingScene = true;

        string scene = !string.IsNullOrEmpty(BattleContext.ReturnScene) ? BattleContext.ReturnScene : fallbackReturnScene;
        if (!string.IsNullOrEmpty(scene)) SceneManager.LoadScene(scene);
        else leavingScene = false;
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
