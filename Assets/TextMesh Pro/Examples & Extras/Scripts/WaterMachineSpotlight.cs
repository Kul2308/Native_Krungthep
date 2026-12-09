
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.Events;

public class WaterMachineSpotlight : MonoBehaviour
{
    private const string TutorialKey = "WaterMachineTutorialCompleted";

    [Header("Overlay")]
    [SerializeField] private SpriteRenderer overlay;
    [SerializeField] private float targetAlpha = 0.7f;
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float startDelay = 1.5f;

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
        WaitNpc,
        Done
    }

    private Step step = Step.Hidden;

    private bool shown = false;
    private bool completed = false;

    private void Awake()
    {
        // Check whether tutorial was already completed
        if (PlayerPrefs.GetInt(TutorialKey, 0) == 1)
        {
            completed = true;
            gameObject.SetActive(false);
            return;
        }

        SetAlpha(0f);

        if (overlay != null)
            overlay.enabled = false;

        if (waterBottle != null)
            waterBottle.SetActive(false);

        if (popupText != null)
            popupText.gameObject.SetActive(false);

        if (waterMachineSprite != null)
            waterMachineSprite.sortingOrder = dimmedOrder;

        if (npcSprite != null)
            npcSprite.sortingOrder = dimmedOrder;
    }

    private void Start()
    {
        if (completed) return;

        StartCoroutine(IntroDim());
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

        var mouse = Mouse.current;

        if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            return;

        if (TutorialPanelClickToClose.BlocksPointerInputThisFrame)
            return;

        if (Camera.main == null)
            return;

        Vector2 worldPos =
            Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());

        if (step == Step.WaitMachine &&
            waterMachineCollider != null &&
            waterMachineCollider.OverlapPoint(worldPos))
        {
            step = Step.Dropping;
            StartCoroutine(DropBottle());
        }
        else if (step == Step.WaitBottle &&
                 waterBottleCollider != null &&
                 waterBottleCollider.OverlapPoint(worldPos))
        {
            step = Step.Collecting;

            if (waterBottle != null)
                waterBottle.SetActive(false);

            onCollected?.Invoke();

            StartCoroutine(CollectRoutine());
        }
        else if (step == Step.WaitNpc &&
                 npcCollider != null &&
                 npcCollider.OverlapPoint(worldPos))
        {
            step = Step.Done;
            completed = true;

            // Save completion before changing scene
            PlayerPrefs.SetInt(TutorialKey, 1);
            PlayerPrefs.Save();

            StartCoroutine(HideRoutine());
        }
    }

    private IEnumerator DropBottle()
    {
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
        if (waterMachineSprite != null)
            waterMachineSprite.sortingOrder = dimmedOrder;

        if (npcSprite != null)
            npcSprite.sortingOrder = highlightedOrder;

        yield return PopupRoutine();

        if (completed)
            yield break;

        onNpcHighlighted?.Invoke();

        step = Step.WaitNpc;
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
