using System.Collections;
using UnityEngine;

// ติดที่ตัวผู้เล่นและบอส เก็บค่า HP / Stamina / Ulti + เล่นอนิเมชัน/เสียง + พุ่งเข้าหาเป้า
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
    public string animGuardHit = "";                  // (ไม่บังคับ) Trigger ตอนโดนตีขณะการ์ด ว่าง = ไม่เล่น
    public bool warnMissingTrigger = true;            // เตือนใน Console ถ้า Animator ไม่มี Trigger ชื่อนั้น

    [Header("Animation (ชื่อ Bool ใน Animator สำหรับคงท่า, ไม่มีก็ข้าม)")]
    public string boolGuard = "Guarding";
    public string boolCharge = "Charging";

    [Header("SFX (เว้นว่าง = ไม่เล่น)")]
    public AudioSource audioSource;
    public AudioClip sfxAttack, sfxHeavy, sfxRestore, sfxUlti, sfxGuard, sfxCharge, sfxHurt, sfxDie;
    public AudioClip sfxGuardHit;                     // ว่าง = ใช้เสียง Hurt

    [Header("Lunge (พุ่งเข้าหาเป้าตอนตี)")]
    public float lungeStopDistance = 2f;              // หยุดห่างจากเป้ากี่หน่วย world
    public float lungeApproachTime = 0.25f;
    public float lungeReturnTime = 0.2f;

    [Header("Popup")]
    public Transform popupAnchor;                     // (ไม่บังคับ) จุดที่ตัวเลขลอยออกมา วาง Empty ไว้เหนือหัว
    public float popupYOffset = 0f;     // ชดเชยความสูงของตัวเลข (หน่วย world) ลบ = ต่ำลง
    public int HP { get; private set; }
    public int Stamina { get; private set; }
    public int Ulti { get; private set; }
    public bool IsDead => HP <= 0;
    public bool IsGuarding { get; private set; }
    public Vector3 HomePos { get; private set; }

    void Awake()
    {
        HP = maxHP;
        Stamina = maxStamina;
        Ulti = 0;
        HomePos = transform.position;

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

        if (HP <= 0)
        {
            Act(animDie, sfxDie);
        }
        else if (IsGuarding)
        {
            // การ์ดอยู่: คงท่า Guard ไว้ ไม่เล่น Hurt
            PlayAnim(animGuardHit);
            PlaySfx(sfxGuardHit != null ? sfxGuardHit : sfxHurt);
        }
        else
        {
            Act(animHurt, sfxHurt);
        }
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
        if (string.IsNullOrEmpty(trigger)) return;

        if (!HasParam(trigger, AnimatorControllerParameterType.Trigger))
        {
            if (warnMissingTrigger)
                Debug.LogWarning($"[Fighter] '{name}': Animator ไม่มี Trigger ชื่อ '{trigger}' " +
                                 "(เช็คการสะกด/ตัวใหญ่เล็ก และว่าใช้ Controller ตัวที่ถูก)", this);
            return;
        }
        animator.SetTrigger(trigger);
    }

    public void SetGuarding(bool on)
    {
        IsGuarding = on;
        SetBool(boolGuard, on);
    }

    public void SetCharging(bool on) => SetBool(boolCharge, on);

    void SetBool(string param, bool value)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (string.IsNullOrEmpty(param) || !HasParam(param, AnimatorControllerParameterType.Bool)) return;
        animator.SetBool(param, value);
    }

    bool HasParam(string paramName, AnimatorControllerParameterType type)
    {
        foreach (var p in animator.parameters)
            if (p.type == type && p.name == paramName) return true;
        return false;
    }

    // ---------- Lunge ----------
    // พุ่งเข้าหาเป้า (เฉพาะแกน X) แล้วหยุดห่างตาม lungeStopDistance
    public IEnumerator LungeTo(Fighter target)
    {
        Vector3 dir = target.HomePos - HomePos;
        dir.y = 0f; dir.z = 0f;
        float dist = dir.magnitude;
        if (dist < 0.0001f) yield break;
        dir /= dist;

        float travel = Mathf.Max(0f, dist - lungeStopDistance);
        Vector3 stop = HomePos + dir * travel;
        yield return MoveTo(stop, lungeApproachTime);
    }

    public IEnumerator ReturnHome() => MoveTo(HomePos, lungeReturnTime);

    IEnumerator MoveTo(Vector3 dest, float time)
    {
        Vector3 from = transform.position;
        if (time <= 0f) { transform.position = dest; yield break; }

        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / time));
            transform.position = Vector3.Lerp(from, dest, k);
            yield return null;
        }
        transform.position = dest;
    }
}