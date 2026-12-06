using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NPCdiatrig : MonoBehaviour, IInteractable
{
    public NPCDialogue dialogueData;
    public GameObject dialoguePanel;
    public TMP_Text dialogueText, nameText;
    public Image portraitImage;
    public Collider2D npcClickCollider; // ลากตัว NPC (ที่มี Collider รับคลิกของเพื่อน) มาใส่ช่องนี้

    private int dialogueIndex;
    private bool isTyping, isDialogueActive;
    private bool hasTriggered; // จำว่าคุยไปแล้วหรือยัง (คุยได้ครั้งเดียว)
    private Coroutine typingCoroutine;
    private Coroutine autoProgressCoroutine;

    public bool CanInteract()
    {
        return !isDialogueActive && !hasTriggered;
    }

    public void Interact()
    {
        if (dialogueData == null || dialogueData.dialogueLines == null || dialogueData.dialogueLines.Length == 0)
            return;

        if (PauseController.IsGamePaused && !isDialogueActive)
            return;

        if (isDialogueActive)
        {
            NextLine();
        }
        else
        {
            if (hasTriggered) return; // คุยจบไปแล้ว ไม่ขึ้นอีก
            StartDialogue();
        }
    }

    void StartDialogue()
    {
        StopAllDialogueCoroutines();

        hasTriggered = true;
        isDialogueActive = true;
        dialogueIndex = 0;

        nameText.SetText(dialogueData.npcName);
        if (portraitImage != null)
            portraitImage.sprite = dialogueData.npcPortrait;

        dialoguePanel.SetActive(true);
        PauseController.SetPause(true);

        // ปิดตัวรับคลิกของ NPC ชั่วคราวขณะคุย
        if (npcClickCollider != null)
            npcClickCollider.enabled = false;

        typingCoroutine = StartCoroutine(TypeLine());
    }

    void NextLine()
    {
        // ถ้ากำลังพิมพ์อยู่ -> แสดงเต็มประโยคทันที
        if (isTyping)
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            dialogueText.SetText(dialogueData.dialogueLines[dialogueIndex]);
            isTyping = false;

            // ถ้าบรรทัดนี้ตั้งให้เลื่อนเอง ให้เริ่มนับเวลาเลื่อนต่อจากตรงนี้เลย
            if (IsCurrentLineAutoProgress())
            {
                if (autoProgressCoroutine != null)
                    StopCoroutine(autoProgressCoroutine);
                autoProgressCoroutine = StartCoroutine(AutoAdvanceAfterDelay());
            }
        }
        // ถ้าพิมพ์จบประโยคแล้ว -> ไปหน้าถัดไป หรือจบบทสนทนา
        else
        {
            if (autoProgressCoroutine != null)
            {
                StopCoroutine(autoProgressCoroutine);
                autoProgressCoroutine = null;
            }

            dialogueIndex++;
            if (dialogueIndex < dialogueData.dialogueLines.Length)
            {
                typingCoroutine = StartCoroutine(TypeLine());
            }
            else
            {
                EndDialogue();
            }
        }
    }

    IEnumerator TypeLine()
    {
        isTyping = true;
        dialogueText.SetText("");

        string currentLine = dialogueData.dialogueLines[dialogueIndex];
        float delay = Mathf.Max(0.01f, dialogueData.typingSpeed);

        foreach (char letter in currentLine)
        {
            dialogueText.text += letter;
            yield return new WaitForSecondsRealtime(delay);
        }

        isTyping = false;
        typingCoroutine = null;

        if (IsCurrentLineAutoProgress())
        {
            autoProgressCoroutine = StartCoroutine(AutoAdvanceAfterDelay());
        }
    }

    IEnumerator AutoAdvanceAfterDelay()
    {
        float waitTime = Mathf.Max(0.05f, dialogueData.autoProgressDelay);
        yield return new WaitForSecondsRealtime(waitTime);
        autoProgressCoroutine = null;

        if (isDialogueActive && !isTyping)
        {
            NextLine();
        }
    }

    bool IsCurrentLineAutoProgress()
    {
        return dialogueData != null &&
               dialogueData.autoProgressLines != null &&
               dialogueData.autoProgressLines.Length > dialogueIndex &&
               dialogueData.autoProgressLines[dialogueIndex];
    }

    void StopAllDialogueCoroutines()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }
        if (autoProgressCoroutine != null)
        {
            StopCoroutine(autoProgressCoroutine);
            autoProgressCoroutine = null;
        }
        isTyping = false;
    }

    public void EndDialogue()
    {
        StopAllDialogueCoroutines();
        isDialogueActive = false;
        dialogueText.SetText("");
        dialoguePanel.SetActive(false);
        PauseController.SetPause(false);

        // เปิดตัวรับคลิกของ NPC กลับคืนเมื่อคุยจบ
        if (npcClickCollider != null)
            npcClickCollider.enabled = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && CanInteract())
        {
            StartDialogue();
        }
    }

    private void Update()
    {
        if (!isDialogueActive)
            return;

        // กด A, D หรือลูกศรซ้าย/ขวา เพื่อเร่งข้อความหรือเปลี่ยนหน้าถัดไป
        if (Input.GetKeyDown(KeyCode.A) ||
            Input.GetKeyDown(KeyCode.D) ||
            Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.RightArrow))
        {
            NextLine();
        }
    }
}