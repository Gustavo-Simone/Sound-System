# Unity Sound & Audio Architecture

[![Unity 2022.3+](https://img.shields.io/badge/Unity-2022.3+-black.svg?style=flat&logo=unity)](https://unity.com/)
[![C# 9.0+](https://img.shields.io/badge/C%23-9.0+-blue.svg)](https://docs.microsoft.com/dotnet/csharp/)
[![AudioMixer](https://img.shields.io/badge/Audio-AudioMixer_DSP-orange.svg)](https://docs.unity3d.com/Manual/AudioMixer.html)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![Architecture: SOLID](https://img.shields.io/badge/Architecture-SOLID_Design-purple.svg)](#solid-principles-in-practice)

A high-performance, modular audio architecture for Unity engineered with **SOLID principles**, decoupled channel routing, dynamic pitch randomization, and seamless **AudioMixer** integration.

Originally battle-tested in *Jetlancer Survival* and adapted for real-time physics simulation in *Space Pool*.

<p align="center">
  <img src="Docs/Images/audio-system-demo.gif" alt="Unity Sound System live mixer and PitchRandomizer demo" width="760">
  <br/><em>Real-time AudioMixer logarithmic dB bus scaling, PlaySFXRandom, and PitchRandomizer modulation.</em>
</p>

| AudioMixer Buses (Logarithmic dB) | PitchRandomizer & Event Stream |
| :---: | :---: |
| ![AudioMixer Demo](Docs/Images/audio-mixer-demo.png) | ![Pitch Randomizer](Docs/Images/pitch-randomizer.png) |

---

## 🛠 What It Does & How It Works

### 1. What It Does
- **Multi-Channel Audio Routing**: Segregates audio into distinct channels (**Music**, **SFX**, and **UI**) with individual bus volume controls and global pause/resume overrides.
- **Organic Pitch Randomization**: Automatically applies customizable random pitch scaling (`PitchRandomizer`) to repetitive sound effects (e.g. impacts, gunshots, collisions) to eliminate acoustic ear fatigue.
- **Logarithmic Decibel Conversions**: AudioMixer attenuation follows human logarithmic hearing curves ($dB = 20 \log_{10}(V)$), ensuring linear slider response with zero clipping or harsh drop-offs.
- **Multi-Variation Clip Shuffling**: Supports random clip selection (`PlaySFXRandom`) across multiple sound variations for organic audio feedback.
- **Zero-Code Inspector Triggering**: The `AudioPlayer` component enables designers to bind UI buttons, animations, and UnityEvents directly to sound triggers without touching script code.

### 2. How It Works (Technical Overview)
- **Hierarchy-Driven Audio Dictionary**: Under dedicated parent nodes (`musicRoot`, `sfxRoot`, `uiRoot`), individual `AudioSource` children are cached in $O(1)$ hash maps on initialization, preventing costly runtime `GetComponent` or `Find` lookups.
- **Non-Allocating Sound Playback**: Uses `AudioSource.PlayOneShot` for overlapping transient sounds (collisions, gunshots) and dedicated looping sources for music tracks and ambient beds.
- **Persistent Settings**: Automatically persists volume preferences across game sessions using `PlayerPrefs` and synchronizes with exposed AudioMixer groups.

---

## 🏗 Architecture Overview

```mermaid
flowchart TD
    subgraph View & Gameplay Layer
        P["Player / Physics Controller<br/>(e.g., Space Pool / Jetlancer)"]
        UI["UI Buttons & UnityEvents"]
        AP["AudioPlayer Component<br/>(Inspector Quick-Play)"]
    end

    subgraph Audio Engine Core
        AM["AudioManager (Singleton)<br/>Channel Dicts (Music, SFX, UI)"]
        PR["PitchRandomizer<br/>(Min/Max Random Pitch Range)"]
    end

    subgraph Audio Processing & DSP
        Mixer["Unity AudioMixer<br/>Master / Music / SFX / UI Groups"]
        DSP["DSP Lowpass / Filters"]
        Output["Hardware Audio Output"]
    end

    P -->|PlaySFX / PlaySFXRandom| AM
    UI -->|UnityEvent| AP
    AP -->|Triggers| AM
    AM -->|Applies Pitch Range| PR
    PR -->|Feeds AudioSource| Mixer
    AM -->|Sets Logarithmic dB Volume| Mixer
    Mixer --> DSP
    DSP --> Output
```

### SOLID Principles in Practice

| Principle | How It's Applied |
| :--- | :--- |
| **Single Responsibility (SRP)** | `AudioManager` manages audio lifecycle and channel routing; `PitchRandomizer` calculates acoustic variance; `AudioPlayer` bridges scenes and Inspector events; `MainAudioMixer` governs DSP effects. |
| **Open-Closed (OCP)** | New sound effects and variations can be dropped into the hierarchy or added as clips **without modifying any existing C# code**. |
| **Liskov Substitution (LSP)** | Audio event triggers behave predictably across UI, physics, and gameplay objects via uniform `AudioPlayer` contracts. |
| **Interface Segregation (ISP)** | Callers interact only with the relevant channel methods (`PlaySFX`, `PlayMusic`, `PlayUI`) rather than exposing raw engine buffers. |
| **Dependency Inversion (DIP)** | Gameplay components call high-level sound contracts (`AudioPlayer.PlaySFX(...)` or `AudioManager.Instance`) rather than holding tight coupling to low-level Unity AudioSources. |

---

## 🎲 Organic Sound Design: Pitch Randomization

In physics-intensive games (such as billiards or rapid arcade shooters), hearing the exact same audio wave consecutively creates robotic "machine-gun" artifacting. 

The attached [`PitchRandomizer`](Assets/Scripts/Audio/PitchRandomizer.cs) component applies a randomized pitch multiplier on every trigger:

$$f_{\text{playback}} = f_{\text{base}} \times \text{Random}(\text{minPitch}, \text{maxPitch})$$

```csharp
// Example: Configurable via Inspector
[Range(0.1f, 3.0f)] public float minPitch = 0.88f;
[Range(0.1f, 3.0f)] public float maxPitch = 1.12f;
```

---

## 🚀 Quick Start Guide

### 1. In the Inspector (Zero Code)
1. Add the `AudioManager` prefab to your initial boot scene.
2. Under the `SFX` child transform, add a GameObject with an `AudioSource` and assign your `.wav` clip.
3. Attach [`PitchRandomizer`](Assets/Scripts/Audio/PitchRandomizer.cs) to the GameObject to give it natural acoustic variance.
4. On any UI Button or UnityEvent, add an [`AudioPlayer`](Assets/Scripts/Audio/AudioPlayer.cs) component and call `PlayAudio()`.

### 2. In Code
```csharp
// Play a sound effect with pitch randomization
AudioManager.Instance.PlaySFX("Ball_Hit_01");

// Pick randomly from multiple clip variations
AudioManager.Instance.PlaySFXRandom("Ball_Hit_01", "Ball_Hit_02", "Ball_Hit_03");

// Play background music with loop
AudioManager.Instance.PlayMusic("SpaceAmbience", loop: true);

// Adjust volumes (automatically maps to AudioMixer logarithmic dB)
AudioManager.Instance.SetSFXVolume(0.85f);
AudioManager.Instance.SetMusicVolume(0.70f);

// Pause or Resume during game pause menu
AudioManager.Instance.PauseEverything();
AudioManager.Instance.ResumeEverything();
```

---

## 📦 Installation

### Option 1: Unity Package Manager (Git URL)
1. Open **Window > Package Manager** in Unity.
2. Click **+** -> **Add package from git URL...**
3. Enter:
   ```text
   https://github.com/Gustavo-Simone/Sound-System.git
   ```

### Option 2: Direct Copy
Copy `Assets/Scripts/Audio/` and `Assets/Audio/MainAudioMixer.mixer` into your Unity project's `Assets/` folder.

---

## 🎮 Production Showcase

This audio system powers the acoustic landscape of multiple titles:
- **Jetlancer Survival**: Rapid laser firing, explosive impact dampening, dynamic lowpass filter modulation during shield overdrive.
- **Space Pool**: Multi-variation zero-gravity billiard collisions, crisp cue tip strikes, and pocket/socket gravitational captures.

---

## 📄 License
Released under the [MIT License](LICENSE).
