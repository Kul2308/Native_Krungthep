using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class TutorialPanelClickToClose : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform panel;
    [SerializeField] private float startDelay = 1.5f;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private WaterMachineSpotlight spotlight;

    public static int ClosedFrame = -1;

    // True on the frame the panel was closed, so other scripts can ignore that click
    public static bool BlocksPointerInputThisFrame
    {
        get { return Time.frameCount == ClosedFrame; }
    }

    private bool canClose;
    private bool closing;

    private void Awake()
    {
        // Hidden until the delay is over
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
    }

    private void Start()
    {
        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        yield return new WaitForSecondsRealtime(startDelay);
        yield return Fade(0f, 1f);
        canClose = true;
    }

    private void Update()
    {
        if (!canClose || closing) return;

        var kb = Keyboard.current;
        var mouse = Mouse.current;

        // A or D closes it (input is NOT consumed, player still moves)
        if (kb != null && (kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame))
        {
            Close();
            return;
        }

        // Click outside the panel closes it
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 pos = mouse.position.ReadValue();
            if (!RectTransformUtility.RectangleContainsScreenPoint(panel, pos, null))
                Close();
        }
    }

    private void Close()
    {
        closing = true;
        ClosedFrame = Time.frameCount;
        StartCoroutine(FadeAndDisable());
        if (PlayerStats.Instance != null) PlayerStats.Instance.StartDraining();
    }

    private IEnumerator FadeAndDisable()
    {
        yield return Fade(canvasGroup.alpha, 0f);
        if (spotlight != null) spotlight.Show();
        gameObject.SetActive(false);
    }

    private IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime; // works even if Time.timeScale = 0
            canvasGroup.alpha = Mathf.Lerp(from, to, t / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = to;
    }
}