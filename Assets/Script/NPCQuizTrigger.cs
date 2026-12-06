
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class NPCQuizTrigger : MonoBehaviour
{
    public string quizSceneName = "QuizScene";

    void OnMouseDown()
    {
        StartCoroutine(OpenQuizAfterClick());
    }

    IEnumerator OpenQuizAfterClick()
    {
        // Wait until the player releases the mouse
        while (Input.GetMouseButton(0))
        {
            yield return null;
        }

        // Remember the current level
        QuizSession.returnSceneName =
            SceneManager.GetActiveScene().name;

        // Open the quiz
        SceneManager.LoadScene(quizSceneName);
    }
}
