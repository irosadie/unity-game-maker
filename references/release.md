# Git, release and promotion

## Git

Commit and push only when asked. First check what would go in: `Library/`, `Builds/`, `Captures/`, APK, AAB and keystore must not be included (already in `.gitignore`). When the project has no repo yet and the user asks for a push, create a **private** repo named after the project folder (`gh repo create NAME --private --source=. --remote=origin --push`), then state its name and that it is private.

## "Is it ready to upload?"

Do not agree straight away. Run `scripts/check_apk.sh Builds/NAME.apk`, open the icon image it produces, then answer what is already safe and what stands in the way. In Sluncur the game was good, but its icon was still the Unity logo and its key was still the debug key.

| Requirement | How to meet it |
|---|---|
| Your own icon | `Assets/Game/Icon.png` 1024x1024, then `tools/unity.sh setup`. That is a plain icon; Android 8+ shrinks it inside a frame, so for release also make an adaptive icon (separate foreground and background) and look at it on the home screen |
| Final package name | cannot change after the first upload; confirm with the user. See "Package name" |
| No imitation of brands or institutions | see "Real names and emblems" |
| Licenses that must ship along | the texts of MIT, OFL, Apache and the like are inside the app or on a credits page. CC BY needs three things: the author's name, links to the work and its license, and a "modified" note. NARIK's way: the Credits screen holds the summary, a "License text" button reads `Resources/licenses.txt`. Match it with `docs/LICENSES.md` whenever an asset is added |
| An AAB with your own key | see "Keys" |
| Target API, 64-bit, 16 KB pages | checked by `check_apk.sh`. Google's rules change every year, so check the official page |
| Version number rises with every upload | `GAME_VERSION_CODE=2 tools/unity.sh aab` |
| No fake ads or store | compiled only into development builds |
| Data consent matches reality | do not ask for consent for data that is never sent |
| Store listing | privacy policy, data safety form, age rating, target age, description, 512 icon, 1024x500 feature image, screenshots |
| Tried on a phone | devices.md |

**Personal** Play Console accounts created after 13 November 2023 must run a closed test with at least 12 testers for 14 days in a row ([Google's rule](https://support.google.com/googleplay/android-developer/answer/14151465)). Ask about the account type early because this adds about two to three weeks.

### Keys

A lost key makes updating the app a struggle, so the user holds and backs it up (file and password) outside this Mac. Passwords never go into git, chat or logs. There are two ways:

**Automatic** (used in Antar Ompreng because the user did not want to type a password for every build). A `keystore/` folder in the project, already ignored by git in the skeleton, holds the key file and `release.properties` (`storeFile`, `storePassword`, `keyAlias`, `keyPassword`). `tools/unity.sh aab` reads it by itself. Lock the folder (`chmod 700 keystore; chmod 600 keystore/*`), never display its contents, and remind the user that copying or sending the project folder takes the key along.

**Through variables**, when the user wants the file outside the project. Ask for the password through a secret field when the tool is available (`request_secret` with `delivery: "file"` in T3 Code), not through chat, and do not write it directly in a command:
```
export GAME_KEYSTORE=~/keys/NAME.keystore GAME_KEY_ALIAS=main
export GAME_KEYSTORE_PASS="$(cat SECRET_FILE)"; export GAME_KEY_PASS="$GAME_KEYSTORE_PASS"
KT="$(ls -d /Applications/Unity/Hub/Editor/6000.*/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool | tail -1)"
[ -e "$GAME_KEYSTORE" ] || "$KT" -genkeypair -keystore "$GAME_KEYSTORE" -storetype PKCS12 -alias "$GAME_KEY_ALIAS" \
  -keyalg RSA -keysize 2048 -validity 10000 -storepass:env GAME_KEYSTORE_PASS -dname "CN=STUDIO NAME"
GAME_VERSION_CODE=1 tools/unity.sh aab
```
The key is created only once; never overwrite an existing one. A one-time secret file can only be read in one command, so run everything in a single call. `-validity 10000` lasts until about 2054. `aab` refuses to run when the icon or key is missing.

### Package name

Propose 2-3 names and explain: it cannot change, it shows in the Play Store address, and its effect on search ranking is small (title and description matter far more). Antar Ompreng's choice: the user's own domain reversed + an English word people search for, without any name that might change.

### Real names and emblems

The Antar Ompreng truck originally carried the emblem of a real government institution. The risk is high: the Play Store rejects apps that seem official or imitate others ([impersonation](https://support.google.com/googleplay/android-developer/answer/9888374)). What was used in the end: a parody abbreviation with its own expansion and a self-made emblem, not shown in the app name, icon or store title, and a description that says the story is fictional and unrelated to any institution. The same holds for car brands, shops and uniforms. Check the textures inside the build, not only the visible screens.

### Opening, size and ads

- Unity 6 Personal is allowed to turn off the Unity splash screen. The built-in one is only a still picture; a moving logo needs your own opening screen.
- An asset download screen is not needed while the download stays under Play's limit (200 MB for the base module; check the latest number). Above that, use an asset pack that installs along with the app.
- Ads are rewarded only and chosen by the player; the button appears when an ad **has already loaded**. Make sure the user's ad account is active before working on the integration, and do not suggest a second account to get around a rejection.

iOS needs Xcode and an Apple Developer account; it has never been done with this workflow.

## Promo video

What was approved: the prettiest world, 9:16, about 27 seconds, 60 fps, with the game's sound and a bouncing combo number.

1. **Pick the place.** Capture several levels, put them side by side, choose the most beautiful and eventful.
2. **Record** from the real game with the autopilot and fixed time, so it is smooth even on a slow computer. For 1080x1920:
   ```
   mkdir -p "$PWD/Captures/promo"; R="$PWD/Captures/promo"          # full path, and after tools/unity.sh mac-release
   Builds/Namespace.app/Contents/MacOS/* -screen-width 1080 -screen-height 1920 -screen-fullscreen 0 -logFile "$R/log.txt" \
     --capture "$R" --level w2_01 --from 400 --fps 60 --seconds 60 --no-hud --jpg --audio
   ```
   60 seconds take about 2 GB. The `EV seconds event` lines in the log show the best moments.
3. **Cut** 2-4 parts where the combo rises, about 8-10 seconds each. The very first frame must already be exciting.
4. **Assemble**: `scripts/promo.sh config.json output.mp4` (transitions, sound, combo, coin count, title card). A sample config is at the top of the script. The fresh skeleton only logs `boost`; add the lines `EV seconds combo N` and `EV seconds coin` in `CaptureTool` as soon as those features exist. To try an arrangement, use 2-3 second clips first so it is quick.
5. **Check** a few frames of the final result and make sure there is sound.

Use the release build (`tools/unity.sh mac-release`) because development builds show the text "Development Build".

Numbers on screen must come from the game log, never invented. All music, sounds and assets in the video must be free to use for promotion.
