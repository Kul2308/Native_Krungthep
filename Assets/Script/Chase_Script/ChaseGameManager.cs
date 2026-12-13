using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using UnityEngine.UI;
using System.Collections;

public class ChaseGameManager : MonoBehaviour
{
    public static ChaseGameManager Instance;

    // ตัวแปรกลางสำหรับส่งค่าข้ามไปฉาก Turn-based ของเพื่อน
    // ฝั่งเพื่อนเรียกใช้ด้วย: ChaseGameManager.StartingHpMultiplier (จะได้ค่า 0.65f - 1.0f)
    public static float StartingHpMultiplier = 1.0f;
    public static int TotalHitsTaken = 0;

    [Header("Chase Rules")]
    [Tooltip("เวลาที่ต้องวิ่งหนีให้รอด (วินาที)")]
    public float surviveDuration = 20f;
    [Tooltip("จำนวนครั้งที่ชนสูงสุดก่อนตัดเข้าฉากบอสทันที")]
    public int maxHits = 3;

    [Header("HP Remaining Settings (0.0 - 1.0)")]
    [Tooltip("เปอร์เซ็นต์เลือดที่เหลือตามจำนวนครั้งที่ชน [0 ครั้ง, 1 ครั้ง, 2 ครั้ง, 3 ครั้ง]")]
    public float[] hpPercentByHits = new float[] { 1.0f, 0.9f, 0.8f, 0.65f };

    [Header("Scene Transition")]
    [Tooltip("ชื่อ Scene ฉากสู้บอสของเพื่อน (ต้องใส่ใน Build Profiles ด้วย)")]
    public string bossBattleSceneName = "BossBattle";
    [Tooltip("หน่วงเวลาเล็กน้อยก่อนตัดฉาก (วินาที)")]
    public float transitionDelay = 0.8f;
    [SerializeField] private bool gameOverOnMaxHits;

    [Header("Boss intro cutscene")]
    [Tooltip("วิดีโอที่จะเล่นเรียงกันก่อนเข้า Turn-based Boss Battle")]
    public VideoClip[] bossIntroVideos;

    private float timeRemaining;
    private int currentHits = 0;
    private bool isPhaseEnded = false;
    private bool isLoadingBossScene;

    public float TimeRemaining => timeRemaining;
    public int CurrentHits => currentHits;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        timeRemaining = surviveDuration;
        currentHits = 0;
        TotalHitsTaken = 0;
        UpdateStartingHpMultiplier();
    }

    void Update()
    {
        if (isPhaseEnded) return;

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            EndChasePhase("รอดจนหมดเวลา!");
        }
    }

    // ฟังก์ชันนี้จะถูกเรียกจาก Obstacle เมื่อชนลุงซิ่งสำเร็จ
    public void RegisterObstacleHit()
    {
        if (isPhaseEnded) return;

        currentHits++;
        TotalHitsTaken = currentHits;

        UpdateStartingHpMultiplier();

        Debug.Log($"ชนครั้งที่ {currentHits}/{maxHits} | เลือดที่จะเหลือเข้าฉากบอส: {StartingHpMultiplier * 100f}%");

        if (currentHits >= maxHits)
        {
            EndChasePhase("ชนครบ 3 ครั้ง! ตัดเข้าฉากบอส");
        }
    }

    private void UpdateStartingHpMultiplier()
    {
        StartingHpMultiplier = hpPercentByHits == null || hpPercentByHits.Length == 0
            ? 1f
            : Mathf.Clamp01(hpPercentByHits[Mathf.Min(currentHits, hpPercentByHits.Length - 1)]);
    }

    private void EndChasePhase(string reason)
    {
        if (isPhaseEnded) return;
        isPhaseEnded = true;

        Debug.Log($"จบ Chase Phase ({reason}) -> ส่งค่าเลือด {StartingHpMultiplier * 100f}% ไปฉาก {bossBattleSceneName}");

        Invoke(nameof(LoadBossScene), transitionDelay);
    }

    private void LoadBossScene()
    {
        if (isLoadingBossScene) return;
        if (gameOverOnMaxHits && currentHits >= maxHits)
        {
            isLoadingBossScene = true;
            GameOverScene.Trigger();
            return;
        }

        if (string.IsNullOrEmpty(bossBattleSceneName)) return;
        isLoadingBossScene = true;

        StartCoroutine(PlayBossIntroThenLoad());
    }

    private IEnumerator PlayBossIntroThenLoad()
    {
        yield return PlayCutscene(bossIntroVideos, GetComponent<SceneBackgroundMusicFallback>());
        BattleContext.PrepareChaseBattle(bossBattleSceneName, StartingHpMultiplier);
        SceneManager.LoadScene(bossBattleSceneName);
    }

    public static IEnumerator PlayCutscene(VideoClip[] clips, SceneBackgroundMusicFallback fallback)
    {
        if (clips == null || !System.Array.Exists(clips, clip => clip != null))
            yield break;

        if (GameplayAudioManager.Instance != null)
            GameplayAudioManager.Instance.StopSceneAudio();
        else if (fallback != null)
            fallback.StopForCutscene();

        GameObject overlay = new GameObject("SceneTransitionCutscene", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Image));
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        Image background = overlay.GetComponent<Image>();
        background.color = Color.black;

        GameObject videoObject = new GameObject("CutsceneVideo", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter));
        videoObject.transform.SetParent(overlay.transform, false);
        RectTransform videoRect = videoObject.GetComponent<RectTransform>();
        videoRect.anchorMin = Vector2.zero;
        videoRect.anchorMax = Vector2.one;
        videoRect.offsetMin = Vector2.zero;
        videoRect.offsetMax = Vector2.zero;
        RawImage videoImage = videoObject.GetComponent<RawImage>();
        videoImage.raycastTarget = false;
        AspectRatioFitter aspect = videoObject.GetComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        VideoPlayer player = overlay.AddComponent<VideoPlayer>();
        AudioSource videoAudio = overlay.AddComponent<AudioSource>();
        player.playOnAwake = false;
        player.isLooping = false;
        player.waitForFirstFrame = true;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoAudio.playOnAwake = false;
        videoAudio.spatialBlend = 0f;
        if (GameplayAudioManager.Instance != null && GameplayAudioManager.Instance.musicGroup != null)
            videoAudio.outputAudioMixerGroup = GameplayAudioManager.Instance.musicGroup;
        else if (fallback != null)
            videoAudio.outputAudioMixerGroup = fallback.musicGroup;

        RenderTexture renderTexture = null;
        foreach (VideoClip clip in clips)
        {
            if (clip == null) continue;

            if (renderTexture != null)
            {
                player.targetTexture = null;
                videoImage.texture = null;
                renderTexture.Release();
                Object.Destroy(renderTexture);
            }

            int width = Mathf.Clamp((int)clip.width, 640, 3840);
            int height = Mathf.Clamp((int)clip.height, 360, 2160);
            renderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            renderTexture.Create();
            player.targetTexture = renderTexture;
            videoImage.texture = renderTexture;
            aspect.aspectRatio = (float)width / height;
            player.clip = clip;

            if (clip.audioTrackCount > 0)
            {
                player.EnableAudioTrack(0, true);
                player.SetTargetAudioSource(0, videoAudio);
            }
            player.Prepare();
            float prepareDeadline = Time.realtimeSinceStartup + 20f;
            while (!player.isPrepared && Time.realtimeSinceStartup < prepareDeadline && !Input.anyKeyDown)
                yield return null;
            if (Input.anyKeyDown) break;
            if (!player.isPrepared)
            {
                player.Stop();
                continue;
            }

            bool finished = false;
            VideoPlayer.EventHandler onFinished = source => finished = true;
            player.loopPointReached += onFinished;
            player.Play();

            float playDeadline = Time.realtimeSinceStartup + (float)clip.length + 5f;
            while (!finished && Time.realtimeSinceStartup < playDeadline && !Input.anyKeyDown)
                yield return null;
            player.loopPointReached -= onFinished;
            player.Stop();
            if (Input.anyKeyDown) break;
        }

        player.Stop();
        videoAudio.Stop();
        player.targetTexture = null;
        if (renderTexture != null)
        {
            renderTexture.Release();
            Object.Destroy(renderTexture);
        }
        Object.Destroy(overlay);
    }
}
