# Stack Replica (Unity)

A playable Unity 6 replica of Ketchapp's **Stack**, built for the DevotionVerse Nirman Pvt Ltd Unity Developer assessment.

Tap to drop a sliding slab onto the tower. Whatever hangs past the edge gets sliced off and falls. Land within the tolerance window to snap a **Perfect**; string enough perfects together and the slab starts growing back.

---

## Deliverables

- **APK + Demo Video**: [Google Drive folder](https://drive.google.com/drive/folders/1yPsZd59zAwgYDTh0COTYSIFszwRLFDBl?usp=drive_link)
- **Repo**: this GitHub repo (source + commit history)

---

## How to run it

**Android build:** Download and install the APK from the [Google Drive folder](https://drive.google.com/drive/folders/1yPsZd59zAwgYDTh0COTYSIFszwRLFDBl?usp=drive_link) on an Android phone (allow installing from unknown sources if prompted).

**Unity Editor:**
1. Open the project in **Unity 6** (`6000.x`) (built with URP; Built-in also works).
2. Run **Tools > Stack Replica > Build Game Scene** to generate/refresh `Assets/_Project/Scenes/Game.unity`, materials, and data assets (`StackSettings`, `LevelConfig`, `AdsConfig`, `UISkin`), and register the scene in Build Settings.
3. Open `Assets/_Project/Scenes/Game.unity` and press **Play**.
4. **Controls:** Tap / Left-click / **Space** to start, drop a slab, or restart. **Esc** (or Android Back) pauses during a run, returns to menu from Game Over, or quits from the menu.
5. **Building for Android:** **File > Build Profiles > Android > Switch Platform > Build** (or **Build And Run** with USB debugging enabled).

---

## Game Chosen

**Stack** (Ketchapp) — a one-tap tower-stacking game.

I picked it because the core loop is tiny but the feel is everything: timing, perfect window, combo feedback and camera all matter more than visuals. That made it realistic to polish well in 7 days with under-2-years experience, and it has several non-obvious systems (perfect tolerance, block regrow on combo streaks, rising pitch, color shift) worth demonstrating understanding of, not just visuals to copy.

---

## Teardown summary

Full Day-2 teardown: [Google Drive folder](https://drive.google.com/drive/folders/1yPsZd59zAwgYDTh0COTYSIFszwRLFDBl?usp=drive_link) (included alongside the APK and demo video).

After playing the original with a notebook open, the core loop is a 1-second tension-and-release cycle: watch a slab slide across one axis, judge alignment against the slab below, tap to cut or snap, then immediately read the next slab coming from the perpendicular axis. What keeps a 20-second game replayable for minutes is a stack of small feedback systems working together:

- **Slicing & shrinking margin:** Overhang is cut cleanly and dropped with physics (`StackBuilder.PlaceCurrent()`), so mistakes permanently shrink the landing target rather than ending the run right away.
- **Perfect snap + combo regrow:** Landing within `perfectTolerance` snaps cleanly, increments a streak, and after `regrowAfterPerfects` in a row starts widening the slab back (`regrowAmount`) toward `baseSize`.
- **Rising audio tension:** Each consecutive perfect climbs a step up a major scale (`AudioFeedback`), making streaks feel musical and misses feel abrupt.
- **Speed & colour progression:** Slab speed ramps with tower height (`StackSettings.SpeedFor()`), levels step up speed/tolerance and shift the hue (`LevelSystem`), and every block drifts the hue while the camera background blends behind it (`StackColors`, `BackgroundColor`).
- **Camera framing & quick restart:** An orthographic corner camera tracks the tower top while playing and zooms out on Game Over to show the whole tower you built (`CameraRig`), with one-tap restart after a short anti-accidental-tap delay (`restartDelay`).

---

## Project structure

```text
Assets/_Project/
  Data/        StackSettings.asset, LevelConfig.asset, AdsConfig.asset, UISkin.asset
  Materials/   Block.mat, Ring.mat
  Scenes/      Game.unity
  Scripts/
    Data/      StackSettings.cs       gameplay & camera/audio tuning (ScriptableObject)
               LevelConfig.cs         score thresholds, level difficulty, hue jump
               AdsConfig.cs           LevelPlay app key, unit IDs, interstitial cadence
               UISkin.cs              button icon sprite references
    Core/      GameManager.cs         state machine (Menu/Playing/GameOver), pause, score, events
               GameState.cs           Menu / Playing / GameOver enum
               PlacementResult.cs     readonly struct emitted on every drop
               TapInput.cs            tap + back button input (ignores UI raycasts)
               SaveSystem.cs          PlayerPrefs wrapper (best score, best level, sound, runs)
               StackColors.cs         pure HSV block & background colour helpers
               LevelSystem.cs         tracks level from score, updates StackBuilder difficulty
               IAdService.cs          ad interface keeping SDK details out of gameplay
               NullAdService.cs       safe no-op fallback when ads are unavailable
               LevelPlayAdService.cs  Unity LevelPlay rewarded + interstitial implementation
               AdScheduler.cs         interstitial cadence, cooldown, and post-continue guard
    Gameplay/  StackBuilder.cs        sliding, overlap math, slicing, perfects, regrow
               BlockPool.cs           object pool for blocks + timed release of falling debris
               Block.cs               kinematic tower slab vs. rigidbody falling piece
    Feedback/  CameraRig.cs           orthographic follow + Game Over full-tower zoom
               BackgroundColor.cs     smooth camera background colour blend
               PerfectRing.cs         pooled 4-bar ripple around perfect placements
               AudioFeedback.cs       procedural PCM tones/sweeps generated once in Awake
    UI/        UIController.cs        event-driven panels, popups, and sound icon toggle
               SafeArea.cs            notch/cutout safe-area anchoring on dimension changes
    Editor/    SceneBuilder.cs        one-click scene, UI, and asset generator
               LevelPlayDefineSync.cs toggles LEVELPLAY_SDK define based on package install
```

Data and logic stay separated: `GameManager` owns state transitions and raises C# events (`StateChanged`, `ScoreChanged`, `BlockPlaced`, `PauseChanged`, `InputBlockedChanged`, `RunReset`), while `UIController`, `LevelSystem`, `AdScheduler`, and all feedback components subscribe to those events instead of polling in `Update`. `StackBuilder` knows nothing about score, UI, audio, or ads.

**Note on commit history:** the initial build (core loop, UI, levels, ads) was committed as a single large commit while iterating quickly early in the week. All changes from there onward are committed in small, incremental steps.

---

## What matches the original, what's different, and why

**Matches the original:**
- One-tap timing loop on alternating X/Z axes with overhang slicing and physics debris.
- Tight perfect-snap window, streak-based slab regrow, and ascending musical scale on streaks.
- Continuous HSV hue drift across blocks with the background following behind.
- Corner orthographic camera rising with the tower and zooming out to frame the whole tower on Game Over.
- Level difficulty ramp, rewarded ad continue, and spaced interstitials.

**Different from the original (and why):**
- **Procedural PCM audio instead of audio files:** Generated tones/sweeps in `AudioFeedback` rather than extracting or copying original sounds, keeping the project self-contained and compliant with assessment rules.
- **Solid-colour background blend & pooled 4-bar ripple:** Used a smooth solid-colour camera blend and four reused cube bars (`PerfectRing`) instead of a custom gradient sky shader and glow particles so draw calls stay low and behaviour is easy to inspect.
- **Free PurpleRock UI icons (`UISkin`):** Used a free UI icon pack wired through a `ScriptableObject` skin rather than replicating original UI art.

**What I left out and why (scope decisions):**
- **Coins, shop, and unlockable block themes:** The brief advises earlier-career candidates to nail the core loop and feel before adding meta-systems. Building a half-balanced store or theme picker in 7 days would have taken time away from slicing feel, object pooling, and Android edge cases. Because placements already emit `PlacementResult` through `GameManager.BlockPlaced`, a `CoinWallet` listener can be added later without changing `StackBuilder`.
- **Cloud leaderboards / Google Play Games sign-in:** Left out to avoid OAuth/Play Console setup and login edge cases in an offline evaluation APK; local persistence in `SaveSystem` (`PlayerPrefs`) already tracks best score, best level, and sound preference.
- **Haptics / vibration toggle:** Cut from the initial scope so Android testing stayed focused on frame rate, audio, ads, and safe area behaviour.

---

## How I used AI

I used AI tools as pair-programming support while keeping ownership of the game feel, testing, and debugging:

- **Claude:** Used to scaffold the initial event-driven architecture (`GameManager` state machine, `StackBuilder` slicing/pooling structure, `UIController`, and the `SceneBuilder` editor tool) and to help troubleshoot build/setup issues (`LEVELPLAY_SDK` / Unity UI / Gradle dependency conflicts).
- **Antigravity:** Used to implement the `LevelSystem` / `LevelConfig` progression, `UISkin` icon wiring and sound toggle, and the `LevelPlayAdService` / `AdScheduler` integration from specs I wrote.
- **What I did personally:** Studied Ketchapp's Stack and wrote the gameplay tuning values in `StackSettings` and `LevelConfig`, set up the Unity LevelPlay dashboard and test ad unit IDs in `AdsConfig`, resolved project/build errors in Unity, ran playtests in the Editor and on Android, and recorded the walkthrough.

---

## Hours spent

Roughly 11 hours across the week:
- Research + core game loop: ~3h
- UI, levels, save system: ~2h
- Ads integration (LevelPlay dashboard, build debugging, phone testing): ~4h
- Debugging (missing UI package, null settings ref, Gradle namespace conflict): ~1h
- Feel polish, tuning, testing: ~1h
- Docs, README, video: ~1h

---

## With another week I would

- Do a frame-by-frame video comparison against the original game to refine `startSpeed`, `maxSpeed`, `perfectTolerance`, and camera follow damping.
- Add a lightweight vertical gradient background shader and a subtle squash/scale pulse when a slab snaps cleanly.
- Add haptic feedback on perfect placements with a vibration toggle saved in `SaveSystem`.
- Add a minimal coin reward on perfects (`BlockPlaced` listener) with 3–4 unlockable colour palettes.

---

*Original game © Ketchapp. This replica is for assessment purposes only and will not be published. No art, audio, or code was taken from the original.*
