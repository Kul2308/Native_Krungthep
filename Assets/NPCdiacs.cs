using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class NPCdiacs : MonoBehaviour, IInteractable
{
    public NPCDialogue dialogueData;

    public GameObject dialoguePanel;

    public TMP_Text dialogueText, nameText;

    public Image portraitImage;

    public Collider2D npcClickCollider;
    [SerializeField] private Button nextDialogueButton;
    [SerializeField] private bool allowAfterTutorial;

    [Header("Reward (ว่าง = ไม่ให้ของ)")]
    public ItemData giveItem;
    public int giveAmount = 1;
    public string giveId;   // ไม่ซ้ำกับ NPC คนอื่น เช่น "npc_auntie_m150" (ว่าง = ใช้ชื่อ object แทน)
    [Tooltip("0 = ให้ตอนบทสนทนาจบ | 1,2,3... = ให้ตอนประโยคที่ N ขึ้นจอ (นับจาก 1)")]
    public int giveAtLine = 0;

    private int dialogueIndex;

    private bool isTyping;
    private bool isDialogueActive;
    private bool hasTriggered;

    private Coroutine typingCoroutine;
    private Coroutine autoProgressCoroutine;
    private WaterMachineSpotlight tutorialSpotlight;
    private bool playerInsideDialogueTrigger;

    public bool HasFinishedDialogue { get; private set; }
    public static event System.Action<NPCdiacs> DialogueFinished;

    private void Awake()
    {
        tutorialSpotlight = FindFirstObjectByType<WaterMachineSpotlight>();
    }

    // ตรวจสอบว่าสามารถเริ่มบทสนทนาได้หรือไม่
    public bool CanInteract()
    {
        return !isDialogueActive && !hasTriggered;
    }

    // ระบบ Interaction
    public void Interact()
    {
        if (dialogueData == null ||
            dialogueData.dialogueLines == null ||
            dialogueData.dialogueLines.Length == 0)
            return;

        if (isDialogueActive)
        {
            NextLine();
            return;
        }

        if (!CanInteract())
            return;

        if (PauseController.IsGamePaused)
            return;

        StartDialogue();
    }

    // เริ่มบทสนทนา
    void StartDialogue()
    {
        if (isDialogueActive || hasTriggered)
            return;

        // During the SampleScene tutorial, only start this dialogue once the
        // NPC becomes the current spotlight target.
        if (tutorialSpotlight != null && !tutorialSpotlight.CanTalkToNpc)
            return;

        // A completed tutorial means this dialogue already led into the quiz.
        if (!allowAfterTutorial && PlayerPrefs.GetInt("WaterMachineTutorialCompleted", 0) == 1)
            return;

        if (PauseController.IsGamePaused)
            return;

        if (dialogueData == null ||
            dialogueData.dialogueLines == null ||
            dialogueData.dialogueLines.Length == 0)
            return;

        StopAllDialogueCoroutines();

        hasTriggered = true;
        isDialogueActive = true;
        dialogueIndex = 0;

        nameText.SetText(dialogueData.npcName);

        if (portraitImage != null)
            portraitImage.sprite = dialogueData.npcPortrait;

        if (nextDialogueButton != null)
        {
            nextDialogueButton.onClick.AddListener(NextLine);
            dialoguePanel.transform.SetAsLastSibling();
        }

        dialoguePanel.SetActive(true);

        PauseController.SetPause(true);

        // ไม่ปิด Collider เพื่อให้ระบบ Quiz ยังคลิกได้หลังจบบทสนทนา

        typingCoroutine = StartCoroutine(TypeLine());
    }

    // เปลี่ยนบทสนทนา
    void NextLine()
    {
        if (!isDialogueActive)
            return;

        // ถ้าข้อความกำลังพิมพ์ ให้แสดงทั้งหมดทันที
        if (isTyping)
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            dialogueText.SetText(
                dialogueData.dialogueLines[dialogueIndex]
            );

            isTyping = false;

            if (IsCurrentLineAutoProgress())
            {
                if (autoProgressCoroutine != null)
                    StopCoroutine(autoProgressCoroutine);

                autoProgressCoroutine =
                    StartCoroutine(AutoAdvanceAfterDelay());
            }

            return;
        }

        // หยุด Auto Progress ก่อนเปลี่ยนข้อความ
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

    // พิมพ์ข้อความทีละตัว
    IEnumerator TypeLine()
    {
        isTyping = true;

        // ให้ของตอนประโยคที่กำหนดขึ้นจอ
        if (giveAtLine > 0 && dialogueIndex == giveAtLine - 1)
            GiveReward();

        dialogueText.SetText("");

        string currentLine =
            dialogueData.dialogueLines[dialogueIndex];

        float delay = Mathf.Max(
            0.01f,
            dialogueData.typingSpeed
        );

        foreach (char letter in currentLine)
        {
            dialogueText.text += letter;

            yield return new WaitForSecondsRealtime(delay);
        }

        isTyping = false;
        typingCoroutine = null;

        if (IsCurrentLineAutoProgress())
        {
            autoProgressCoroutine =
                StartCoroutine(AutoAdvanceAfterDelay());
        }
    }

    // เลื่อนข้อความอัตโนมัติ
    IEnumerator AutoAdvanceAfterDelay()
    {
        float waitTime = Mathf.Max(
            0.05f,
            dialogueData.autoProgressDelay
        );

        yield return new WaitForSecondsRealtime(waitTime);

        autoProgressCoroutine = null;

        if (isDialogueActive && !isTyping)
        {
            NextLine();
        }
    }

    // ตรวจสอบว่าบรรทัดนี้ต้องเลื่อนอัตโนมัติหรือไม่
    bool IsCurrentLineAutoProgress()
    {
        return dialogueData != null &&
               dialogueData.autoProgressLines != null &&
               dialogueData.autoProgressLines.Length > dialogueIndex &&
               dialogueData.autoProgressLines[dialogueIndex];
    }

    // หยุด Coroutine ทั้งหมด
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

    // ให้ไอเทมผู้เล่น (ให้ได้ครั้งเดียวต่อ giveId)
    void GiveReward()
    {
        if (giveItem == null) return;

        string id = "npcgive_" + (string.IsNullOrEmpty(giveId) ? gameObject.name : giveId);
        if (Inventory.HasCollected(id)) return;   // เคยให้แล้ว ไม่ให้ซ้ำ

        int added = Inventory.Add(giveItem, Mathf.Max(1, giveAmount));
        if (added <= 0)
        {
            ItemToast.Show("Can't carry any more " + giveItem.itemName, giveItem.icon);
            return;                                // กระเป๋าเต็ม: ยังไม่นับว่าให้แล้ว
        }

        Inventory.MarkCollected(id);
        ItemToast.Show(giveItem, added);
    }

    // จบบทสนทนา
    public void EndDialogue()
    {
        if (!isDialogueActive) return;

        StopAllDialogueCoroutines();

        isDialogueActive = false;
        HasFinishedDialogue = true;

        if (nextDialogueButton != null)
            nextDialogueButton.onClick.RemoveListener(NextLine);

        // ให้ตอนจบ เฉพาะกรณีตั้งเป็น 0 หรือเลขเกินจำนวนประโยค (กันตั้งผิดแล้วไม่ได้ของเลย)
        int lineCount = (dialogueData != null && dialogueData.dialogueLines != null)
            ? dialogueData.dialogueLines.Length : 0;
        if (giveAtLine <= 0 || giveAtLine > lineCount)
            GiveReward();

        dialogueText.SetText("");

        dialoguePanel.SetActive(false);

        // คืนค่าเกมให้ผู้เล่นเดินต่อได้
        PauseController.SetPause(false);

        // ไม่เปิดหรือปิด Collider ที่นี่
        // ปล่อยให้ระบบ Quiz ทำงานตามปกติ

        DialogueFinished?.Invoke(this);

        Debug.Log("Dialogue Ended: " + gameObject.name);
        Debug.Log("Time Scale: " + Time.timeScale);
        Debug.Log("Pause Status: " + PauseController.IsGamePaused);
    }

    private void OnDisable()
    {
        playerInsideDialogueTrigger = false;
        if (!isDialogueActive) return;

        StopAllDialogueCoroutines();
        if (nextDialogueButton != null)
            nextDialogueButton.onClick.RemoveListener(NextLine);

        isDialogueActive = false;
        hasTriggered = false;
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
        PauseController.SetPause(false);
    }

    // ตรวจจับผู้เล่นเดินเข้าเขต NPC
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInsideDialogueTrigger = true;

        if (CanInteract() && !PauseController.IsGamePaused)
        {
            StartDialogue();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerInsideDialogueTrigger = false;
    }

    // รับปุ่มเปลี่ยนบทสนทนา
    private void Update()
    {
        // If the player entered the trigger before the tutorial reached the NPC,
        // begin the dialogue as soon as the NPC spotlight becomes active.
        if (playerInsideDialogueTrigger && !isDialogueActive && !hasTriggered &&
            tutorialSpotlight != null && tutorialSpotlight.CanTalkToNpc)
        {
            StartDialogue();
        }

        if (!isDialogueActive)
            return;

        if (Input.GetKeyDown(KeyCode.A) ||
            Input.GetKeyDown(KeyCode.D) ||
            Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.RightArrow))
        {
            NextLine();
        }
    }
}
