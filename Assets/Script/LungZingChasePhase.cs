using System.Collections;
using UnityEngine;

public class LungZingChasePhase : MonoBehaviour
{
    [Header("Chase Settings")]
    public float runSpeed = 7f;
    public float jumpForce = 7f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Hit & Invincibility (I-Frames)")]
    [Tooltip("ระยะเวลาอมตะและกะพริบตัวหลังชนสิ่งกีดขวาง (วินาที)")]
    public float invincibilityDuration = 1.5f;
    [Tooltip("ความถี่ในการกะพริบ (ยิ่งน้อยยิ่งกะพริบถี่)")]
    public float blinkInterval = 0.1f;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;

    private bool isGrounded;
    private bool isInvincible = false;

    // เปิดให้สคริปต์อื่น (เช่น Obstacle) เช็กได้ว่ากำลังอมตะอยู่ไหม
    public bool IsInvincible => isInvincible;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        if (sr != null) sr.flipX = false;
    }

    void Update()
    {
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        }

        if ((Input.GetButtonDown("Jump") || Input.GetMouseButtonDown(0)) && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        if (anim != null)
        {
            anim.SetBool("IsWalking", true);
            anim.SetBool("IsJumping", !isGrounded);
        }
    }

    void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(runSpeed, rb.linearVelocity.y);
    }

    // ฟังก์ชันนี้จะถูกเรียกจาก Obstacle เมื่อชนสำเร็จ
    public void TriggerHitInvincibility()
    {
        if (isInvincible) return;
        StartCoroutine(BlinkRoutine());
    }

    private IEnumerator BlinkRoutine()
    {
        isInvincible = true;
        float elapsed = 0f;

        while (elapsed < invincibilityDuration)
        {
            if (sr != null) sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        // บังคับเปิดภาพกลับมาเสมอเมื่อหมดเวลาอมตะ กันตัวลุงหาย
        if (sr != null) sr.enabled = true;
        isInvincible = false;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}