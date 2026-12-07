using UnityEngine;
using UnityEngine.UI;

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float jumpStaminaCost = 5f;   // stamina lost per jump
    public float staminaRegen = 0f;      // 0 = no auto refill (only items restore it)
    public float drainPerSecond = 1f;    // constant drain once draining starts
    public bool drainOnStart = false;    // keep false, call StartDraining() after tutorial
    public Image staminaFill;

    public event System.Action OnEmpty;  // hook game over here

    float stamina;
    bool draining;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        stamina = maxStamina;
        draining = drainOnStart;
        UpdateUI();
    }

    void Update()
    {
        float delta = 0f;
        if (draining) delta -= drainPerSecond * Time.deltaTime;
        if (staminaRegen > 0f) delta += staminaRegen * Time.deltaTime;

        if (delta != 0f)
        {
            stamina = Mathf.Clamp(stamina + delta, 0f, maxStamina);
            UpdateUI();

            if (draining && stamina <= 0f)
            {
                draining = false;
                OnEmpty?.Invoke();
            }
        }
    }

    public void StartDraining() { draining = true; }
    public void StopDraining() { draining = false; }

    // Pick up an item -> call this (also selectable in a UnityEvent, enter 10)
    public void Add(float amount)
    {
        stamina = Mathf.Min(maxStamina, stamina + amount);
        UpdateUI();
    }

    // Call this when the player jumps. Returns false if not enough stamina.
    public bool TryJump()
    {
        return UseStamina(jumpStaminaCost);
    }

    public bool UseStamina(float amount)
    {
        if (stamina < amount) return false;
        stamina -= amount;
        UpdateUI();
        return true;
    }

    void UpdateUI()
    {
        if (staminaFill != null) staminaFill.fillAmount = stamina / maxStamina;
    }
}