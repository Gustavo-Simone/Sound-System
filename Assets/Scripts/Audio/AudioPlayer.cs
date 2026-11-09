using UnityEngine;

/// <summary>
/// Component allowing GameObjects and UI buttons to trigger audio events
/// directly through the Unity Inspector or via static API calls.
/// </summary>
public class AudioPlayer : MonoBehaviour
{
    public enum AudioType
    {
        Music,
        SFX,
        UI
    }

    [System.Serializable]
    public class AudioEvent
    {
        public string eventName;
        public AudioType audioType = AudioType.SFX;
        public string clipName = "";
        public bool loopMusic = false;
    }

    [Header("Quick Play Settings")]
    [SerializeField] private AudioType audioType = AudioType.SFX;
    [SerializeField] private string clipName = "";
    [SerializeField] private bool playOnEnable = false;

    [Header("Audio Events Mapping")]
    [SerializeField] private AudioEvent[] audioEvents;

    private void OnEnable()
    {
        if (playOnEnable && !string.IsNullOrEmpty(clipName))
        {
            PlayAudio(audioType, clipName);
        }
    }

    [ContextMenu("Play Audio")]
    public void PlayAudio()
    {
        PlayAudio(audioType, clipName);
    }

    public void PlayAudio(AudioType type, string name)
    {
        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("[AudioPlayer] AudioManager instance not found!");
            return;
        }

        switch (type)
        {
            case AudioType.Music:
                AudioManager.Instance.PlayMusic(name);
                break;
            case AudioType.SFX:
                AudioManager.Instance.PlaySFX(name);
                break;
            case AudioType.UI:
                AudioManager.Instance.PlayUI(name);
                break;
        }
    }

    public void PlayEvent(string eventName)
    {
        if (audioEvents == null) return;

        foreach (var audioEvent in audioEvents)
        {
            if (audioEvent != null && audioEvent.eventName == eventName)
            {
                PlayAudio(audioEvent.audioType, audioEvent.clipName);
                return;
            }
        }
        Debug.LogWarning($"[AudioPlayer] Audio event '{eventName}' not found!");
    }

    public void PlayEvent(int eventIndex)
    {
        if (audioEvents != null && eventIndex >= 0 && eventIndex < audioEvents.Length)
        {
            var audioEvent = audioEvents[eventIndex];
            if (audioEvent != null)
            {
                PlayAudio(audioEvent.audioType, audioEvent.clipName);
            }
        }
        else
        {
            Debug.LogWarning($"[AudioPlayer] Audio event index {eventIndex} is out of range!");
        }
    }

    public void PlayMusicEvent(string eventName) => PlayEventByType(eventName, AudioType.Music);
    public void PlaySFXEvent(string eventName) => PlayEventByType(eventName, AudioType.SFX);
    public void PlayUIEvent(string eventName) => PlayEventByType(eventName, AudioType.UI);

    private void PlayEventByType(string eventName, AudioType type)
    {
        if (audioEvents == null) return;

        foreach (var audioEvent in audioEvents)
        {
            if (audioEvent != null && audioEvent.eventName == eventName && audioEvent.audioType == type)
            {
                PlayAudio(audioEvent.audioType, audioEvent.clipName);
                return;
            }
        }
        Debug.LogWarning($"[AudioPlayer] Audio event '{eventName}' of type {type} not found!");
    }

    // === STATIC CONVENIENCE SHORTCUTS ===
    public static void PlayMusic(string name) => AudioManager.Instance?.PlayMusic(name);
    public static void PlaySFX(string name) => AudioManager.Instance?.PlaySFX(name);
    public static void PlaySFXRandom(params string[] names) => AudioManager.Instance?.PlaySFXRandom(names);
    public static void PlayUI(string name) => AudioManager.Instance?.PlayUI(name);

    public static void StopAllMusic() => AudioManager.Instance?.StopAllMusic();
    public static void StopAllSFX() => AudioManager.Instance?.StopAllSFX();
    public static void StopAllUI() => AudioManager.Instance?.StopAllUI();

    public static void SetVolume(string exposedParam, float value) => AudioManager.Instance?.SetVolume(exposedParam, value);
}
