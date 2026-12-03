# Stack Replica: step-by-step guide (Hinglish)

## 1. Project setup (pehla din, ~30 min)

1. Unity Hub → **Installs** → **Unity 6** install karo, saath mein **Android Build Support** (OpenJDK + SDK/NDK) tick karna.
2. **New project** → template **Universal 3D** → naam `StackReplica`.
3. Is zip ka `Assets/_Project` folder apne project ke `Assets/` mein daalo. `.gitignore` aur `README.md` project ke root folder mein daalo (jahan `Assets` folder hai).
4. Unity mein upar menu se **Tools → Stack Replica → Build Game Scene** dabao.
5. **Play** dabao. Click karo ya **Space** dabao to slab girega. **Esc** dabane se pause hoga.

Console mein koi lal (red) error aaye to uska screenshot bhejo, fix kar denge.

### Android pe chalana
- File → **Build Profiles** → Android → **Switch Platform**.
- Phone pe **Developer options → USB debugging** on karo, phone USB se lagao, phir **Build And Run**.
- Final APK ke liye: **Build** dabao, aur `StackReplica.apk` HR ko bhejo.

## 2. Git: chhote, honest commits

Company Git history padhegi. Isliye sab ek saath upload mat karna. Har system ko pehle **samjho**, phir add karo, phir commit karo:

| Order | Kya add karo | Commit message |
|---|---|---|
| 1 | `.gitignore`, empty project | `Project setup` |
| 2 | `StackSettings`, `GameState`, `PlacementResult` | `Add settings asset and core types` |
| 3 | `Block`, `BlockPool` | `Add pooled blocks` |
| 4 | `StackBuilder` (sirf movement + cut) | `Slab slides and gets sliced` |
| 5 | `TapInput`, `GameManager` | `Tap to drop, score, game over` |
| 6 | Perfect + regrow (StackBuilder mein) | `Perfect snap and combo regrow` |
| 7 | `CameraRig` | `Camera follows tower, zoom out on game over` |
| 8 | `AudioFeedback` | `Generated audio with rising pitch` |
| 9 | `BackgroundColor`, `StackColors`, `PerfectRing` | `Colour drift and perfect ripple` |
| 10 | `UIController`, `SafeArea`, `SaveSystem`, `SceneBuilder` | `Menus, pause, best score` |
| 11+ | Tuning ke changes | `Tune perfect tolerance to match original` etc. |

Tuning karte waqt jo bhi badlo (jaise speed, tolerance), uska alag commit banao. Yeh "honest history" dikhata hai.

## 3. Tuning: asli game se match karna (Feel = 25%)

Saare numbers `Assets/_Project/Data/StackSettings.asset` mein hain. Play mode mein badlo aur turant fark dekho. (Play mode mein ScriptableObject ke changes save rehte hain, dhyan rakhna.)

- Slab bahut tez lag rahi hai? `startSpeed` / `maxSpeed` kam karo.
- Perfect bahut aasaan hai? `perfectTolerance` kam karo (0.05).
- Camera bahut paas ya door hai? `cameraHalfWidth` badlo.
- Asli game ki video ko slow-motion mein dekho, aur gino ki ek slab ek side se doosri side tak kitne second mein jaati hai.

## 4. Interview prep: har script ek line mein

| Script | Ek line mein |
|---|---|
| `StackSettings` | Saare tuning numbers. Code mein koi magic number nahi. |
| `GameManager` | Referee: state (Menu/Playing/GameOver), score, pause. Events bhejta hai. |
| `TapInput` | Tap aur back button pakadta hai. Button ke upar tap ignore karta hai. |
| `StackBuilder` | Asli game logic: slide, cut, perfect, regrow. |
| `BlockPool` | Blocks ko destroy nahi karta, dobara use karta hai (garbage nahi banta). |
| `Block` | Ek slab: tower mein static, gir raha ho to physics wala. |
| `CameraRig` | Tower ke saath upar jaata hai. Game over pe zoom out karta hai. |
| `AudioFeedback` | Sound code se banta hai. Har perfect pe sur upar jaata hai. |
| `UIController` | Events sunke text aur panels badalta hai. |

**Cutting ka math (zaroor yaad rakhna):**
```
delta   = slab ki position − neeche wali slab ki position (moving axis pe)
overlap = size − |delta|
agar |delta| <= perfectTolerance  → PERFECT: snap, kuch nahi kata
agar overlap < minOverlap         → MISS: game over
warna: bacha hua hissa = overlap, uska centre = neeche ka centre + delta/2
       kata hua hissa  = |delta|, woh gir jaata hai
```

**Interview mein live yeh poochh sakte hain, aur kahan change karna hai:**
- "Perfect window bada karo" → `StackSettings.perfectTolerance`
- "Har 10 score pe speed thodi kam ho jaye" → `StackSettings.SpeedFor()`
- "Perfect pe phone vibrate ho" → `UIController` ya ek naya listener `BlockPlaced` pe, `Handheld.Vibrate()`
- "Coins add karo (har perfect = 1 coin)" → naya `CoinWallet` class jo `BlockPlaced` sune + `SaveSystem` mein save + UI text
- "Slab ek hi axis pe chale" → `StackBuilder.SpawnNext()` mein `movingOnX = !movingOnX` hata do
- "Slow-motion power-up" → `Time.timeScale` ya `speed` ko kuch second ke liye kam karo

Inme se 2–3 khud practice karke dekho. Interview ke 20 min ke live change mein yahi kaam aayega.

## 5. Video (3–5 min)
1. 0:00–1:00: asli Stack aur tumhara replica side by side (screen recording).
2. 1:00–2:00: kya match karta hai, kya cut kiya aur kyun.
3. 2:00–4:30: `StackBuilder.PlaceCurrent()` ka walkthrough (cutting math), phir events wala design.
