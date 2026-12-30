# Reference: standard features

What players expect **around** any game. It holds no game content: pick what applies, put it in the PRD with a priority, and fill the game's own numbers there.

Priority: **MVP** = before the closed test, **1.0** = before the public release, **Later** = after release.

## Principles
1. **Play first, sign in later.** A new player is playing within 60 seconds, without an account.
2. **Every core feature works offline.** Play, save and unlock without internet.
3. **Progress is never lost.** In a conflict the player chooses, not the game.
4. **As little data as possible.** No name, phone number, location or contacts unless the game cannot work without them.

## Screens
```
Splash -> Consent and age (once) -> Tutorial (once) -> Main menu
Main menu -> Level or map choice -> Playing <-> Pause -> Results -> Retry / Next / Menu
Main menu -> Shop, Achievements, Leaderboard, Settings (Sound, Controls, Graphics, Account, Privacy, Help)
```
One large button on the main menu goes straight to the next thing to play.

## Accounts and saved progress
| Topic | Rule |
|---|---|
| Guest | the default, progress on the device |
| Connected | optional, progress in the cloud; offered once, after the player has something to lose |
| Two different saves | show both with date and amounts, let the player choose, keep the other as a backup |
| Platform services | achievement services and account sign-in are two different things; neither is required to play |
| Deleting an account | inside the game and, for Google Play, through a web page too; two-step confirmation |

Store and sign-in rules change: check them on the web before building.

## Achievements
- Enough to reach some in the first hour, hardly any in the first 5 minutes, all of them attainable.
- Each asks for something different, so one good round does not unlock half the list.
- The game records them itself and sends them to the platform service later, so guests and offline players get them too.
- Ids are stored in the save and never change. A raised condition does not take back what was earned.
- Estimate with a simulation in which round an ordinary and a weak player unlock each one.
- Daily tasks: a few per day from different groups, rewards paid at once.

## Settings
Changes apply at once, without a Save button, and Settings also opens from the pause menu.

| Group | Contents |
|---|---|
| Sound | master, music, game sounds, effects, menu, mute all; stops for calls, leaves the player's own music playing |
| Controls | control type, sensitivity, button size and opacity, left-handed, vibration, help levels |
| Graphics | Auto (default), Low, Medium, High, XHigh; frame limit; camera shake |
| Other | language (Indonesian and English), units, notifications (off until allowed), account, privacy, help, credits and licenses, reset progress with two confirmations |

## Pause and interruptions
| Event | What happens |
|---|---|
| Pause or Back button | pause menu: continue, retry, settings, leave |
| Call or app switch | pauses by itself |
| Return | short countdown before anything moves |
| App closed while playing | counts as cancelled, no penalty |
| Back on the main menu | confirm before leaving |
| Controller disconnected | pauses by itself |

## Also decide
| Topic | Question |
|---|---|
| Tutorial | what is taught by doing, and can it be replayed |
| Reasons to come back | daily tasks, streaks, new content: what, and without pressure tricks |
| Ads and purchases | rewarded only when chosen, no ads in the first session, contents visible before buying, restore purchases |
| Privacy and age | consent, privacy policy, data safety form, rules for children |
| Operations | crash reports, announcements, how to remove cheaters |
| Sound list | every event with its sound, from the satisfaction table |
