# Butterfly Garden: Android build

## The APK

| | |
|---|---|
| File | `C:\Users\(msi)\Documents\Unity\Butterfly\Builds\Android\ButterflyGarden.apk` |
| Size | 62.2 MB (65,255,195 bytes) |
| Built | 2026-10-28 21:02, Unity 6000.3.24f1, IL2CPP, 0 errors |
| SHA-256 | `CDEECCDCC4B68D879B03062738813D8BC0B247EB1502B24F83FF72C274CCDF4F` |
| Signature | APK Signature Scheme v2, verified with `apksigner`. Signed with Unity's **debug** key (fine for side-loading, not for Google Play). |

Rebuild any time with **Butterfly Garden → Android → Build APK**. That also writes `Docs/android_build_report.txt`.

## Install on a phone

1. Copy `ButterflyGarden.apk` to the phone (USB, cloud drive or messaging app), then open it.
2. If Android asks, allow **Install unknown apps** for the app you opened it with. This is a debug-signed APK, so Play Protect may also show a warning; choose **Install anyway**.
3. Open **Butterfly Garden** from the app drawer.

Or, with USB debugging enabled:

```
adb install -r Builds\Android\ButterflyGarden.apk
```

Requirements: Android 7.1 (API 25) or newer, ARM64 or ARMv7 CPU, Vulkan or OpenGL ES 3.

## Android configuration (verified in the built APK with `aapt2 dump badging`)

| Setting | Value |
|---|---|
| Package ID | `com.butterflygarden.puzzle` |
| Display name | Butterfly Garden |
| Version | 1.0.0 (code 1) |
| Min SDK | 25 (Android 7.1), the lowest Unity 6.3 supports |
| Target / compile SDK | 35 (Android 15) |
| Architectures | arm64-v8a, armeabi-v7a |
| Orientation | Portrait only (`android.hardware.screen.portrait`) |
| Graphics | Vulkan, OpenGL ES 3 fallback |
| Icon | Original painted icon, plus an Android adaptive icon (foreground/background) in `Assets/Art/AppIcon` |
| Permissions | `android.permission.VIBRATE` for haptic feedback. It is a normal install-time permission: Android never shows a prompt, and the player can turn vibration off in Settings. The only other entry is `com.butterflygarden.puzzle.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION`, a signature-level permission private to the app that AndroidX adds automatically; it is never shown to the player. No INTERNET permission. |

**INTERNET removed:** Unity added `android.permission.INTERNET` automatically because two packages already in the project (glTFast and the MCP editor bridge) reference networking code. The game never uses the network, so `Assets/Scripts/Editor/StripUnneededPermissions.cs` removes it from the generated manifest. Confirmed in the final APK.

**Textures** use ASTC 4×4 on Android (about a quarter of the 12.6 MB uncompressed size).

## What was tested, and how

**No Android phone or emulator was available.** `adb devices` listed nothing, and no emulator or system image is installed. **The APK has not been installed or run on Android yet.** Everything below was tested in the Unity Editor, using the same code that is compiled into the APK.

* **APK checks:** the build succeeds, the APK file exists, the manifest values and permissions are as listed above, and the signature verifies. The APK's compiled code contains the latest fixes (checked by finding the fix strings in `global-metadata.dat` inside the APK).
* **EditMode tests: 40/40 pass.** Rules, solver, dead ends, generation and verification of levels 1–100 plus distant levels, seed reproducibility, daily puzzles, difficulty bounds, generation time (worst 218 ms at level 750 on desktop), gem formulas, duplicate-reward prevention, boosters, undo/restart, daily claim limits, save/restore, cosmetics.
* **PlayMode tests: 5/5 pass.** These run in the real scene:
  * Plays levels 1–20 through the real tap path and buttons, using undo, hint, reveal + "Play this move", clear stone, assist from inventory and from gems, and an unaffordable assist (correctly refused, nothing charged). Checks milestone gems and that the save on disk matches memory.
  * **Relaunch:** progress, unlocked levels, gems, daily-claim lock, settings (music, tips, reduced motion) and the equipped cosmetic are all restored after reloading the game.
  * A generated level restores exactly (same layout) after a relaunch.
  * **Performance:** while auto-playing levels 200–201 (7×9 boards), the average frame was 16.7 ms (60 fps vsync), the worst 21.9 ms, with no garbage collections. On an idle board, the game's 28 per-frame methods allocate **0 bytes per frame**.
* **Mobile UI** at 720×1280 (16:9), 1080×2400 (20:9) with a simulated notch and gesture bar, and 1536×2048 (tablet). Screenshots are in `Docs/screenshots/mobile`. Fixed during this pass:
  * Day 7 tile overlapping Day 6 on the daily gift
  * Gem bonus text wrapping inside the reward pill
  * Booster shop text running under price buttons
  * "Equipped" label wrapping
  * Long popup titles overflowing the ribbon (titles and buttons now shrink to fit)
  * Confirm-dialog cost text wrapping
  * The bonus line hidden behind the Next button

## Still untested (needs a real device)

* Installing and launching the APK on any Android device or emulator.
* Real touch input: the tap-to-cell mapping and button presses were tested with simulated taps in the Editor, not fingers.
* Real device safe areas and notches (simulated in the Editor only), and Android system back-button behavior (Escape is mapped to Back, untested on a phone).
* Frame rate, memory, battery and heat on phone hardware, and level-generation time on a phone CPU (expected to be several times slower than desktop; it runs on a background thread with a loading animation and the next level prefetched).
* Audio output on a phone speaker, app pause/resume and saving when the app is backgrounded or killed by Android.
* ARMv7 (32-bit) devices and very old GPUs.
* Google Play release signing (needs your own keystore; this build uses the debug key).

## Project changes made for Android

* Player Settings: package ID, version 1.0.0/1, min SDK 25, target SDK 35, IL2CPP, ARM64 + ARMv7, portrait only, no forced internet/SD-card permissions, render outside safe area (the UI applies safe-area insets itself), app icon and adaptive icon.
* Active build platform in the Editor is now **Android**.
* New files: `Assets/Scripts/Editor/AndroidBuildTools.cs`, `Assets/Scripts/Editor/StripUnneededPermissions.cs`, `Assets/Art/AppIcon/*`, `Assets/Scripts/Game/Debug/PerfProbe.cs`, `Assets/Tests/PlayMode/PerformanceTests.cs`.
* Art importers: Android ASTC 4×4 override added to the baked sprites.
* No source files or assets were deleted. A full backup of `Assets`, `Packages`, `ProjectSettings` and `Docs` from before these changes is in `C:\Users\(msi)\Documents\Unity\Butterfly_Backup_20261028`.
