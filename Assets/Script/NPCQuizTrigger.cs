using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class NPCQuizTrigger : MonoBehaviour
{
    public string quizSceneName = "Quiz";
    public Collider2D clickCollider;      // drag the NPC's Capsule Collider 2D here
    public NPCdiacs dialogue;           // drag the NPCdiatrig component here (auto-found if empty)

    // static = survives scene loads, so the quiz can only be opened once per NPC
    private static readonly HashSet<string> usedTriggers = new HashSet<string>();
    private bool loading = false;

    private string TriggerKey
    {
        get { return SceneManager.GetActiveScene().name + "/" + gameObject.name; }
    }

    void Awake()
    {
        if (dialogue == null) dialogue = GetComponent<NPCdiacs>();
    }

    void Update()
    {
        if (loading) return;
        if (clickCollider == null || dialogue == null) return;
        if (!dialogue.HasFinishedDialogue) return;       // only clickable after dialogue ends
        if (PauseController.IsGamePaused) return;
        if (usedTriggers.Contains(TriggerKey)) return;   // only once
        if (TutorialPanelClickToClose.BlocksPointerInputThisFrame) return;
        if (!Input.GetMouseButtonDown(0)) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 worldPos = cam.ScreenToWorldPoint(Input.mousePosition);
        if (!clickCollider.OverlapPoint(worldPos)) return;

        Debug.Log("clicked " + gameObject.name);
        loading = true;
        usedTriggers.Add(TriggerKey);                    // lock immediately
        StartCoroutine(OpenQuiz());
    }

    IEnumerator OpenQuiz()
    {
        while (Input.GetMouseButton(0))
            yield return null;

        QuizSession.returnSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(quizSceneName);
    }
}
