using UnityEngine;

public static class PauseController
{
    public static bool IsGamePaused { get; private set; }
    public static int LastPauseChangeFrame { get; private set; } = -1;

    public static void SetPause(bool pause)
    {
        if (IsGamePaused != pause)
            LastPauseChangeFrame = Time.frameCount;
        IsGamePaused = pause;
        Time.timeScale = pause ? 0f : 1f;
    }
}
