using UnityEngine;

// ติดที่ตัวผู้เล่นและบอส เก็บค่า HP / Stamina / Ulti + เล่นอนิเมชัน/เสียง
public class Fighter : MonoBehaviour
{
    public string displayName = "Uncle";
    public int maxHP = 100;
    public int maxStamina = 100;
    public int maxUlti = 100;

    [Header("Animation (ชื่อ Trigger ใน Animator, เว้นว่าง = ไม่เล่น)")]
    public Animator animator;
    public string animAttack = "Attack";
    public string animHeavy = "Heavy";
    public string animRestore = "Restore";
    public string animUlti = "Ulti";
    public string animGuard = "Guard";
    public string animCharge = "Charge";
    public string animHurt = "Hurt";
    public string animDie = "Die";

    [Header("SFX (เว้นว่าง = ไม่เล่น)")]
    public AudioSource audioSource;
    public AudioClip sfxAttack, sfxHeavy, sfxRestore, sfxUlti, sfxGuard, sfxCharge, sfxHurt, sfxDie;

    public int HP { get; private set; }
    public int Stamina { get; private set; }
    public int Ulti { get; private set; }
    public bool IsDead => HP <= 0;

    void Awake()
    {
        HP = maxHP;
        Stamina = maxStamina;
        Ulti = 0;

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
    }

    public void Setup(string name, int newMaxHP)
    {
        displayName = name;
        maxHP = newMaxHP;
        HP = maxHP;
    }

    public void SetHP(int value) => HP = Mathf.Clamp(value, 0, maxHP);

    public void TakeDamage(int amount)
    {
        HP = Mathf.Max(0, HP - amount);
        if (amount <= 0) return;
        if (HP <= 0) Act(animDie, sfxDie);
        else Act(animHurt, sfxHurt);
    }

    public void UseStamina(int amount) => Stamina = Mathf.Max(0, Stamina - amount);
    public void AddStamina(int amount) => Stamina = Mathf.Min(maxStamina, Stamina + amount);
    public void AddUlti(int amount) => Ulti = Mathf.Min(maxUlti, Ulti + amount);
    public void ResetUlti() => Ulti = 0;

    // ---------- Anim / SFX ----------
    public void Act(string trigger, AudioClip clip) { PlayAnim(trigger); PlaySfx(clip); }

    public void PlaySfx(AudioClip clip)
    {
        if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
    }

    public void PlayAnim(string trigger)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (string.IsNullOrEmpty(trigger) || !HasTrigger(trigger)) return;   // ไม่มี parameter = ข้าม ไม่เด้ง warning
        animator.SetTrigger(trigger);
    }

    bool HasTrigger(string name)
    {
        foreach (var p in animator.parameters)
            if (p.type == AnimatorControllerParameterType.Trigger && p.name == name) return true;
        return false;
    }
}