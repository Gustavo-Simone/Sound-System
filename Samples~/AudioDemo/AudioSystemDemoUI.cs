using System.Collections.Generic;
using AudioSystem;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interactive demo panel showcasing AudioManager multi-channel routing (Music, SFX, UI),
/// logarithmic AudioMixer dB scaling, and PitchRandomizer variation in real time.
/// </summary>
public class AudioSystemDemoUI : MonoBehaviour
{
    public Slider musicSlider;
    public Slider sfxSlider;
    public Text musicDbText;
    public Text sfxDbText;
    public Text statusText;
    public Text pitchReadoutText;
    public Text logText;
    public Image pitchMeterFill;
    public Image[] channelBars;

    private readonly Queue<string> recentLogs = new Queue<string>();
    private float[] barHeights;

    public static float LinearToDecibels(float linear)
    {
        return linear > 0.0001f ? Mathf.Log10(Mathf.Clamp01(linear)) * 20f : -80f;
    }

    public void SetMusicSlider(float v)
    {
        v = Mathf.Clamp01(v);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(v);
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v);
        if (musicDbText != null) musicDbText.text = $"{Mathf.RoundToInt(v * 100f)}%  ({LinearToDecibels(v):0.0} dB)";
    }

    public void SetSfxSlider(float v)
    {
        v = Mathf.Clamp01(v);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(v);
        if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(v);
        if (sfxDbText != null) sfxDbText.text = $"{Mathf.RoundToInt(v * 100f)}%  ({LinearToDecibels(v):0.0} dB)";
    }

    public void TriggerMusic(string trackName, bool playing)
    {
        if (AudioManager.Instance != null)
        {
            if (playing) AudioManager.Instance.PlayMusic(trackName, loop: true);
            else AudioManager.Instance.PauseMusic();
        }
        string state = playing ? "PLAYING (Loop)" : "PAUSED";
        if (statusText != null) statusText.text = $"Music Bus: {trackName}  [{state}]";
        AppendLog($"[Music] {(playing ? "PlayMusic" : "PauseMusic")}(\"{trackName}\") -> {state}");
        PulseBars(playing ? 0.92f : 0.15f);
    }

    public void TriggerRandomSfx(string chosenClip, float randomizedPitch)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(chosenClip);
        if (pitchReadoutText != null)
            pitchReadoutText.text = $"Last Clip: {chosenClip}   |   PitchRandomizer: {randomizedPitch:0.00}x  (Range 0.88x - 1.12x)";
        if (pitchMeterFill != null)
        {
            float norm = Mathf.InverseLerp(0.85f, 1.15f, randomizedPitch);
            pitchMeterFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(norm), 1f);
        }
        AppendLog($"[SFX] PlaySFXRandom() -> {chosenClip}  @ pitch {randomizedPitch:0.00}x");
        PulseBars(0.95f);
    }

    public void TriggerUiSound(string clipName)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUI(clipName);
        AppendLog($"[UI]  AudioPlayer.PlayUI(\"{clipName}\") -> OneShot");
        PulseBars(0.65f);
    }

    public void PulseBars(float peak)
    {
        if (channelBars == null || channelBars.Length == 0) return;
        if (barHeights == null || barHeights.Length != channelBars.Length)
            barHeights = new float[channelBars.Length];

        for (int i = 0; i < channelBars.Length; i++)
        {
            if (channelBars[i] == null) continue;
            float h = Mathf.Clamp(peak * Random.Range(0.35f, 1.0f), 0.12f, 1f);
            barHeights[i] = h;
            channelBars[i].rectTransform.anchorMax = new Vector2(1f, h);
        }
    }

    private void AppendLog(string line)
    {
        recentLogs.Enqueue(line);
        while (recentLogs.Count > 6) recentLogs.Dequeue();
        if (logText != null) logText.text = string.Join("\n", recentLogs);
    }
}
