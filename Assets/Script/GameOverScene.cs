using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverScene : MonoBehaviour
{
    public static string lastLevel;

    private static bool restartRunOnRetry;

    public static void Trigger(bool restartFromLevel1 = false)
    {
        lastLevel = SceneManager.GetActiveScene().name;
        restartRunOnRetry = restartFromLevel1;
        SceneManager.LoadScene("GameOver");
    }

    void Start() { PauseController.SetPause(false); }

    public void Retry()
    {
        if (restartRunOnRetry)
        {
            restartRunOnRetry = false;
            lastLevel = "Level1";
            Inventory.ClearAll();
            NPCQuizTrigger.ResetUsedTriggers();
            BattleContext.Clear();
            BattleContext.PlayerHPLeft = 0;
            BattleContext.PendingQuizUltiBonus = 0;
        }

        if (!string.IsNullOrEmpty(lastLevel)) SceneManager.LoadScene(lastLevel);
        else SceneManager.LoadScene("Main_Menu");
    }

    public void MainMenu() { SceneManager.LoadScene("Main_Menu"); }
}