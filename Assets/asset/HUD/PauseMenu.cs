using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    bool paused;

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (paused) Resume();
            else if (PauseController.LastPauseChangeFrame != Time.frameCount) Pause();
        }
    }

    public void Pause()
    {
        if (PauseController.IsGamePaused) return;

        pausePanel.SetActive(true);
        PauseController.SetPause(true);
        paused = true;
    }

    public void Resume()
    {
        if (!paused) return;

        pausePanel.SetActive(false);
        PauseController.SetPause(false);
        paused = false;
    }

    public void QuitGame()
    {
        PauseController.SetPause(false);

    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // stops Play mode in the editor
    #else
        Application.Quit();                                // closes the real game
    #endif
    }
}
