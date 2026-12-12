
using System.Collections;
using UnityEngine;

public class TutorialPanelClickToClose : MonoBehaviour
{
    private const string TutorialKey = "WaterMachineTutorialCompleted";

    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform panel;
    [SerializeField] private float startDelay = 1.5f;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private WaterMachineSpotlight spotlight;

    public static int ClosedFrame = -1;

    public static bool BlocksPointerInputThisFrame
    {
        get { return Time.frameCount == ClosedFrame; }
    }

    private bool canClose;
    private bool closing;

    private void Awake()
    {
        // Check whether tutorial was already completed
        if (PlayerPrefs.GetInt(TutorialKey, 0) == 1)
        {
            gameObject.SetActive(false);
            return;
        }

        canvasGroup.alpha = 0f;
        // The tutorial listens to raw input, so the transparent full-screen
        // group must not prevent the HUD inventory buttons from receiving clicks.
        canvasGroup.blocksRaycasts = false;
    }

    private void Start()
    {
        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        yield return new WaitForSecondsRealtime(startDelay);

        if (PlayerPrefs.GetInt(TutorialKey, 0) == 1)
            yield break;

        yield return Fade(0f, 1f);

        canClose = true;
        canvasGroup.blocksRaycasts = false;
    }

    private void Update()
    {
        if (!canClose || closing)
            return;

        // A or D closes the tutorial panel
        if (Input.GetKeyDown(KeyCode.A) ||
            Input.GetKeyDown(KeyCode.D) ||
            Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.RightArrow))
        {
            Close();
            return;
        }

        // Click outside the panel closes it
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 pos = Input.mousePosition;

            if (!RectTransformUtility.RectangleContainsScreenPoint(
                panel, pos, null))
            {
                Close();
            }
        }
    }

    private void Close()
    {
        if (closing) return;

        closing = true;
        ClosedFrame = Time.frameCount;

        StartCoroutine(FadeAndDisable());

        if (PlayerStats.Instance != null)
            PlayerStats.Instance.StartDraining();

        if (spotlight != null)
            spotlight.Show();
    }

    private IEnumerator FadeAndDisable()
    {
        yield return Fade(canvasGroup.alpha, 0f);

        gameObject.SetActive(false);
    }

    private IEnumerator Fade(float from, float to)
    {
        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;

            canvasGroup.alpha =
                Mathf.Lerp(from, to, t / fadeDuration);

            yield return null;
        }

        canvasGroup.alpha = to;
    }
}
