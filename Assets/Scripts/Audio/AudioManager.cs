using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using AudioSystem;

/// <summary>
/// Centralized audio manager managing Music, SFX, and UI channels.
/// Features AudioMixer integration, logarithmic dB volume conversions,
/// pitch randomization support, persistent PlayerPrefs volume settings, and playback controls.
/// </summary>
[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer Configuration")]
    [SerializeField] private AudioMixer masterMixer;

    [Header("Audio Hierarchy Roots")]
    [SerializeField] private Transform musicRoot;
    [SerializeField] private Transform sfxRoot;
    [SerializeField] private Transform uiRoot;

    [Header("Lifecycle & Autoplay")]
    [SerializeField] private bool persistAcrossScenes = true;
    [SerializeField] private string autoPlayMusicTrack = "";
    [SerializeField] private bool autoPlayMusicLoop = true;

    [Header("Events")]
    [SerializeField] private UnityEvent onMusicEnd;

    public const string MUSIC_VOLUME_KEY = "MusicVolume";
    public const string SFX_VOLUME_KEY = "SFXVolume";

    public float MusicVolume { get; private set; } = 1f;
    public float SFXVolume { get; private set; } = 1f;

    private readonly Dictionary<string, AudioSource> musicDict = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AudioSource> sfxDict = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AudioSource> uiDict = new(StringComparer.OrdinalIgnoreCase);

    private AudioSource currentMusicSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (persistAcrossScenes && transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }

        InitializeSources();

        MusicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 1f);
        SFXVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
        SetMusicVolume(MusicVolume);
        SetSFXVolume(SFXVolume);
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(autoPlayMusicTrack))
        {
            PlayMusic(autoPlayMusicTrack, autoPlayMusicLoop);
        }
    }

    /// <summary>
    /// Explicitly assigns the root transforms for Music, SFX, and UI channels and refreshes cached sources.
    /// </summary>
    public void SetRoots(Transform music, Transform sfx, Transform ui)
    {
        musicRoot = music;
        sfxRoot = sfx;
        uiRoot = ui;
        InitializeSources();
    }

    /// <summary>
    /// Refreshes and caches all child AudioSources under Music, SFX, and UI root transforms.
    /// Auto-resolves child transforms named "Music", "SFX", and "UI" if not explicitly set.
    /// </summary>
    public void InitializeSources()
    {
        if (musicRoot == null) musicRoot = transform.Find("Music");
        if (sfxRoot == null) sfxRoot = transform.Find("SFX");
        if (uiRoot == null) uiRoot = transform.Find("UI");

        CacheSources(musicRoot, musicDict);
        CacheSources(sfxRoot, sfxDict);
        CacheSources(uiRoot, uiDict);
    }

    private void CacheSources(Transform root, Dictionary<string, AudioSource> dict)
    {
        if (root == null) return;

        dict.Clear();
        foreach (Transform child in root)
        {
            var src = child.GetComponent<AudioSource>();
            if (src != null)
            {
                dict[child.name] = src;
            }
        }
    }

    /// <summary>
    /// Registers an AudioSource dynamically at runtime into the specified channel dictionary.
    /// </summary>
    public void RegisterSource(string channelName, AudioSource source, string channel = "SFX")
    {
        if (source == null || string.IsNullOrEmpty(channelName)) return;

        switch (channel.ToUpperInvariant())
        {
            case "MUSIC":
                musicDict[channelName] = source;
                break;
            case "UI":
                uiDict[channelName] = source;
                break;
            default:
                sfxDict[channelName] = source;
                break;
        }
    }

    // ==========================================
    // MUSIC CONTROLS
    // ==========================================

    public void PlayMusic(string name, bool loop = false, Action onEndCallback = null)
    {
        if (string.IsNullOrEmpty(name)) return;

        if (!musicDict.TryGetValue(name, out var src) || src == null)
        {
            // Auto-fallback 1: Check musicRoot
            if (musicRoot == null) musicRoot = transform.Find("Music");
            if (musicRoot != null)
            {
                Transform child = musicRoot.Find(name);
                if (child != null)
                {
                    src = child.GetComponent<AudioSource>();
                    if (src != null) musicDict[name] = src;
                }
            }

            // Auto-fallback 2: Search any child under musicRoot or this transform by name or clip name
            if (src == null)
            {
                var searchRoot = musicRoot != null ? musicRoot : transform;
                foreach (var audioSource in searchRoot.GetComponentsInChildren<AudioSource>(true))
                {
                    if (string.Equals(audioSource.gameObject.name, name, StringComparison.OrdinalIgnoreCase) ||
                        (audioSource.clip != null && string.Equals(audioSource.clip.name, name, StringComparison.OrdinalIgnoreCase)))
                    {
                        src = audioSource;
                        musicDict[name] = src;
                        break;
                    }
                }
            }
        }

        if (src != null)
        {
            if (currentMusicSource == src && src.isPlaying)
            {
                src.loop = loop;
                return;
            }

            StopAllMusic();
            src.loop = loop;
            currentMusicSource = src;

            if (!loop && (onEndCallback != null || onMusicEnd.GetPersistentEventCount() > 0))
            {
                StartCoroutine(WaitForMusicEnd(src, onEndCallback));
            }

            src.Play();
        }
        else
        {
            Debug.LogWarning($"[AudioManager] Music track '{name}' not found!");
        }
    }

    public void PlayMusic(string name)
    {
        PlayMusic(name, false, null);
    }

    private IEnumerator WaitForMusicEnd(AudioSource source, Action callback)
    {
        if (source == null || source.clip == null) yield break;

        float playbackTime = 0f;
        float clipLength = source.clip.length;

        while (playbackTime < clipLength && source != null && source.isPlaying)
        {
            playbackTime += Time.unscaledDeltaTime;
            yield return null;
        }

        callback?.Invoke();
        onMusicEnd?.Invoke();
    }

    public void StopAllMusic()
    {
        foreach (var m in musicDict.Values)
        {
            if (m != null) m.Stop();
        }
        currentMusicSource = null;
    }

    public void PauseMusic()
    {
        foreach (var m in musicDict.Values)
        {
            if (m != null && m.isPlaying)
            {
                m.Pause();
                currentMusicSource = m;
                return;
            }
        }
    }

    public void UnPauseMusic()
    {
        if (currentMusicSource != null)
        {
            currentMusicSource.UnPause();
        }
        else
        {
            ResumeMusic();
        }
    }

    public void PauseMusic(string key)
    {
        if (musicDict.TryGetValue(key, out var source) && source != null && source.isPlaying)
        {
            source.Pause();
        }
    }

    public void UnpauseMusic(string key)
    {
        if (musicDict.TryGetValue(key, out var source) && source != null)
        {
            source.UnPause();
        }
    }

    public void ResumeMusic()
    {
        foreach (var m in musicDict.Values)
        {
            if (m != null) m.UnPause();
        }
    }

    // ==========================================
    // SFX CONTROLS
    // ==========================================

    /// <summary>
    /// Plays an SFX by child GameObject name. Automatically applies pitch variation if a PitchRandomizer is attached.
    /// </summary>
    public void PlaySFX(string name)
    {
        if (string.IsNullOrEmpty(name)) return;

        if (!sfxDict.TryGetValue(name, out var src) || src == null)
        {
            // Auto-fallback 1: Check sfxRoot
            if (sfxRoot == null) sfxRoot = transform.Find("SFX");
            if (sfxRoot != null)
            {
                Transform child = sfxRoot.Find(name);
                if (child != null)
                {
                    src = child.GetComponent<PitchRandomizer>() != null ? child.GetComponent<AudioSource>() : child.GetComponent<AudioSource>();
                    if (src != null) sfxDict[name] = src;
                }
            }

            // Auto-fallback 2: Search any child in this AudioManager hierarchy
            if (src == null)
            {
                foreach (var audioSource in GetComponentsInChildren<AudioSource>(true))
                {
                    if (string.Equals(audioSource.gameObject.name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        src = audioSource;
                        sfxDict[name] = src;
                        break;
                    }
                }
            }
        }

        if (src != null)
        {
            var pitchRandomizer = src.GetComponent<PitchRandomizer>();
            if (pitchRandomizer != null)
            {
                pitchRandomizer.ApplyRandomPitch();
            }

            if (pitchRandomizer != null && pitchRandomizer.restartOnReplay)
            {
                src.Play();
            }
            else if (src.clip != null)
            {
                src.PlayOneShot(src.clip);
            }
            else
            {
                src.Play();
            }
        }
        else
        {
            Debug.LogWarning($"[AudioManager] SFX '{name}' not found!");
        }
    }

    /// <summary>
    /// Randomly selects one SFX name from the provided list and plays it.
    /// Great for organic variation on impacts and collisions.
    /// </summary>
    public void PlaySFXRandom(params string[] names)
    {
        if (names == null || names.Length == 0) return;
        string chosen = names[UnityEngine.Random.Range(0, names.Length)];
        PlaySFX(chosen);
    }

    public bool HasSFX(string name)
    {
        return sfxDict.ContainsKey(name);
    }

    public void StopAllSFX()
    {
        foreach (var s in sfxDict.Values)
        {
            if (s != null) s.Stop();
        }
    }

    public void PauseSFX()
    {
        foreach (var s in sfxDict.Values)
        {
            if (s != null && s.isPlaying) s.Pause();
        }
    }

    public void ResumeSFX()
    {
        foreach (var s in sfxDict.Values)
        {
            if (s != null) s.UnPause();
        }
    }

    // ==========================================
    // UI CONTROLS
    // ==========================================

    public void PlayUI(string name)
    {
        if (uiDict.TryGetValue(name, out var src) && src != null)
        {
            if (src.clip != null)
            {
                src.PlayOneShot(src.clip);
            }
            else
            {
                src.Play();
            }
        }
        else
        {
            Debug.LogWarning($"[AudioManager] UI sound '{name}' not found!");
        }
    }

    public void StopAllUI()
    {
        foreach (var u in uiDict.Values)
        {
            if (u != null) u.Stop();
        }
    }

    public void PauseUI()
    {
        foreach (var u in uiDict.Values)
        {
            if (u != null && u.isPlaying) u.Pause();
        }
    }

    public void ResumeUI()
    {
        foreach (var u in uiDict.Values)
        {
            if (u != null) u.UnPause();
        }
    }

    // ==========================================
    // GLOBAL CONTROLS
    // ==========================================

    public void PauseEverything()
    {
        PauseMusic();
        PauseSFX();
        PauseUI();
    }

    public void ResumeEverything()
    {
        ResumeMusic();
        ResumeSFX();
        ResumeUI();
    }

    public void StopEverything()
    {
        StopAllMusic();
        StopAllSFX();
        StopAllUI();
    }

    // ==========================================
    // MIXER & VOLUME
    // ==========================================

    public void SetVolume(string exposedParam, float value)
    {
        if (masterMixer == null || string.IsNullOrEmpty(exposedParam)) return;
        float db = value > 0.0001f ? Mathf.Log10(Mathf.Clamp01(value)) * 20f : -80f;
        masterMixer.SetFloat(exposedParam, db);
    }

    public void SetMusicVolume(float volume)
    {
        MusicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, MusicVolume);

        float db = MusicVolume > 0.0001f ? Mathf.Log10(MusicVolume) * 20f : -80f;
        bool setOnMixer = masterMixer != null && masterMixer.SetFloat("MusicVolume", db);

        if (!setOnMixer)
        {
            foreach (var src in musicDict.Values)
            {
                if (src != null) src.volume = MusicVolume;
            }
        }
    }

    public void SetSFXVolume(float volume)
    {
        SFXVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, SFXVolume);

        float db = SFXVolume > 0.0001f ? Mathf.Log10(SFXVolume) * 20f : -80f;
        bool setOnMixer = masterMixer != null && masterMixer.SetFloat("SFXVolume", db);

        if (!setOnMixer)
        {
            foreach (var src in sfxDict.Values)
            {
                if (src != null) src.volume = SFXVolume;
            }
            foreach (var src in uiDict.Values)
            {
                if (src != null) src.volume = SFXVolume;
            }
        }
    }
}
