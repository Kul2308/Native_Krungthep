using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Plays a local fallback when a gameplay scene is opened directly without the persistent audio manager.
/// </summary>
public class SceneBackgroundMusicFallback : MonoBehaviour
{
    public AudioMixer mixer;
    public AudioMixerGroup musicGroup;
    public AudioClip[] playlist;
    [Range(0f, 1f)] public float volume = 0.55f;

    static AudioClip previousTrack;
    AudioSource localSource;

    void Start()
    {
        // Normal gameplay already has the persistent manager from Main_Menu or SampleScene.
        if (GameplayAudioManager.Instance != null)
        {
            GameplayAudioManager.Instance.EnsureBackgroundMusicForActiveScene();
            enabled = false;
            return;
        }

        localSource = GetComponent<AudioSource>();
        if (localSource == null) localSource = gameObject.AddComponent<AudioSource>();

        localSource.playOnAwake = false;
        localSource.loop = true;
        localSource.volume = volume;
        localSource.spatialBlend = 0f;
        localSource.ignoreListenerPause = true;

        if (mixer != null)
        {
            if (musicGroup == null)
            {
                AudioMixerGroup[] groups = mixer.FindMatchingGroups("");
                musicGroup = System.Array.Find(groups, group => group.name == "Music");
            }

            float savedVolume = Mathf.Clamp(PlayerPrefs.GetFloat("MusicVol", 1f), 0.0001f, 1f);
            mixer.SetFloat("MusicVol", Mathf.Log10(savedVolume) * 20f);
        }

        localSource.outputAudioMixerGroup = musicGroup;
        AudioClip track = PickTrack();
        if (track == null) return;

        localSource.clip = track;
        localSource.Play();
    }

    public void StopForCutscene()
    {
        if (localSource != null)
            localSource.Stop();
    }

    AudioClip PickTrack()
    {
        if (playlist == null || playlist.Length == 0) return null;

        int first = Random.Range(0, playlist.Length);
        for (int offset = 0; offset < playlist.Length; offset++)
        {
            AudioClip candidate = playlist[(first + offset) % playlist.Length];
            if (candidate != null && (playlist.Length == 1 || candidate != previousTrack))
            {
                previousTrack = candidate;
                return candidate;
            }
        }

        return null;
    }
}
