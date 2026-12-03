# Stack Replica (Unity)

A playable replica of **Stack** by Ketchapp, made for the DevotionVerse Unity Developer assessment.
Tap to drop a sliding slab onto the tower. Whatever hangs over the edge is cut off. Land inside a tiny window to snap a **Perfect**; enough perfects in a row and the slab grows back.

> Sections marked **[FILL IN]** are mine to write in my own words before submitting.

---

## How to run

**Play the build:** install `StackReplica.apk` on an Android phone (allow "Install unknown apps"), or run the Windows build.

**Open the project**
1. Unity **6** (6000.x) or **2022.3 LTS**, any 3D template (URP or Built-in both work).
2. Open the project, then **Tools → Stack Replica → Build Game Scene**. This creates `Assets/_Project/Scenes/Game.unity`, the settings asset and the materials, wires every reference, and adds the scene to Build Settings.
3. Press **Play**. Tap/click or press **Space** to drop. **Esc** = Android back button.
4. Android build: File → Build Profiles → Android → Switch Platform → Build.

Controls: tap anywhere = drop / start / restart · Pause button or back = pause · Back on menu = quit.

---

## Teardown of the original

[FILL IN — paste a short version of my Day-2 teardown: core loop, why it is addictive, and the systems I found.]

Key systems I found (the non-obvious ones are the point):

| System | In the original | In my replica |
|---|---|---|
| Slicing | Overhang is cut and falls | `StackBuilder.PlaceCurrent()` |
| Perfect window | Tiny tolerance, slab snaps | `perfectTolerance` |
| Combo regrow | A streak of perfects grows the slab back | `regrowAfterPerfects`, `regrowAmount` |
| Rising pitch | Each perfect plays a higher note | `AudioFeedback` (major scale) |
| Speed ramp | Slabs get slowly faster | `StackSettings.SpeedFor()` |
| Colour drift | Hue shifts every block, background follows | `StackColors` + `BackgroundColor` |
| Camera | Rises with the tower, zooms out on game over | `CameraRig` |
| Instant restart | One tap, no menus in between | `GameManager.HandleTap()` |

---

## Project structure

```
Assets/_Project/
  Scripts/
    Data/      StackSettings.cs      every tuning number (ScriptableObject)
    Core/      GameManager.cs        state, score, pause; raises events
               TapInput.cs           tap + back button (new and old Input System)
               PlacementResult.cs    what happened on a tap
               SaveSystem.cs         best score (PlayerPrefs)
               StackColors.cs        colour rules (pure functions)
               GameState.cs
    Gameplay/  StackBuilder.cs       sliding, slicing, perfects, regrow
               BlockPool.cs          re-uses block objects; returns falling pieces
               Block.cs              one slab: static or falling
    Feedback/  CameraRig.cs, BackgroundColor.cs, PerfectRing.cs, AudioFeedback.cs
    UI/        UIController.cs, SafeArea.cs
    Editor/    SceneBuilder.cs       one-click scene setup
```

**How the parts talk**

```
TapInput --Tapped--> GameManager --calls--> StackBuilder.PlaceCurrent()
                          |
                          +-- BlockPlaced / ScoreChanged / StateChanged / PauseChanged / RunReset
                                   |-> UIController     (text, panels, PERFECT popup)
                                   |-> AudioFeedback    (notes)
                                   |-> CameraRig        (rise, zoom out)
                                   |-> BackgroundColor  (colour blend)
                                   '-> PerfectRing      (ripple)
```

Design rules I followed:
- **Data separate from logic.** All numbers are in `StackSettings.asset`; feel is tuned in the Inspector.
- **One job per class.** The stack doesn't know about score or sound; feedback systems only listen.
- **No wasted work every frame.** No `Find`/`GetComponent` in `Update`. UI only changes on events. The camera and pool stop doing work when idle. Blocks are pooled and coloured with a `MaterialPropertyBlock` (one shared material). Sound clips are generated once at start.
- **Android edge cases.** 60 fps target (Android defaults to 30), back button, auto-pause when the app goes to the background, safe area for notches, portrait lock, taps on buttons don't drop blocks, short delay before restart so a late tap doesn't skip the game-over screen.

---

## What matches the original, what's different, and why

[FILL IN after side-by-side testing. Starting points:]
- Matches: one-tap loop, slicing, perfect snap, regrow, rising notes, colour drift, camera rise and game-over zoom.
- Different: no ads/IAP/themes/leaderboards (not part of the feel; cut for scope). Solid-colour background instead of a gradient. Generated tones instead of the original audio (not allowed to copy it). Simple frame ripple instead of the original glow.

---

## How I used AI

[FILL IN honestly. Example: "I used Claude to help draft the teardown structure and a first version of the scripts and the scene-builder editor tool. I then read every script, tested it, tuned the values against the original, and changed X, Y, Z myself."]

## Hours spent

[FILL IN] (roughly ___ hours)

## With another week I would

[FILL IN. Ideas: gradient background shader, slab "squash" on landing, haptics on perfect, themes/unlocks with a coin economy, cloud leaderboard, more accurate tuning from frame-by-frame video analysis.]

---

Original game © Ketchapp. This replica is for assessment only and will not be published. No art, audio or code was taken from the original.
