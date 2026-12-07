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

    [Header("Font")]
    public TMP_FontAsset pixelFont;   // ว่างไว้ = ใช้ฟอนต์เดิม

    [Header("Bar text")]
    public float barFontSize = 24f;   // ขนาดตายตัว ใช้พหุคูณของขนาดต้นฉบับฟอนต์ (เช่น 8 -> 16, 24, 32)
    public Color barTextColor = Color.white;
    public Color barOutlineColor = Color.black;
    public float barOutlineSize = 3f;       // ใช้เลขเต็ม 2, 3, 4 ให้คมแบบพิกเซล
    public bool darkenBarBackground = true;
    public Color barBackColor = new Color(0.12f, 0.12f, 0.16f, 1f);

    TMP_Text hpLabel, stmLabel, ultiLabel, bossHpLabel;

    static readonly Vector2[] outlineDirs =
    {
        new Vector2( 1,  0), new Vector2(-1,  0), new Vector2( 0,  1), new Vector2( 0, -1),
        new Vector2( 1,  1), new Vector2( 1, -1), new Vector2(-1,  1), new Vector2(-1, -1)
    };

    void Awake()
    {
        hpLabel = SetupBar(playerHP, new Color(0.25f, 0.8f, 0.3f));
        stmLabel = SetupBar(playerStamina, new Color(0.9882f, 0.6745f, 0.0f, 1.0f));
        ultiLabel = SetupBar(playerUlti, new Color(0.7f, 0.3f, 0.9f));
        bossHpLabel = SetupBar(bossHP, new Color(0.85f, 0.15f, 0.15f));

        if (pixelFont != null)
        {
            if (bossName) bossName.font = pixelFont;
            if (intentText) intentText.font = pixelFont;
            if (resultText) resultText.font = pixelFont;
            if (bossName) ApplyPixelOutline(bossName, barOutlineColor, barOutlineSize);
            if (intentText) ApplyPixelOutline(intentText, barOutlineColor, barOutlineSize);
            if (resultText) ApplyPixelOutline(resultText, barOutlineColor, barOutlineSize);
        }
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

        // ขนาดตายตัว ไม่หนา ไม่ใช้ขอบของ TMP (ใช้ขอบพิกเซลด้านล่างแทน)
        t.enableAutoSizing = false;
        t.fontSize = barFontSize;
        t.fontStyle = FontStyles.Normal;
        t.outlineWidth = 0f;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.color = barTextColor;

        ApplyPixelOutline(t, barOutlineColor, barOutlineSize);

        // ทำพื้นหลังหลอดให้เข้มขึ้น ตัวหนังสือจะได้อ่านง่าย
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

    // ขอบพิกเซลแบบ 8 ทิศ: เพิ่มความหนาได้โดยขอบไม่ขาด
    void ApplyPixelOutline(TMP_Text t, Color color, float size)
    {
        // ล้างของเก่าที่ใช้ไม่ได้กับ TMP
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

        hpLabel.text = $"HP {player.HP} / {player.maxHP}";
        stmLabel.text = $"STM {player.Stamina} / {player.maxStamina}";
        ultiLabel.text = player.Ulti >= player.maxUlti ? "ULTIMATE READY!" : $"ULTIMATE {player.Ulti} / {player.maxUlti}";
        bossHpLabel.text = $"{boss.HP} / {boss.maxHP}";

        bossName.text = boss.displayName;
        intentText.text = intent;

        if (state == BattleState.Won) resultText.text = "YOU WIN!";
        else if (state == BattleState.Lost) resultText.text = "YOU LOSE... Try again!";
    }

    public void Log(string message) => resultText.text = message;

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
}