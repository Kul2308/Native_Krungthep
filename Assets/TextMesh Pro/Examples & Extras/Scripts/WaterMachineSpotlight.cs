using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.Events;
using UnityEngine.UI;

public class WaterMachineSpotlight : MonoBehaviour
{
    private const string TutorialKey = "WaterMachineTutorialCompleted";

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;
    [Tooltip("Editor only: restart the tutorial every time you press Play")]
    [SerializeField] private bool resetProgressOnPlay = true;

    private static bool resetDone;

    [Header("Overlay")]
    [SerializeField] private SpriteRenderer overlay;
    [SerializeField] private float targetAlpha = 0.7f;
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float startDelay = 1.5f;

    [Header("Tutorial follow-up icons")]
    [SerializeField] private RectTransform inventoryIcon;
    [SerializeField] private RectTransform collectionIcon;
    [SerializeField] private RectTransform inventoryPanel;
    [SerializeField] private RectTransform collectionPanel;
    [SerializeField] private Image inventoryIconImage;
    [SerializeField] private Image collectionIconImage;
    [SerializeField] private NPCdiacs npcDialogue;
    [SerializeField] private Color iconHighlightColor = new Color(0.45f, 0.9f, 1f, 1f);
    [SerializeField] private float iconPulseSpeed = 3f;

    [Header("Water machine")]
    [SerializeField] private Collider2D waterMachineCollider;
    [SerializeField] private SpriteRenderer waterMachineSprite;

    [Header("Bottle")]
    [SerializeField] private GameObject waterBottle;
    [SerializeField] private Collider2D waterBottleCollider;
    [SerializeField] private Transform dropStart;
    [SerializeField] private Transform dropEnd;
    [SerializeField] private float dropDuration = 0.5f;

    [Header("Popup")]
    [SerializeField] private TMP_Text popupText;
    [SerializeField] private float popupDuration = 1.5f;
    [SerializeField] private float popupRise = 40f;

    [Header("NPC")]
    [SerializeField] private SpriteRenderer npcSprite;
    [SerializeField] private Collider2D npcCollider;

    [Header("Sorting orders")]
    [SerializeField] private int dimmedOrder = 5;
    [SerializeField] private int highlightedOrder = 20;

    [Header("Events")]
    [SerializeField] private UnityEvent onCollected;
    [SerializeField] private UnityEvent onNpcHighlighted;

    private enum Step
    {
        Hidden,
        WaitMachine,
        Dropping,
        WaitBottle,
        Collecting,
        WaitInventoryIcon,
        WaitInventoryOutside,
        WaitCollectionIcon,
        WaitCollectionOutside,
        WaitNpc,
        WaitQuiz,
        Done
    }

    private Step step = Step.Hidden;

    private bool shown = false;
    private bool completed = false;

    // Original sorting orders, restored when the tutorial finishes
    private int machineOriginalOrder;
    private int npcOriginalOrder;
    private Color inventoryOriginalColor;
    private Color collectionOriginalColor;
    private static bool waitingForQuizReturn;
    private bool returningFromQuiz;

    public bool IsTutorialRunning => !completed;
    public bool CanTalkToNpc => !completed && (step == Step.WaitNpc || step == Step.WaitQuiz);

    private void Log(string msg)
    {
        if (debugLogs)
            Debug.Log("[WaterMachineSpotlight] " + msg, this);
    }

    private void Awake()
    {
#if UNITY_EDITOR
        // Only once per Play session, so coming back from another scene
        // does not wipe the progress again
        if (resetProgressOnPlay && !resetDone)
        {
            PlayerPrefs.DeleteKey(TutorialKey);
            resetDone = true;
        }
#endif

        // Find the existing HUD icons and panels when references are not set.
        if (inventoryIcon == null)
        {
            GameObject bag = GameObject.Find("Canvas/Bag");
            if (bag != null) inventoryIcon = bag.GetComponent<RectTransform>();
        }
        if (collectionIcon == null)
        {
            GameObject collectionButton = GameObject.Find("Canvas/Inventory");
            if (collectionButton != null) collectionIcon = collectionButton.GetComponent<RectTransform>();
        }
        if (inventoryPanel == null)
        {
            InventoryScreen screen = FindFirstObjectByType<InventoryScreen>();
            if (screen != null && screen.panel != null) inventoryPanel = screen.panel.GetComponent<RectTransform>();
        }
        if (collectionPanel == null)
        {
            CardCollectionScreen[] screens = FindObjectsByType<CardCollectionScreen>(FindObjectsSortMode.None);
            foreach (CardCollectionScreen screen in screens)
                if (screen != null && screen.panel != null && screen.panel.name == "CardPanel")
                {
                    collectionPanel = screen.panel.GetComponent<RectTransform>();
                    break;
                }
        }
        if (inventoryIconImage == null && inventoryIcon != null) inventoryIconImage = inventoryIcon.GetComponent<Image>();
        if (collectionIconImage == null && collectionIcon != null) collectionIconImage = collectionIcon.GetComponent<Image>();
        if (npcDialogue == null)
        {
            NPCQuizTrigger quizTrigger = npcCollider != null ? npcCollider.GetComponent<NPCQuizTrigger>() : null;
            if (quizTrigger != null) npcDialogue = quizTrigger.dialogue;
            if (npcDialogue == null) npcDialogue = FindFirstObjectByType<NPCdiacs>();
        }

        // Coming back from the quiz: keep the NPC highlighted until this scene
        // has loaded, then fade the dim overlay away and restore normal colors.
        returningFromQuiz = waitingForQuizReturn;
        if (returningFromQuiz)
        {
            waitingForQuizReturn = false;
            completed = true;
            step = Step.Done;
            SetAlpha(targetAlpha);
            if (overlay != null) overlay.enabled = true;
        }
        else if (PlayerPrefs.GetInt(TutorialKey, 0) == 1)
        {
            completed = true;
            if (waterBottle != null) waterBottle.SetActive(true);
            gameObject.SetActive(false);
            return;
        }

        Log("Awake. waterMachineSprite = " +
            (waterMachineSprite ? waterMachineSprite.name : "NULL") +
            ", npcSprite = " +
            (npcSprite ? npcSprite.name : "NULL") +
            ", overlay order = " +
            (overlay ? overlay.sortingOrder.ToString() : "NULL"));

        SetAlpha(returningFromQuiz ? targetAlpha : 0f);

        if (overlay != null)
            overlay.enabled = returningFromQuiz;

        if (waterBottle != null)
            waterBottle.SetActive(returningFromQuiz);

        if (popupText != null)
            popupText.gameObject.SetActive(false);

        // Save original orders BEFORE overwriting them
        if (waterMachineSprite != null)
        {
            machineOriginalOrder = waterMachineSprite.sortingOrder;
            if (!returningFromQuiz) waterMachineSprite.sortingOrder = dimmedOrder;
        }

        if (npcSprite != null)
        {
            npcOriginalOrder = npcSprite.sortingOrder;
            if (!returningFromQuiz) npcSprite.sortingOrder = dimmedOrder;
        }

        if (inventoryIconImage != null) inventoryOriginalColor = inventoryIconImage.color;
        if (collectionIconImage != null) collectionOriginalColor = collectionIconImage.color;
    }

    private IEnumerator IntroDim()
    {
        yield return new WaitForSecondsRealtime(startDelay);

        if (completed || shown)
            yield break;

        if (overlay != null)
        {
            overlay.enabled = true;
            yield return Fade(0f, targetAlpha);
        }
    }

    private void Start()
    {
        if (returningFromQuiz)
        {
            StartCoroutine(HideRoutine());
            return;
        }
        if (completed) return;
        StartCoroutine(IntroDim());
    }

    // Called by TutorialPanelClickToClose
    public void Show()
    {
        if (shown || completed)
            return;

        shown = true;
        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        if (overlay != null)
            overlay.enabled = true;

        if (waterMachineSprite != null)
            waterMachineSprite.sortingOrder = highlightedOrder;

        if (overlay != null && overlay.color.a < targetAlpha)
            yield return Fade(overlay.color.a, targetAlpha);

        if (!completed)
            step = Step.WaitMachine;
    }

    private void Update()
    {
        if (completed)
            return;

        // Keep the NPC highlighted after dialogue ends while the quiz opens.
        if (step == Step.WaitNpc && npcDialogue != null && npcDialogue.HasFinishedDialogue)
        {
            step = Step.WaitQuiz;
            waitingForQuizReturn = true;
            PlayerPrefs.SetInt(TutorialKey, 1);
            PlayerPrefs.Save();
        }

        if (!Input.GetMouseButtonDown(0))
            return;

        if (TutorialPanelClickToClose.BlocksPointerInputThisFrame)
            return;

        if (Camera.main == null)
            return;

        Vector2 screenPos = Input.mousePosition;
        Vector2 worldPos = Camera.main != null
            ? (Vector2)Camera.main.ScreenToWorldPoint(screenPos)
            : Vector2.zero;

        if (step == Step.WaitMachine &&
            waterMachineCollider != null &&
            waterMachineCollider.OverlapPoint(worldPos))
        {
            step = Step.Dropping;
            StartCoroutine(DropBottle());
        }
        else if (step == Step.WaitBottle && IsBottleClicked(screenPos, worldPos))
        {
            StartCollect();
        }
        else if (step == Step.WaitInventoryIcon)
        {
            if (IsInside(inventoryIcon, screenPos))
                step = Step.WaitInventoryOutside;
            else if (!IsPanelOpen(inventoryPanel))
                step = Step.WaitCollectionIcon;
        }
        else if (step == Step.WaitInventoryOutside && IsOutside(inventoryPanel, screenPos))
        {
            step = Step.WaitCollectionIcon;
        }
        else if (step == Step.WaitCollectionIcon)
        {
            if (IsInside(collectionIcon, screenPos))
                step = Step.WaitCollectionOutside;
            else if (!IsPanelOpen(collectionPanel))
                step = Step.WaitNpc;
        }
        else if (step == Step.WaitCollectionOutside && IsOutside(collectionPanel, screenPos))
        {
            step = Step.WaitNpc;
        }

        UpdateIconHighlights();
    }

    // Runs after every other script's Update, so if something else
    // overwrites the NPC's sorting order, we set it back here.
    private void LateUpdate()
    {
        if (completed)
            return;

        // The bottle may have handled the click itself or already been collected.
        if (step == Step.WaitBottle &&
            (waterBottle == null || !waterBottle.activeInHierarchy))
        {
            StartCollect();
        }

        if (npcSprite != null &&
            (step == Step.WaitNpc || step == Step.WaitQuiz))
            npcSprite.sortingOrder = highlightedOrder;

        UpdateIconHighlights();
    }

    private bool IsBottleClicked(Vector2 screenPos, Vector2 worldPos)
    {
        if (waterBottle != null && waterBottle.TryGetComponent(out ItemPickup pickup))
            return pickup.TryGetClickDistance(Camera.main, screenPos, out _);

        return waterBottleCollider != null && waterBottleCollider.OverlapPoint(worldPos);
    }

    private void StartCollect()
    {
        if (waterBottle != null && waterBottle.TryGetComponent(out ItemPickup pickup))
        {
            if (!pickup.IsCollected) pickup.Collect();
            if (!pickup.IsCollected) return;
        }

        step = Step.Collecting;

        if (waterBottle != null)
            waterBottle.SetActive(false);

        onCollected?.Invoke();

        StartCoroutine(CollectRoutine());
    }

    // Finishes the tutorial: saves progress and fades everything back to normal.
    // Also public so a dialogue / quiz trigger can call it (e.g. via UnityEvent).
    public void CompleteTutorial()
    {
        if (completed)
            return;

        step = Step.Done;
        completed = true;

        // Save completion before changing scene
        PlayerPrefs.SetInt(TutorialKey, 1);
        PlayerPrefs.Save();

        Log("Tutorial completed");

        StartCoroutine(HideRoutine());
    }

    private static bool quitting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        quitting = false;
        resetDone = false;
        waitingForQuizReturn = false;
    }

    private void OnApplicationQuit()
    {
        quitting = true;
    }

    // Keep the quiz-return handoff if the scene unloads just after dialogue ends.
    private void OnDestroy()
    {
        if (quitting || completed || npcDialogue == null || !npcDialogue.HasFinishedDialogue)
            return;

        waitingForQuizReturn = true;
        PlayerPrefs.SetInt(TutorialKey, 1);
        PlayerPrefs.Save();
    }

    private IEnumerator DropBottle()
    {
        // Item found: the water machine stops being highlighted
        if (waterMachineSprite != null)
            waterMachineSprite.sortingOrder = dimmedOrder;

        waterBottle.transform.position = dropStart.position;
        waterBottle.SetActive(true);

        float t = 0f;

        while (t < dropDuration)
        {
            t += Time.unscaledDeltaTime;

            float k = t / dropDuration;
            k = k * k;

            waterBottle.transform.position =
                Vector3.Lerp(dropStart.position, dropEnd.position, k);

            yield return null;
        }

        waterBottle.transform.position = dropEnd.position;

        step = Step.WaitBottle;
    }

    private IEnumerator CollectRoutine()
    {
        yield return PopupRoutine();

        if (completed)
            yield break;

        onNpcHighlighted?.Invoke();

        step = Step.WaitInventoryIcon;
        UpdateIconHighlights();
    }

    private bool IsInside(RectTransform area, Vector2 screenPosition)
    {
        return area != null && RectTransformUtility.RectangleContainsScreenPoint(area, screenPosition, null);
    }

    private bool IsOutside(RectTransform area, Vector2 screenPosition)
    {
        return area == null || !RectTransformUtility.RectangleContainsScreenPoint(area, screenPosition, null);
    }

    private bool IsPanelOpen(RectTransform panel)
    {
        return panel != null && panel.gameObject.activeInHierarchy;
    }

    private void UpdateIconHighlights()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * iconPulseSpeed);
        bool highlightInventory = step == Step.WaitInventoryIcon || step == Step.WaitInventoryOutside;
        bool highlightCollection = step == Step.WaitCollectionIcon || step == Step.WaitCollectionOutside;

        if (inventoryIconImage != null)
            inventoryIconImage.color = highlightInventory
                ? Color.Lerp(inventoryOriginalColor, iconHighlightColor, pulse * 0.65f)
                : inventoryOriginalColor;

        if (collectionIconImage != null)
            collectionIconImage.color = highlightCollection
                ? Color.Lerp(collectionOriginalColor, iconHighlightColor, pulse * 0.65f)
                : collectionOriginalColor;
    }

    private IEnumerator HideRoutine()
    {
        if (overlay != null)
            yield return Fade(overlay.color.a, 0f);

        if (overlay != null)
        {
            overlay.enabled = false;
            SetAlpha(0f);
        }

        // Everything goes back to how it was
        if (waterMachineSprite != null)
            waterMachineSprite.sortingOrder = machineOriginalOrder;

        if (npcSprite != null)
            npcSprite.sortingOrder = npcOriginalOrder;

        gameObject.SetActive(false);
    }

    private IEnumerator PopupRoutine()
    {
        if (popupText == null)
            yield break;

        popupText.text = "Stamina +10";
        popupText.gameObject.SetActive(true);

        RectTransform rt = popupText.rectTransform;
        Vector2 startPos = rt.anchoredPosition;

        Color c = popupText.color;
        c.a = 1f;
        popupText.color = c;

        float t = 0f;

        while (t < popupDuration)
        {
            t += Time.unscaledDeltaTime;

            float k = t / popupDuration;

            rt.anchoredPosition =
                startPos + Vector2.up * (popupRise * k);

            c.a = 1f - k * k;
            popupText.color = c;

            yield return null;
        }

        popupText.gameObject.SetActive(false);
        rt.anchoredPosition = startPos;
    }

    private IEnumerator Fade(float from, float to)
    {
        if (overlay == null)
            yield break;

        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;

            SetAlpha(Mathf.Lerp(from, to, t / fadeDuration));

            yield return null;
        }

        SetAlpha(to);
    }

    private void SetAlpha(float a)
    {
        if (overlay == null) return;

        Color c = overlay.color;
        c.a = a;
        overlay.color = c;
    }
}
