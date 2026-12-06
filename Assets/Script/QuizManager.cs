using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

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

    private int currentQuestionIndex = 0;
    private int score = 0;
    private bool hasAnswered = false;

    [Header("Result UI")]
    public GameObject quizPanel;
    public GameObject resultPanel;
    public TMP_Text resultTitle;
    public TMP_Text scoreText;
    public TMP_Text resultMessage;

    [Header("Item Reward UI")]
    public GameObject itemImage;
    public TMP_Text itemName;


    void Start()
    {
        ShowQuestion();
    }

    void ShowQuestion()
    {
        hasAnswered = false;

        QuizQuestion currentQuestion =
            questions[currentQuestionIndex];

        questionNumberText.text = "QUESTION " +
            (currentQuestionIndex + 1) + " / " +
            questions.Length;

        questionText.text = currentQuestion.question;
        feedbackText.text = "";

        for (int i = 0; i < answerButtons.Length; i++)
        {
            answerButtonTexts[i].text =
                currentQuestion.answers[i];

            // Reset answer appearance
            AnswerButton answerStyle =
                answerButtons[i].GetComponent<AnswerButton>();

            answerStyle.ResetButton();

            // Enable button again
            answerButtons[i].interactable = true;

            int answerIndex = i;

            answerButtons[i].onClick.RemoveAllListeners();

            answerButtons[i].onClick.AddListener(
                () => CheckAnswer(answerIndex)
            );
        }
    }

    void CheckAnswer(int selectedAnswer)
    {
        if (hasAnswered)
            return;

        hasAnswered = true;

        bool isCorrect = false;

        // Check whether selected answer is correct
        foreach (int correctIndex in
            questions[currentQuestionIndex].correctAnswerIndexes)
        {
            if (selectedAnswer == correctIndex)
            {
                isCorrect = true;
                break;
            }
        }

        if (isCorrect)
        {
            score++;
            feedbackText.text = "Correct!";
        }
        else
        {
            feedbackText.text = "Incorrect!";
        }

        // Show correct and incorrect answers
        for (int i = 0; i < answerButtons.Length; i++)
        {
            AnswerButton answerStyle =
                answerButtons[i].GetComponent<AnswerButton>();

            bool isCorrectOption = false;

            foreach (int correctIndex in
                questions[currentQuestionIndex].correctAnswerIndexes)
            {
                if (i == correctIndex)
                {
                    isCorrectOption = true;
                    break;
                }
            }

            if (isCorrectOption)
            {
                answerStyle.ShowCorrect();
            }
            else if (i == selectedAnswer)
            {
                answerStyle.ShowIncorrect();
            }

            // Prevent clicking other answers
            answerButtons[i].interactable = false;
        }

        currentQuestionIndex++;

        if (currentQuestionIndex < questions.Length)
        {
            Invoke(nameof(ShowQuestion), 1f);
        }
        else
        {
            Invoke(nameof(ShowResult), 1f);
        }
    }

    void ShowResult()
    {
        quizPanel.SetActive(false);
        resultPanel.SetActive(true);

        scoreText.text = "YOU GOT " + score + " / " + questions.Length;

        if (score == questions.Length)
        {
            resultTitle.text = "NATIVE ACHIEVED!";
            resultMessage.text = "You are becoming a true native !";

            itemImage.SetActive(true);
            itemName.gameObject.SetActive(true);
            itemName.text = "You earned a new item !";
        }
        else
        {
            resultTitle.text = "QUIZ COMPLETED !";
            resultMessage.text =
                "You are not Native !!!.";

            itemImage.SetActive(false);
            itemName.gameObject.SetActive(false);
        }
    }
    public void ContinueToLevel()
    {
        SceneManager.LoadScene(QuizSession.returnSceneName);
    }
}
