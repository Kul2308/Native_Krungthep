using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class SceneChanger2D : MonoBehaviour
{
    public string nextSceneName;

    [SerializeField] private VideoClip preTransitionVideo;

    private bool isTransitioning;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTransitioning || !other.CompareTag("Player")) return;

        isTransitioning = true;
        if (preTransitionVideo == null)
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

        StartCoroutine(PlayCutsceneThenLoad());
    }

    private IEnumerator PlayCutsceneThenLoad()
    {
        SceneBackgroundMusicFallback fallback = FindAnyObjectByType<SceneBackgroundMusicFallback>();
        yield return ChaseGameManager.PlayCutscene(new[] { preTransitionVideo }, fallback);
        SceneManager.LoadScene(nextSceneName);
    }
}
