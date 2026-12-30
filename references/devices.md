# Emulator and phones

## Looking at it on the Mac

Quickest for the user: `Builds/Dev.app/Contents/MacOS/NAME -screen-width 900 -screen-height 1950 -screen-fullscreen 0`. Close this window before rebuilding `Dev.app`.

**"The Unity emulator" = the Device Simulator in the Unity Editor.** When the user said "run it in the unity emulator", an Android emulator running without a window was answered with "where, nothing has opened". What was accepted: the project open in the Editor, Play Mode, a landscape Device Simulator window. Whatever you use, make sure **its window is visible in front** before saying it is open, and do not run other Unity commands on that project while the Editor is open.

The Editor uses the same save as the user. For testing, switch to a copy and then restore it.

## Android emulator

- Run it **with a window** and the Mac GPU: `nohup ~/Library/Android/sdk/emulator/emulator -avd NAME -gpu host -no-boot-anim &`. Without `-gpu host` the emulator may fall back to software rendering at 2 fps, which looks like a broken game.
- When the existing emulator is in use by other work, locked with a pattern, or its port clashes, create a new AVD (`avdmanager create avd`) with its own port (`-port 5560`).
- **Use the emulator window on the Mac and `adb`, not the T3 Code device panel.** The user asked for it directly ("open the emulator on the mac, not in t3"). Use the T3 device tools only when they ask in that conversation.
- Before tapping or installing, **look at the screen** and make sure the user is not playing: `adb -s ID shell 'timeout 8 getevent'` printing lines means there are touches. If what is showing is not this game, leave it alone. Back up the user's saves and settings before testing and restore them afterwards.
- After installing, confirm the version really changed: `adb -s ID shell dumpsys package PACKAGE | grep lastUpdateTime`. An install once failed silently and the old version was what people saw.
- OpenGL ES 3 is the first choice because Vulkan once stopped at a dark screen on the emulator. Whether that happens on phones is not known. If it still stops (seen on Android 17, `UnityGfxDeviceW` using 100 % CPU), build a test APK with OpenGL ES only and let the store build choose by itself.
- Vulkan also once hung for minutes on an Android 14 emulator while opening ASTC textures (seen inside the driver). With OpenGL ES the same game ran at once. Open the APK **without extra arguments** before handing it over: a test with `-force-gles31` proves nothing for the user.
- "App isn't responding" on first launch is usually an emulator without `-gpu host`, not the game.
- **0.5 fps and "isn't responding" with `SwiftShader` in the log** (`SystemInfo.graphicsDeviceVersion`): this emulator draws with the processor. Its pictures count, its speed does not. The first start also covers the game with "Viewing full screen"; close that before taking pictures.
- Look at the Mac's load first (`uptime`). With several emulators and a Unity build at once an emulator stops answering; then wait or shut down your own.
- A locked emulator is not yours to unlock: make a new AVD.
- `adb` disconnects by itself: `adb start-server`, repeat, and make sure the install prints "Success".

### Silent

The user is often in a meeting. All checks run without sound and without windows that steal the screen.
- Mac: `tools/unity.sh shot` is already silent. For ordinary play add `--silent`.
- Emulator: `adb -s ID shell cmd audio set-volume 3 0`, then confirm `streamVolume:0` for STREAM_MUSIC in `dumpsys audio`. `cmd media_session volume --set` fails without a message. Restore the volume when finished.
- PlayMode tests: mute through the game settings at the start of a test, and confirm the value is zero, because saved settings can turn it on again.

### Driving it from the command line

| Need | How |
|---|---|
| A reliable tap | `input swipe X Y X Y 150`; `input tap` is sometimes not read |
| Holding a button | `input keyevent --duration 1500 KEYCODE_W` |
| Tilting | `adb -s ID emu sensor set acceleration 9.0:3.9:0` and `9.0:-3.9:0` |
| Mac keys that can be held in the emulator | `hw.keyboard=yes` in the AVD, `QtRawKeyboardInput = on` in `~/.android/advancedFeatures.ini`, then a cold boot (`-no-snapshot-load`) |

The first Android build takes 5-6 minutes (IL2CPP compilation) and a few GB of disk; later ones are much faster. Run it in the background and check the free disk space (`df -h`) first.

## A real phone

An emulator proves the game runs, not that it runs smoothly. The user has no Android phone, so offer other ways: borrow one briefly, testers in a Play Store closed test, or a remote phone service. Until then, state clearly in the report that smoothness on phones is unproven. When there is a phone:

1. The user turns on Developer Options (tap Build Number 7 times) and USB debugging, plugs in the cable and approves on the phone's screen. Without a cable: send the APK through Drive or WhatsApp.
2. `adb devices -l`, then `adb -s ID install -r Builds/NAME.apk`.
3. Measure while it is being played, especially in the heaviest part:
   - `adb -s ID shell dumpsys gfxinfo PACKAGE` does not count Unity frames well. It is more reliable to log average fps and the worst frame from inside the game (test build), then read `adb logcat -s Unity`.
   - Temperature: `adb -s ID shell dumpsys battery | grep temperature` before and after 15-20 minutes.
4. Ask the user to judge what cannot be measured: control feel, vibration, sound, and whether thumbs cover the character.

60 fps means 16.7 milliseconds per frame, 30 fps means 33.3. Compare milliseconds, not fps: dropping from 60 to 50 fps is only 3.3 milliseconds, from 30 to 25 already 6.7. Look at the worst frames (99th percentile) too, not the average.

The debug panel (F1 or a four-finger tap in a test build) shows fps, the slowest 1 %, the tier, and switches off one technique at a time to find the heavy one. Write the results into the tiers in `EffectSettings` and into `CHECKLIST.md`.

First find out what is heavy: `tools/unity.sh cost` and the table "From symptom to technique" in [performance.md](performance.md). Then, if the picture itself is too expensive, reduce in this order: render scale (0.85), MSAA 4x to 2x, shadow distance and cascades, density of distant plants. Texture resolution and character shapes go last because they show the most.

The test APK uses a debug key and a package name ending in `.dev`, so it installs next to the Play Store version. Their progress is separate. Services tied to the package name (Firebase, sign-in, ads) must be registered for both names. Older projects without `.dev`: the test app must be removed first and its progress is lost, so tell the user.
