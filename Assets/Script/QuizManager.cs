using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuizManager : MonoBehaviour
{
    [Header("Quiz UI")]
    public TMP_Text questionNumberText;
    public TMP_Text questionText;
    public Button[] answerButtons;
    public TMP_Text[] answerButtonTexts;
    public TMP_Text feedbackText;

    [Header("Quiz Questions")]
    public QuizQuestion[] questions;
    [SerializeField] private Font thaiFallbackFont;

    [Header("Result UI")]
    public GameObject quizPanel;
    public GameObject resultPanel;
    public TMP_Text resultTitle;
    public TMP_Text scoreText;
    public TMP_Text resultMessage;

    [Header("Result artwork")]
    public Sprite perfectResultArtwork;
    public Sprite notNativeResultArtwork;
    public Button resultDoneButton;

    [Header("Legacy reward UI (kept for old scene references)")]
    public GameObject itemImage;
    public TMP_Text itemName;

    [Header("Timing")]
    [Min(0f)] public float answerRevealTime = 0.8f;
    public int perfectScoreUltiReward = 10;

    public static QuizManager Instance { get; private set; }
    public bool HasCompletedQuiz { get; private set; }

    int currentQuestionIndex;
    int score;
    bool hasAnswered;
    Coroutine advanceRoutine;
    QuizQuestion[] activeQuestions;
    TMP_FontAsset quizTextFont;
    TMP_FontAsset thaiFallback;

    static readonly Color32 InkText = new Color32(74, 39, 23, 255);
    static readonly Color32 AccentText = new Color32(135, 68, 12, 255);
    static readonly Color32 SuccessText = new Color32(40, 111, 48, 255);
    static readonly Color32 ErrorText = new Color32(153, 43, 32, 255);

    void Awake()
    {
        Instance = this;
        AddThaiFallback();
        ApplyQuizStyle();
    }

    void Start()
    {
        PrepareResultArtwork();
        if (quizPanel != null) quizPanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (thaiFallback != null)
        {
            if (quizTextFont != null) quizTextFont.fallbackFontAssetTable.Remove(thaiFallback);
            Destroy(thaiFallback);
        }
    }

    void AddThaiFallback()
    {
        if (thaiFallbackFont == null || questionText == null || questionText.font == null) return;

        thaiFallback = TMP_FontAsset.CreateFontAsset(thaiFallbackFont);
        if (thaiFallback == null) return;

        // The question and answer labels share one font asset.
        quizTextFont = questionText.font;
        quizTextFont.fallbackFontAssetTable ??= new System.Collections.Generic.List<TMP_FontAsset>();
        quizTextFont.fallbackFontAssetTable.Add(thaiFallback);
    }

    public bool OpenQuizPanel() => OpenQuizPanel(questions);

    public bool OpenQuizPanel(QuizQuestion[] questionSet)
    {
        if (questionSet == null || questionSet.Length == 0 || quizPanel == null || resultPanel == null)
            return false;

        if (advanceRoutine != null)
        {
            StopCoroutine(advanceRoutine);
            advanceRoutine = null;
        }

        activeQuestions = questionSet;
        currentQuestionIndex = 0;
        score = 0;
        hasAnswered = false;
        resultPanel.SetActive(false);
        quizPanel.SetActive(true);
        PauseController.SetPause(true);
        ShowQuestion();
        return true;
    }

    void ShowQuestion()
    {
        if (currentQuestionIndex >= activeQuestions.Length) return;

        hasAnswered = false;
        QuizQuestion question = activeQuestions[currentQuestionIndex];

        if (questionNumberText != null)
            questionNumberText.text = $"QUESTION  {currentQuestionIndex + 1:00}  /  {activeQuestions.Length:00}";
        if (questionText != null)
            questionText.text = question.question;
        if (feedbackText != null)
        {
            feedbackText.text = string.Empty;
            feedbackText.gameObject.SetActive(false);
        }

        int buttonCount = answerButtons != null ? answerButtons.Length : 0;
        for (int i = 0; i < buttonCount; i++)
        {
            Button button = answerButtons[i];
            if (button == null) continue;

            button.transition = Selectable.Transition.None;
            AnswerButton answerStyle = button.GetComponent<AnswerButton>();
            if (answerStyle != null) answerStyle.ResetButton();
            button.interactable = i < question.answers.Length;

            if (answerButtonTexts != null && i < answerButtonTexts.Length && answerButtonTexts[i] != null)
                answerButtonTexts[i].text = i < question.answers.Length ? question.answers[i] : string.Empty;

            int answerIndex = i;
            button.onClick.RemoveAllListeners();
            if (i < question.answers.Length)
                button.onClick.AddListener(() => CheckAnswer(answerIndex));
        }
    }

    void CheckAnswer(int selectedAnswer)
    {
        if (hasAnswered || currentQuestionIndex >= activeQuestions.Length) return;
        hasAnswered = true;

        if (GameplayAudioManager.Instance != null)
            GameplayAudioManager.Instance.PlayAnswerSelect();

        QuizQuestion question = activeQuestions[currentQuestionIndex];
        bool isCorrect = question.correctAnswerIndexes != null &&
                         System.Array.IndexOf(question.correctAnswerIndexes, selectedAnswer) >= 0;
        if (isCorrect) score++;

        if (feedbackText != null)
        {
            feedbackText.text = isCorrect ? "CORRECT  •  NICE WORK" : "NOT QUITE  •  KEEP LEARNING";
            feedbackText.color = isCorrect ? SuccessText : ErrorText;
            feedbackText.gameObject.SetActive(true);
        }

        for (int i = 0; i < answerButtons.Length; i++)
        {
            Button button = answerButtons[i];
            if (button == null) continue;

            AnswerButton style = button.GetComponent<AnswerButton>();
            bool correctOption = question.correctAnswerIndexes != null &&
                                 System.Array.IndexOf(question.correctAnswerIndexes, i) >= 0;
            if (style != null)
            {
                if (correctOption) style.ShowCorrect();
                else if (i == selectedAnswer) style.ShowIncorrect();
            }
            button.interactable = false;
        }

        currentQuestionIndex++;
        advanceRoutine = StartCoroutine(AdvanceAfterReveal());
    }

    IEnumerator AdvanceAfterReveal()
    {
        yield return new WaitForSecondsRealtime(answerRevealTime);
        advanceRoutine = null;

        if (currentQuestionIndex < activeQuestions.Length)
            ShowQuestion();
        else
            ShowResult();
    }

    void ShowResult()
    {
        HasCompletedQuiz = true;
        if (quizPanel != null) quizPanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(true);

        bool perfect = score == activeQuestions.Length;
        Image panelImage = resultPanel != null ? resultPanel.GetComponent<Image>() : null;
        Sprite artwork = perfect ? perfectResultArtwork : notNativeResultArtwork;
        if (panelImage != null && artwork != null)
        {
            panelImage.sprite = artwork;
            panelImage.color = Color.white;
            panelImage.preserveAspect = true;
            panelImage.raycastTarget = false;
        }

        if (scoreText != null) scoreText.text = $"{score}  /  {activeQuestions.Length}";
        if (itemImage != null) itemImage.SetActive(false);
        if (itemName != null) itemName.gameObject.SetActive(false);

        if (perfect)
        {
            if (resultTitle != null) resultTitle.text = "ULTI  +10";
            if (resultMessage != null) resultMessage.text = "You are becoming a true native";
            BattleContext.AwardQuizUlti(perfectScoreUltiReward);
            if (GameplayAudioManager.Instance != null)
                GameplayAudioManager.Instance.PlayPickup();
        }
        else if (score == activeQuestions.Length - 1)
        {
            if (resultTitle != null) resultTitle.text = "KEEP LEARNING";
            if (resultMessage != null) resultMessage.text = "You can be more Native than this !";
        }
        else
        {
            if (resultTitle != null) resultTitle.text = "QUIZ COMPLETE";
            if (resultMessage != null) resultMessage.text = "You are not Native!!";
        }
    }

    public void ContinueToLevel()
    {
        if (advanceRoutine != null)
        {
            StopCoroutine(advanceRoutine);
            advanceRoutine = null;
        }

        if (quizPanel != null) quizPanel.SetActive(false);
        if (resultPanel != null) resultPanel.SetActive(false);
        PauseController.SetPause(false);
    }

    void ApplyQuizStyle()
    {
        StyleText(questionNumberText, 21, AccentText, TextAlignmentOptions.Center, true);
        StyleText(questionText, 34, InkText, TextAlignmentOptions.Center, true);
        if (questionText != null)
        {
            questionText.enableAutoSizing = true;
            questionText.fontSizeMin = 24;
            questionText.fontSizeMax = 34;
        }
        StyleText(feedbackText, 21, SuccessText, TextAlignmentOptions.Center, true);
        StyleText(resultTitle, 42, AccentText, TextAlignmentOptions.Center, true);
        StyleText(scoreText, 32, InkText, TextAlignmentOptions.Center, true);
        StyleText(resultMessage, 27, InkText, TextAlignmentOptions.Center, false);

        if (feedbackText != null)
        {
            RectTransform feedbackRect = feedbackText.rectTransform;
            feedbackRect.anchorMin = new Vector2(0.5f, 0f);
            feedbackRect.anchorMax = new Vector2(0.5f, 0f);
            feedbackRect.pivot = new Vector2(0.5f, 0f);
            feedbackRect.anchoredPosition = new Vector2(0f, 48f);
            feedbackRect.sizeDelta = new Vector2(720f, 48f);
        }

        if (answerButtonTexts == null) return;
        foreach (TMP_Text answer in answerButtonTexts)
        {
            if (answer == null) continue;
            StyleText(answer, 30, InkText, TextAlignmentOptions.MidlineLeft, true);
            answer.enableAutoSizing = true;
            answer.fontSizeMin = 22;
            answer.fontSizeMax = 30;
            answer.margin = new Vector4(28, 4, 20, 4);
        }
    }

    void PrepareResultArtwork()
    {
        if (resultPanel == null) return;

        RectTransform panelRect = resultPanel.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            panelRect.localScale = Vector3.one;
        }

        if (resultDoneButton == null)
            resultDoneButton = resultPanel.GetComponentInChildren<Button>(true);

        for (int i = 0; i < resultPanel.transform.childCount; i++)
        {
            GameObject child = resultPanel.transform.GetChild(i).gameObject;
            if (resultDoneButton == null || child != resultDoneButton.gameObject)
                child.SetActive(false);
        }

        if (resultDoneButton == null) return;

        RectTransform buttonRect = resultDoneButton.GetComponent<RectTransform>();
        if (buttonRect != null)
        {
            buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
            buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.anchoredPosition = new Vector2(0f, -250f);
            buttonRect.sizeDelta = new Vector2(420f, 180f);
        }

        resultDoneButton.transition = Selectable.Transition.None;
        Image hitArea = resultDoneButton.GetComponent<Image>();
        if (hitArea != null)
        {
            hitArea.color = new Color(1f, 1f, 1f, 0f);
            hitArea.raycastTarget = true;
        }

        TMP_Text buttonLabel = resultDoneButton.GetComponentInChildren<TMP_Text>(true);
        if (buttonLabel != null) buttonLabel.gameObject.SetActive(false);
    }

    static void StyleText(TMP_Text text, float size, Color color, TextAlignmentOptions alignment, bool bold)
    {
        if (text == null) return;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
    }
}
