using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class NPCQuizTrigger : MonoBehaviour
{
    public string quizSceneName = "QuizScene";

    // static = ไม่หายตอนโหลด scene ใหม่ (กลับมาจาก QuizScene แล้วยังจำได้)
    // เก็บเป็น "ชื่อ scene + ชื่อ object" เพื่อให้ NPC แต่ละตัวแยกกัน
    private static readonly HashSet<string> usedTriggers = new HashSet<string>();

    private string TriggerKey
    {
        get { return SceneManager.GetActiveScene().name + "/" + gameObject.name; }
    }

    void OnMouseDown()
    {
        // คลิกไปแล้ว ไม่ทำอะไรอีก
        if (usedTriggers.Contains(TriggerKey))
            return;

        // จำทันทีที่คลิก กันกดรัวๆ ซ้ำระหว่างรอ
        usedTriggers.Add(TriggerKey);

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