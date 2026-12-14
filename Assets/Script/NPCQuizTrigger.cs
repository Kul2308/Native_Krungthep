using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class NPCQuizTrigger : MonoBehaviour
{
    public Collider2D clickCollider;      // drag the NPC's Capsule Collider 2D here
    public NPCdiacs dialogue;           // drag the NPCdiatrig component here (auto-found if empty)
    [SerializeField] private bool clickStartsDialogue;
    [SerializeField] private bool allowQuizOnSceneReentry;
    [SerializeField] private QuizQuestion[] quizQuestions;

    // static = survives scene loads, so the quiz can only be opened once per NPC
    private static readonly HashSet<string> usedTriggers = new HashSet<string>();
    private bool opening = false;
    private bool quizOpened;

    public static void ResetUsedTriggers() => usedTriggers.Clear();

    private string TriggerKey
    {
        get { return SceneManager.GetActiveScene().name + "/" + gameObject.name; }
    }

    void Awake()
    {
        if (dialogue == null) dialogue = GetComponent<NPCdiacs>();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        opening = false;
    }

    void Update()
    {
        if (opening) return;
        if (clickCollider == null || dialogue == null) return;
        bool dialogueFinished = dialogue.HasFinishedDialogue;
        if (!dialogueFinished && !clickStartsDialogue) return;
        if (PauseController.IsGamePaused || PauseController.LastPauseChangeFrame == Time.frameCount) return;
        if (quizOpened || (!allowQuizOnSceneReentry && usedTriggers.Contains(TriggerKey))) return;
        if (TutorialPanelClickToClose.BlocksPointerInputThisFrame) return;
        if (!Input.GetMouseButtonDown(0)) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 worldPos = cam.ScreenToWorldPoint(Input.mousePosition);
        if (!clickCollider.OverlapPoint(worldPos)) return;

        opening = true;
        StartCoroutine(HandleNpcClick(dialogueFinished));
    }

    IEnumerator HandleNpcClick(bool dialogueFinished)
    {
        while (Input.GetMouseButton(0))
            yield return null;

        opening = false;
        if (PauseController.IsGamePaused) yield break;

        if (!dialogueFinished)
        {
            if (!dialogue.HasFinishedDialogue)
                dialogue.Interact();
            yield break;
        }

        QuizManager quiz = QuizManager.Instance;
        if (quiz != null && (quizQuestions != null && quizQuestions.Length > 0
                ? quiz.OpenQuizPanel(quizQuestions)
                : quiz.OpenQuizPanel()))
        {
            quizOpened = true;
            if (!allowQuizOnSceneReentry) usedTriggers.Add(TriggerKey);
        }
    }
}
