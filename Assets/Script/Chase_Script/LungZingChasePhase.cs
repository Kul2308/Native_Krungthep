using System.Collections;
using UnityEngine;

public class LungZingChasePhase : MonoBehaviour
{
    [Header("Movement & Jump")]
    public float runSpeed = 8f;
    public float jumpForce = 13f;

    [Header("Variable Jump & Fast Fall")]
    [Tooltip("ตัวคูณตัดแรงส่งขึ้นเมื่อปล่อยปุ่มกระโดดก่อนถึงจุดสูงสุด (0.4 - 0.6 กำลังดี)")]
    [Range(0.1f, 1f)]
    public float jumpCutMultiplier = 0.5f;
    [Tooltip("ความเร็วในการพุ่งลงพื้นเมื่อกด S หรือลูกศรลงกลางอากาศ")]
    public float fastFallSpeed = 22f;
    [Tooltip("แรงโน้มถ่วงปกติตอนร่วงลงพื้น (ช่วยให้โดดแล้วไม่ลอยอืด)")]
    public float fallGravityMultiplier = 2.2f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Hit & Invincibility")]
    public float invincibilityDuration = 1.2f;
    public float blinkInterval = 0.1f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;

    private bool isGrounded;
    private bool isFastFalling;
    private float defaultGravityScale;
    private string currentAnimState;

    public bool IsInvincible { get; private set; }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        defaultGravityScale = rb.gravityScale;
    }

    void Update()
    {
        // เช็กว่าเท้าแตะพื้นไหม
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        }

        if (isGrounded)
        {
            isFastFalling = false;
        }

        // 1. กด Space เพื่อกระโดด (รองรับทั้ง Space, W, และลูกศรขึ้น)
        bool jumpPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        bool jumpReleased = Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.W) || Input.GetKeyUp(KeyCode.UpArrow);

        if (jumpPressed && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isGrounded = false;
            isFastFalling = false;
            if (GameplayAudioManager.Instance != null)
                GameplayAudioManager.Instance.PlayChaseJump();
        }

        // 2. Variable Jump: กดค้างโดดสูง / ปล่อยเร็วโดดเตี้ย
        if (jumpReleased && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
        }

        // 3. Fast Fall: อยู่กลางอากาศแล้วกด S หรือ Down Arrow ให้พุ่งดิ่งลงพื้นทันที
        bool downPressed = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
        if (!isGrounded && downPressed && !isFastFalling)
        {
            isFastFalling = true;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -fastFallSpeed);
        }

        // อัปเดตท่า Animation ตามสถานะพื้น/กลางอากาศ
        if (isGrounded)
        {
            ChangeAnimationState("PlayerWalk");
        }
        else
        {
            ChangeAnimationState("PlayerJump");
        }
    }

    void ChangeAnimationState(string newState)
    {
        if (currentAnimState == newState) return;
        if (anim != null) anim.Play(newState);
        currentAnimState = newState;
    }

    void FixedUpdate()
    {
        float targetY = rb.linearVelocity.y;

        if (isFastFalling)
        {
            targetY = -fastFallSpeed;
            rb.gravityScale = defaultGravityScale;
        }
        else if (rb.linearVelocity.y < 0f)
        {
            rb.gravityScale = defaultGravityScale * fallGravityMultiplier;
        }
        else
        {
            rb.gravityScale = defaultGravityScale;
        }

        rb.linearVelocity = new Vector2(runSpeed, targetY);
    }

    public void TriggerHitInvincibility()
    {
        if (!IsInvincible)
        {
            StartCoroutine(InvincibilityBlinkRoutine());
        }
    }

    private IEnumerator InvincibilityBlinkRoutine()
    {
        IsInvincible = true;
        float elapsed = 0f;

        while (elapsed < invincibilityDuration)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        if (spriteRenderer != null) spriteRenderer.enabled = true;
        IsInvincible = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
