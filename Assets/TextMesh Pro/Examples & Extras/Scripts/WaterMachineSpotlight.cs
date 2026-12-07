using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.Events;

public class WaterMachineSpotlight : MonoBehaviour
{
    [SerializeField] private SpriteRenderer overlay;
    [SerializeField] private Collider2D waterMachineCollider;
    [SerializeField] private GameObject waterBottle;
    [SerializeField] private Collider2D waterBottleCollider;
    [SerializeField] private Transform dropStart;   // where the bottle appears (inside machine)
    [SerializeField] private Transform dropEnd;     // where it lands (output slot)
    [SerializeField] private float targetAlpha = 0.7f;
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float dropDuration = 0.5f;
    [SerializeField] private TMP_Text popupText;      // text "Stamina +10" (inactive ไว้ก่อน)
    [SerializeField] private float popupDuration = 1.5f;
    [SerializeField] private float popupRise = 40f;   // ลอยขึ้นกี่ pixel
    [SerializeField] private UnityEvent onCollected;  // ผูกการเพิ่ม stamina ตรงนี้

    private enum Step { Hidden, WaitMachine, Dropping, WaitBottle, Done }
    private Step step = Step.Hidden;
    private bool shown;

    private void Awake()
    {
        SetAlpha(0f);
        overlay.enabled = false;
        if (waterBottle != null) waterBottle.SetActive(false);
    }

    // Called by the Move/Click tutorial when it closes
    public void Show()
    {
        if (shown) return;
        shown = true;
        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        overlay.enabled = true;
        yield return Fade(0f, targetAlpha);
        step = Step.WaitMachine;
    }

    private void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        if (TutorialPanelClickToClose.BlocksPointerInputThisFrame) return;

        Vector2 worldPos = Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());
        Debug.Log("step=" + step + " click=" + worldPos);

        if (step == Step.WaitMachine && waterMachineCollider.OverlapPoint(worldPos))
        {
            step = Step.Dropping;
            StartCoroutine(DropBottle());
        }
        else if (step == Step.WaitBottle && waterBottleCollider.OverlapPoint(worldPos))
        {
            step = Step.Done;
            waterBottle.SetActive(false);
            onCollected?.Invoke();
            StartCoroutine(CollectRoutine());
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
            k = k * k; // ease-in, feels like falling
            waterBottle.transform.position = Vector3.Lerp(dropStart.position, dropEnd.position, k);
            yield return null;
        }
        waterBottle.transform.position = dropEnd.position;
        step = Step.WaitBottle;
    }

    private IEnumerator CollectRoutine()
    {
        Coroutine popup = StartCoroutine(PopupRoutine());
        yield return Fade(overlay.color.a, 0f);   // จอกลับสีเดิมพร้อมกับข้อความขึ้น
        overlay.enabled = false;
        yield return popup;                       // รอข้อความหายก่อนปิด object
        gameObject.SetActive(false);
    }

    private IEnumerator PopupRoutine()
    {
        popupText.text = "Stamina +10";
        popupText.gameObject.SetActive(true);

        RectTransform rt = popupText.rectTransform;
        Vector2 startPos = rt.anchoredPosition;
        Color c = popupText.color;

        float t = 0f;
        while (t < popupDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = t / popupDuration;
            rt.anchoredPosition = startPos + Vector2.up * (popupRise * k);
            c.a = 1f - k * k;   // ค่อยๆ จางช่วงท้าย
            popupText.color = c;
            yield return null;
        }

        popupText.gameObject.SetActive(false);
        rt.anchoredPosition = startPos;
    }

    private IEnumerator Fade(float from, float to)
    {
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
        Color c = overlay.color;
        c.a = a;
        overlay.color = c;
    }
}