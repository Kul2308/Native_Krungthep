using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameplayAudioManager : MonoBehaviour
{
    [System.Serializable]
    public class SceneMusic
    {
        public string sceneName;
        public AudioClip clip;
    }

    public static GameplayAudioManager Instance { get; private set; }

    [Header("Mixer")]
    public AudioMixer mixer;
    public AudioMixerGroup musicGroup;
    public AudioMixerGroup sfxGroup;

    [Header("Clips")]
    public AudioClip gameplayAmbient;
    public List<SceneMusic> sceneMusic = new List<SceneMusic>();
    public AudioClip uiClickSfx;
    public AudioClip pickupSfx;
    public AudioClip quizAnswerSfx;
    public AudioClip chaseJumpSfx;
    public AudioClip chaseCollisionSfx;
    public AudioClip chaseWarningSfx;

    [Header("Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Levels")]
    [Range(0f, 1f)] public float ambientLevel = 0.2f;
    [Range(0f, 1f)] public float clickLevel = 0.45f;
    [Range(0f, 1f)] public float pickupLevel = 0.75f;
    [Range(0f, 1f)] public float quizAnswerLevel = 0.55f;
    [Range(0f, 1f)] public float chaseJumpLevel = 0.55f;
    [Range(0f, 1f)] public float chaseCollisionLevel = 0.8f;
    [Range(0f, 1f)] public float chaseWarningLevel = 0.55f;

    readonly HashSet<Button> hookedButtons = new HashSet<Button>();
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;

        ResolveMixerGroups();
        ConfigureSources();
    }

    void Start()
    {
        ApplySavedVolumeSettings();
        UpdateSceneAudio(SceneManager.GetActiveScene());
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;

        StopSceneAudio();
        UpdateSceneAudio(scene);
    }

    void UpdateSceneAudio(Scene scene)
    {
        if (musicSource == null) return;

        AudioClip selectedMusic = IsMenuScene(scene.name) ? null : GetMusicForScene(scene);
        if (selectedMusic == null)
        {
            musicSource.Stop();
            musicSource.clip = null;
        }
        else if (musicSource.clip != selectedMusic || !musicSource.isPlaying)
        {
            musicSource.Stop();
            musicSource.clip = selectedMusic;
            musicSource.Play();
        }

        BindSceneButtons();
    }

    AudioClip GetMusicForScene(Scene scene)
    {
        // Chase and battle scenes configure their own music, including when opened directly.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (SceneBackgroundMusicFallback sceneMusicPlayer in root.GetComponentsInChildren<SceneBackgroundMusicFallback>())
            {
                if (!sceneMusicPlayer.isActiveAndEnabled) continue;

                AudioClip track = sceneMusicPlayer.PickTrack();
                if (track != null) return track;
            }
        }

        foreach (SceneMusic entry in sceneMusic)
        {
            if (entry != null && entry.sceneName == scene.name && entry.clip != null)
                return entry.clip;
        }

        return gameplayAmbient;
    }

    static bool IsMenuScene(string sceneName)
    {
        return sceneName == "Main_Menu" || sceneName == "GameOver" || sceneName == "WinScreen";
    }

    void ResolveMixerGroups()
    {
        if (mixer == null) return;
        AudioMixerGroup[] groups = mixer.FindMatchingGroups("");
        if (musicGroup == null)
            musicGroup = System.Array.Find(groups, group => group.name == "Music");
        if (sfxGroup == null)
            sfxGroup = System.Array.Find(groups, group => group.name == "SFX");
    }

    void ConfigureSources()
    {
        if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
        if (sfxSource == null || sfxSource == musicSource) sfxSource = gameObject.AddComponent<AudioSource>();

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.volume = ambientLevel;
        musicSource.spatialBlend = 0f;
        musicSource.clip = gameplayAmbient;
        musicSource.outputAudioMixerGroup = musicGroup;

        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.volume = 1f;
        sfxSource.spatialBlend = 0f;
        sfxSource.ignoreListenerPause = true;
        sfxSource.outputAudioMixerGroup = sfxGroup;
    }

    void ApplySavedVolumeSettings()
    {
        if (mixer == null) return;
        ApplyMixerValue("MasterVol");
        ApplyMixerValue("MusicVol");
        ApplyMixerValue("SFXVol");
    }

    void ApplyMixerValue(string parameter)
    {
        float value = Mathf.Clamp(PlayerPrefs.GetFloat(parameter, 1f), 0.0001f, 1f);
        mixer.SetFloat(parameter, Mathf.Log10(value) * 20f);
    }

    void BindSceneButtons()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button button in buttons)
        {
            if (button == null || hookedButtons.Contains(button)) continue;
            if (button.GetComponent<ButtonClickSound>() != null || HasExplicitClickSound(button)) continue;

            hookedButtons.Add(button);
            button.onClick.AddListener(PlayClick);
        }

        hookedButtons.RemoveWhere(button => button == null);
    }

    static bool HasExplicitClickSound(Button button)
    {
        int listenerCount = button.onClick.GetPersistentEventCount();
        for (int i = 0; i < listenerCount; i++)
        {
            Object target = button.onClick.GetPersistentTarget(i);
            if (target is WinMenu) return true;

            string methodName = button.onClick.GetPersistentMethodName(i);
            if (!string.IsNullOrEmpty(methodName) &&
                methodName.IndexOf("PlayClick", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    public void PlayClick()
    {
        if (sfxSource != null && uiClickSfx != null)
            sfxSource.PlayOneShot(uiClickSfx, clickLevel);
    }

    public void PlayPickup(AudioClip specificClip = null)
    {
        AudioClip clip = specificClip != null ? specificClip : pickupSfx;
        PlaySfx(clip, pickupLevel);
    }

    public void PlayAnswerSelect()
    {
        PlaySfx(quizAnswerSfx != null ? quizAnswerSfx : uiClickSfx, quizAnswerLevel);
    }

    public void PlayChaseJump()
    {
        PlaySfx(chaseJumpSfx, chaseJumpLevel);
    }

    public void PlayChaseCollision()
    {
        PlaySfx(chaseCollisionSfx, chaseCollisionLevel);
    }

    public void PlayChaseWarning()
    {
        PlaySfx(chaseWarningSfx, chaseWarningLevel);
    }

    public void StopSceneAudio()
    {
        if (musicSource != null) musicSource.Stop();
        if (sfxSource != null) sfxSource.Stop();
    }

    void PlaySfx(AudioClip clip, float level)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip, level);
    }
}
