using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BattleUI : MonoBehaviour
{
    [Header("Player bars (bottom left)")]
    public Slider playerHP;
    public Slider playerStamina;
    public Slider playerUlti;

    [Header("Boss (top center)")]
    public TMP_Text bossName;
    public Slider bossHP;
    public TMP_Text intentText;

    [Header("Center text (battle log + win/lose)")]
    public TMP_Text resultText;

    [Header("Skill buttons")]
    public Button attackButton;
    public Button heavyButton;
    public Button restoreButton;
    public Button ultiButton;
    public Button guardButton;

    [Header("Skill tooltips (ลำดับ: Attack, Heavy, Restore, Ulti, Guard)")]
    public SkillTooltipTrigger[] skillTips;

    [Header("Items")]
    public Button itemButton;           // ปุ่ม Item (OnClick -> BattleManager.OnItemButton)
    public GameObject itemPanel;        // แผงรายการ (ปิดไว้ตอนเริ่ม)
    public ItemGrid itemGrid;           // ItemGrid ที่ติดบนแผงนี้

    [Header("Status (ATK UP / EXTRA TURN)")]
    public TMP_Text statusText;         // ว่างได้

    [Header("Font")]
    public TMP_FontAsset pixelFont;     // ว่างไว้ = ใช้ฟอนต์เดิม

    [Header("Bar text")]
    public float barFontSize = 24f;     // ใช้พหุคูณของขนาดต้นฉบับฟอนต์
    public Color barTextColor = Color.white;
    public Color barOutlineColor = Color.black;
    public float barOutlineSize = 3f;   // ใช้เลขเต็ม 2, 3, 4
    public bool darkenBarBackground = true;
    public Color barBackColor = new Color(0.12f, 0.12f, 0.16f, 1f);

    [Header("Label outline (ชื่อบอส / NEXT MOVE)")]
    public Color labelOutlineColor = Color.black;
    public float labelOutlineSize = 3f;   // ใช้เลขเต็ม 2, 3, 4 (0 = ไม่มีขอบ)

    TMP_Text hpLabel, stmLabel, ultiLabel, bossHpLabel;

    void Awake()
    {
        hpLabel = SetupBar(playerHP, new Color(0.25f, 0.8f, 0.3f));
        stmLabel = SetupBar(playerStamina, new Color(0.9882f, 0.6745f, 0.0f, 1.0f));
        ultiLabel = SetupBar(playerUlti, new Color(0.7f, 0.3f, 0.9f));
        bossHpLabel = SetupBar(bossHP, new Color(0.85f, 0.15f, 0.15f));

        // ตั้งฟอนต์ก่อน แล้วค่อยใส่ขอบ (ขอบก๊อปฟอนต์จากตัวหลัก)
        if (pixelFont != null)
        {
            if (bossName) bossName.font = pixelFont;
            if (intentText) intentText.font = pixelFont;
            if (resultText) resultText.font = pixelFont;
            if (statusText) statusText.font = pixelFont;
        }

        if (bossName) ApplyPixelOutline(bossName, labelOutlineColor, labelOutlineSize);
        if (intentText) ApplyPixelOutline(intentText, labelOutlineColor, labelOutlineSize);
        if (statusText) ApplyPixelOutline(statusText, labelOutlineColor, labelOutlineSize);

        if (itemPanel) itemPanel.SetActive(false);
    }

    TMP_Text SetupBar(Slider s, Color fillColor)
    {
        s.interactable = false;
        if (s.handleRect != null) s.handleRect.gameObject.SetActive(false);
        if (s.fillRect != null) s.fillRect.GetComponent<Image>().color = fillColor;

        var t = s.GetComponentInChildren<TMP_Text>();
        if (t == null)
        {
            var go = new GameObject("ValueLabel", typeof(RectTransform));
            go.transform.SetParent(s.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            t = go.AddComponent<TextMeshProUGUI>();
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
        }

        if (pixelFont != null) t.font = pixelFont;

        t.enableAutoSizing = false;
        t.fontSize = barFontSize;
        t.fontStyle = FontStyles.Normal;
        t.outlineWidth = 0f;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.color = barTextColor;

        ApplyPixelOutline(t, barOutlineColor, barOutlineSize);

        if (darkenBarBackground)
        {
            var bg = s.transform.Find("Background");
            if (bg != null)
            {
                var img = bg.GetComponent<Image>();
                if (img != null) img.color = barBackColor;
            }
        }
        return t;
    }

    void ApplyPixelOutline(TMP_Text t, Color color, float size)
    {
        foreach (var old in t.GetComponents<Outline>()) Destroy(old);
        foreach (var old in t.GetComponents<Shadow>()) Destroy(old);

        var po = t.GetComponent<PixelOutline>();
        if (po == null) po = t.gameObject.AddComponent<PixelOutline>();
        po.Build(color, size);
    }

    public void Refresh(Fighter player, Fighter boss, string intent, BattleState state)
    {
        playerHP.maxValue = player.maxHP; playerHP.value = player.HP;
        playerStamina.maxValue = player.maxStamina; playerStamina.value = player.Stamina;
        playerUlti.maxValue = player.maxUlti; playerUlti.value = player.Ulti;
        bossHP.maxValue = boss.maxHP; bossHP.value = boss.HP;

        hpLabel.text = $"HP {player.HP}/{player.maxHP}";
        stmLabel.text = $"STM {player.Stamina}/{player.maxStamina}";
        ultiLabel.text = player.Ulti >= player.maxUlti ? "ULTI READY!" : $"ULTI {player.Ulti}/{player.maxUlti}";
        bossHpLabel.text = $"{boss.HP}/{boss.maxHP}";

        bossName.text = boss.displayName;
        intentText.text = intent;

        if (state == BattleState.Won) resultText.text = "YOU WIN!";
        else if (state == BattleState.Lost) resultText.text = "YOU LOSE... Try again!";
    }

    public void Log(string message) => resultText.text = message;

    public void SetStatus(string s)
    {
        if (statusText != null) statusText.text = s;
    }

    public void SetButtons(bool attack, bool heavy, bool restore, bool ulti, bool guard)
    {
        attackButton.interactable = attack;
        heavyButton.interactable = heavy;
        restoreButton.interactable = restore;
        ultiButton.interactable = ulti;
        guardButton.interactable = guard;
    }

    public void SetSkillLabels(string attack, string heavy, string restore, string ulti, string guard)
    {
        string[] t = { attack, heavy, restore, ulti, guard };
        for (int i = 0; i < skillTips.Length && i < t.Length; i++)
        {
            if (skillTips[i] == null) continue;
            int nl = t[i].IndexOf('\n');
            skillTips[i].autoName = nl >= 0 ? t[i].Substring(0, nl) : t[i];
            skillTips[i].stats = nl >= 0 ? t[i].Substring(nl + 1) : "";
        }
    }

    // ---------- Items ----------
    public void SetItemButton(bool on)
    {
        if (itemButton != null) itemButton.interactable = on;
    }

    public bool ItemsOpen => itemPanel != null && itemPanel.activeSelf;

    public void HideItems()
    {
        if (itemPanel != null) itemPanel.SetActive(false);
    }

    public void ShowItems(List<KeyValuePair<ItemData, int>> list, Action<ItemData> onPick)
    {
        if (itemPanel == null) return;
        itemPanel.SetActive(true);
        if (itemGrid == null) return;

        if (pixelFont != null) itemGrid.pixelFont = pixelFont;
        itemGrid.Show(list, onPick);
    }
}