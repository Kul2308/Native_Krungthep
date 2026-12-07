using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

public enum SkillType { None, Attack, Heavy, Recovery, Ultimate, Defense, Custom }

public class SkillTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Text (แก้ได้ใน Inspector)")]
    public string skillName;                       // ว่าง = ใช้ชื่อเริ่มต้นจากโค้ด
    [TextArea(2, 6)] public string description;
    public bool showStats = true;                  // บรรทัด DMG / STM จากโค้ด

    [Header("Skill type")]
    public SkillType skillType = SkillType.Attack;
    public string customTypeLabel = "SPECIAL";     // ใช้เมื่อเลือก Custom
    public Color customTypeColor = Color.white;

    [Header("Font size (แยกกัน)")]
    public float nameSize = 28f;
    public float typeSize = 18f;
    public float typeGap = 12f;   // ระยะห่างระหว่างชื่อท่ากับประเภท
    public float statsSize = 20f;
    public float descSize = 20f;
    public Color nameColor = new Color(1f, 0.84f, 0.2f);

    [Header("Behaviour")]
    public float delay = 0.3f;                     // ชี้ค้างกี่วิถึงขึ้น (0 = ทันที)

    // BattleUI ใส่ให้ตอนเริ่มเกม ไม่ต้องแก้เอง
    [HideInInspector] public string autoName;
    [HideInInspector] public string stats;

    RectTransform rt;
    Coroutine routine;

    void Awake() => rt = (RectTransform)transform;

    void ResolveType(out string label, out Color color)
    {
        switch (skillType)
        {
            case SkillType.Attack: label = "ATTACK"; color = new Color(1f, 0.45f, 0.35f); break;
            case SkillType.Heavy: label = "HEAVY"; color = new Color(1f, 0.6f, 0.15f); break;
            case SkillType.Recovery: label = "RECOVERY"; color = new Color(0.4f, 0.9f, 0.5f); break;
            case SkillType.Ultimate: label = "ULTIMATE"; color = new Color(0.8f, 0.5f, 1f); break;
            case SkillType.Defense: label = "DEFENSE"; color = new Color(0.4f, 0.8f, 1f); break;
            case SkillType.Custom: label = customTypeLabel; color = customTypeColor; break;
            default: label = ""; color = Color.white; break;
        }
    }

    string BuildText()
    {
        string n = string.IsNullOrEmpty(skillName) ? autoName : skillName;
        ResolveType(out string typeLabel, out Color typeColor);
        var sb = new StringBuilder();

        // บรรทัดแรก: ชื่อท่า + ประเภท อยู่แถวเดียวกัน
        if (!string.IsNullOrEmpty(n))
            sb.Append($"<size={Mathf.RoundToInt(nameSize)}><color=#{ColorUtility.ToHtmlStringRGB(nameColor)}>{n}</color></size>");

        if (!string.IsNullOrEmpty(typeLabel))
        {
            if (sb.Length > 0) sb.Append($"<space={Mathf.RoundToInt(typeGap)}>");
            sb.Append($"<size={Mathf.RoundToInt(typeSize)}><color=#{ColorUtility.ToHtmlStringRGB(typeColor)}>[ {typeLabel} ]</color></size>");
        }

        if (showStats && !string.IsNullOrEmpty(stats))
            sb.Append($"\n<size={Mathf.RoundToInt(statsSize)}>{stats}</size>");

        if (!string.IsNullOrEmpty(description))
            sb.Append($"\n<size={Mathf.RoundToInt(descSize)}>{description}</size>");

        return sb.ToString();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowAfterDelay());
    }

    public void OnPointerExit(PointerEventData e) => Cancel();
    void OnDisable() => Cancel();

    IEnumerator ShowAfterDelay()
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        if (SkillTooltip.Instance != null) SkillTooltip.Instance.Show(BuildText(), rt);
    }

    void Cancel()
    {
        if (routine != null) { StopCoroutine(routine); routine = null; }
        if (SkillTooltip.Instance != null) SkillTooltip.Instance.Hide();
    }
}