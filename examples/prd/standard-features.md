# PRD: Standard Game Features

A companion to [the main PRD](road-driving.md). That document covers how the game is played; this one covers everything **around** the game: menus, sign-in, achievements, settings, privacy and operations.

| | |
|---|---|
| Version | 0.1, 23 December 2026 |
| Priority | **MVP** = required before the closed test, **1.0** = required before the public release, **Later** = after release |

---

## Already in the game (24 December 2026)

Everything runs without internet and is saved on the device. Online features exist in code but are not active: they need a Firebase registration and a server ([online.md](online.md)).

| Feature | Current contents | Missing |
|---|---|---|
| Achievements | 20 achievements that pay coins, matched to the current game (the list is in `Domain/Progress/Achievements.cs`) | Connection to Play Games / Game Center |
| Daily quests | 3 of 10 quests, changing with the device's date, coins paid at once | - |
| Garage | 5 truck colours, 3 horns, 2 drivers (Pak Budi, Bu Sari), 4 upgrades, Emergency Duty Letter (3 uses without a fine) | New vehicles to buy |
| Leaderboard | The 5 fastest times per level and total stars, impossible times refused; online leaderboard (Android) | Activating the server |
| Player | A guest with their own name; Google sign-in, sign-out and account deletion (Android) | Cloud save |
| News | Announcements from the game panel and notifications (Android) | Activating the server |

Prices: colours 300, horns 400 and 500, driver 700, tank 800, turbo 1,200, bumper 1,500, rain tires 1,500, letter 400.

## 1. Principles

1. **Play first, sign in later.** A new player is driving within 60 seconds of opening the game, without creating an account.
2. **Every core feature works offline.** Without internet, players can still play, save and unlock achievements.
3. **Progress must never be lost.** When there is a conflict, the player chooses, not the game.
4. **As little data as possible.** No asking for name, phone number, location or contacts.

## 2. Screen map

```
Splash ─→ Consent & age (once) ─→ Mission 1 / tutorial (once)
                                              │
                                              ▼
                       ┌──────────────── MAIN MENU ─────────────────┐
                       │          │           │          │          │
                    Pick map   Garage   Achievements Leaderboard Settings
                       │                                            │
                  Pick mission                            Sound · Controls · Graphics
                       │                                  Account · Privacy · Help
                    Driving ⇄ Pause
                       │
                    Results ─→ Repeat / Next mission / Menu
```

```
┌──────────────────────────────────────────────────────────┐
│ [Photo] New Driver     ★ 12     Coins 1,250         [⚙]  │
│                                                          │
│                  (the car in the garage)                 │
│                                                          │
│ [Achievements 4/20]                     ┌──────────────┐ │
│ [Leaderboard] [Garage]                  │   DELIVER!   │ │
│                                         └──────────────┘ │
└──────────────────────────────────────────────────────────┘
```

The **Deliver!** button goes straight to the next unfinished mission.

## 3. Sign-in and saved progress

Google separates two things that are often taken to be the same:

| | Play Games | Sign in with Google |
|---|---|---|
| Purpose | Achievements and leaderboards | Storing progress across devices |
| How it signs in | Automatically when the game opens, no button | The player presses a button |
| Required? | No | No |
| Priority | **MVP** | **1.0** |

Play Games v2 [may not be used as the main sign-in](https://developer.android.com/games/pgs/migration_overview), and new games can no longer be published with the old version (v1).

### Kinds of players
- **Guest** (default): progress on this device only.
- **Connected**: progress stored in the cloud. Android uses Google. iOS uses Google and Apple, because Apple [requires an equivalent sign-in option that protects privacy](https://developer.apple.com/app-store/review/guidelines/) when Google sign-in is offered.

The invitation to connect an account appears once, after the player has collected 9 stars: *"Save your progress so it isn't lost when you change phones?"* It can be declined, and is always available in Settings.

### When progress on the phone and in the cloud differ
The game shows both and the player chooses. Google [recommends this too](https://developer.android.com/games/pgs/savedgames).

```
┌─────────────── Choose progress ───────────────┐
│   THIS PHONE                 CLOUD            │
│   ★ 12 · 1,250 coins         ★ 34 · 8,900 coins│
│   Today, 07:12               Yesterday, 19:40 │
│   [Use this one]             [Use this one]   │
└───────────────────────────────────────────────┘
```

The progress not chosen is kept as a backup for 30 days.

### Signing out and deleting an account
- **Sign out**: the latest progress stays on the device.
- **Delete account**: removes the account and cloud data, with a two-step confirmation.
- Google Play [requires](https://support.google.com/googleplay/android-developer/answer/13327111) a way to delete an account **inside the game and through a web page**. Apple requires it inside the app.

## 4. Achievements

[Google's](https://developer.android.com/games/pgs/quality) conditions: at least 10 visible, at least 4 reachable within the first hour, unique names and icons, and all of them attainable. Google also advises no more than one in the first 5 minutes.

This list matches `Achievements.cs`. Every achievement asks for something different, so one good trip does not unlock half the list. The last columns estimate on which trip it unlocks, from a simulation of 1,500 players with averages taken from one real save (8 deliveries).

| Name | Condition | Coins | Ordinary player | Child, Easy mode |
|---|---|---|---|---|
| First Day | Deliver once | 50 | 1 | 1 |
| New in the Garage | Buy something in the garage | 50 | 1 | 1 |
| Three Stars | Earn ★★★ | 100 | 3 | 2 |
| Storm Tamer | Get through a storm, nothing spilled | 150 | 3 | 2 |
| Bad Road? No Problem! | 10 seconds above 60 km/h on a rough road, nothing spilled | 100 | 3 | 7 |
| Color Collector | Own every truck colour | 300 | 4 | 4 |
| Yes, Officer! | Pull over during a police chase | 50 | 5 | 31 |
| Around Sukamaju | Finish all five levels | 300 | 5 | 5 |
| Spotless | 3 times without spilling | 100 | 6 | 3 |
| Close Call! | 15 close overtakes | 100 | 6 | 30 |
| Clean Sweep | 350 coins in one trip | 150 | 6 | 14 |
| Right on Time | Arrive before the target 5 times | 100 | 9 | 13 |
| Kitchen on Wheels | Deliver 10 times | 150 | 10 | 10 |
| Last Minute | On time with at most 3 game minutes left | 100 | 10 | 10 |
| Red Light Friend | Stop at 10 red lights | 100 | 16 | 9 |
| Trusty Mechanic | Install every upgrade | 500 | 18 | 19 |
| Everyone Fed | Deliver 2,000 trays | 300 | 24 | 22 |
| Star Regular | ★★★ on all five levels | 500 | 44 | 23 |
| Nutrition Hero | Deliver 50 times | 500 | 50 | 50 |
| Model Citizen | 5 times in a row without running a red light | 200 | Only when driving properly | 5 |

Achievement ids are stored in the save and must not change. When a condition is raised, what has been earned stays the player's.

**Daily quests:** three a day, one from each group, so they are not all finished by the same thing: **Deliver** (deliver twice, on time twice, 150 trays, or deliver in the rain), **Careful** (no spills, ★★★, or 2 red lights), and **On the road** (300 coins, 3 close overtakes, or 5 turbos).

**Technical rules**
- The game records achievements itself, then sends them to Play Games (Android) or Game Center (iOS). Guests, offline players and PC still get them.
- Those earned offline are sent when the internet returns.
- Incremental progress is sent at the end of a mission, not at every event.
- Notifications appear on the results screen, not while driving.

## 5. Settings

Changes are felt at once, without a "Save" button. Settings can also be opened from the pause menu.

### Sound
| Setting | Default |
|---|---|
| Master volume | 100% |
| Music and radio | 70% |
| Engine and road | 80% |
| Effects (horn, trays, crashes) | 100% |
| Menu sounds | 80% |
| Mute all | Off |

The game's music stops when the player is playing music from another app. All sound stops during a phone call.

### Controls
| Setting | Options | Default |
|---|---|---|
| Steering | Buttons, virtual wheel, tilting the phone | Buttons |
| Steering sensitivity | 50-150% | 100% |
| Button size and opacity | 80-140%, 20-100% | 100%, 60% |
| Swap left and right sides | Yes, no | No |
| Automatic gas | Yes, no | No |
| Brake assist and anti-skid | Yes, no | Yes |
| Vibration | Off, weak, strong | Strong |
| Keyboard keys (PC) | Can be changed | W A S D |

### Graphics
| Setting | Options | Default |
|---|---|---|
| Quality | Saver, balanced, high | Chosen by the phone's ability |
| FPS limit | 30, 60 | By quality |
| Camera shake | Yes, no | Yes |
| Full screen and resolution (PC) | - | Full screen |

### Others
- **Language**: English (default) and Indonesian, chosen in Settings from the opening screen. All text lives in `Domain/Localization/Strings.cs`. Signs and lettering in the game world stay Indonesian because it is set in Indonesia.
- **Units**: km/h, mph.
- **Notifications**: off until the player allows them.
- **Account**: connect, sign out, delete account.
- **Privacy**: change ad and analytics consent, privacy policy.
- **Help**: how to play, repeat the tutorial, contact us, game version.
- **About**: credits, third-party licenses, and a note that this game is not an official government product.
- **Reset progress**: with a two-step confirmation.

## 6. Pause and interruptions

| Event | What happens |
|---|---|
| Pause button or Back button | Pause menu: Continue, Repeat, Settings, Leave mission |
| Incoming call or switching apps | Pauses automatically |
| Returning to the game | A 3-second countdown before the car moves |
| App closed during a mission | The mission counts as cancelled, without a penalty |
| Back button on the main menu | Confirm exit |
| Gamepad disconnected | Pauses automatically |

## 7. Tutorial

The tutorial is mission 1 itself, without screens of long text.

1. An arrow points at the **Gas** button. The car starts moving.
2. The first bend introduces steering.
3. A speed bump introduces trays that can spill.
4. A red light introduces the Good Driver Bonus.
5. The yellow line in front of the school introduces how to stop.

Every hint disappears as soon as it is done. The tutorial can be skipped and repeated.

## 8. Reasons to come back

| Feature | Contents | Priority |
|---|---|---|
| **Daily orders** | 3 random missions, changing at midnight device time | 1.0 |
| **Daily gift** | Coins that grow over 7 days. Missing a day does not start over | 1.0 |
| **Leaderboard** | Best time per mission, and total ★ | 1.0 |
| **Statistics** | Total trays, distance, violations, records | 1.0 |
| **Notifications** | At most 1 per day, not between 21:00 and 07:00 | 1.0 |
| **Share results** | A picture of the mission results for social media | Later |
| **Seasonal events** | Ramadan, 17 August, school holidays | Later |

The leaderboard refuses impossible times, meaning faster than the car's top speed over that route.

## 9. Ads and purchases

| Kind | Rule |
|---|---|
| Rewarded ads | Chosen by the player: double the coins, or refuel when empty. At most 8 per day |
| Interstitial ads | None in 1.0 |
| No ads | A one-time purchase. Ad rewards are given at once without watching |
| Coin packs | None in 1.0, so the economy is proven balanced first |
| Restore purchases | Must exist in Settings |

**Will not be used**: loot boxes, an energy system that blocks play, ads while driving, and fake countdowns.

## 10. Privacy, age and rules

| Requirement | Decision | Priority |
|---|---|---|
| Privacy policy | In the game and on the store page | MVP |
| Data safety form in Play Console | Matches the data SDKs really send | MVP |
| Neutral age screen | The birth date is not prefilled and does not steer the answer | 1.0 |
| Under-age players | No personalized ads and no ad analytics | 1.0 |
| Ad consent | Asked before the first ad, can be changed any time | 1.0 |
| Age rating | Fill in the IARC questionnaire in Play Console | MVP |

**Risk: a school-themed game may be seen as appealing to children.** When the target age includes children, Google [requires](https://support.google.com/googleplay/android-developer/answer/12918983) ads for children to use a certified SDK, and [a neutral age screen](https://support.google.com/googleplay/android-developer/answer/9285070) for mixed audiences. Choose an ad SDK that meets this from the start.

**IGRS (the Indonesian game rating) is uncertain at the moment.** The ministry [postponed its application in April 2026](https://katadata.co.id/amp/digital/teknologi/69e2365827af3/komdigi-tunda-sementara-igrs-sampai-investigasi-dugaan-data-bocor-selesai) and [aims to reactivate it in 2026](https://www.metrotvnews.com/read/k8oCQjr0-kemkomdigi-pastikan-reaktivasi-igrs-rampung-2026). Check its status again before release.

## 11. Operations

The part players never see, but which separates a production game from a prototype.

| Feature | What for | Priority |
|---|---|---|
| Crash reporting | Knowing which phones have trouble | MVP |
| Basic analytics | Measuring the metrics in section 13 of the PRD | MVP |
| Save migration | Updates do not break old progress | MVP |
| Remote settings | Changing prices and difficulty without an update | 1.0 |
| Update prompt | Telling about a new version, forcing it only when the old one is broken | 1.0 |
| Rating request | After the third ★★★, not after a failure | 1.0 |
| Report a problem | An email with the game version and phone model, without personal data | 1.0 |

**Minimum analytics events**: `tutorial_step`, `mission_start`, `mission_complete` (stars, trays, time), `mission_fail` (reason, position), `car_buy`, `upgrade_buy`, `ad_watched`. `mission_fail` is the most valuable because it shows which part of the road is too hard.

**Closed test**: personal developer accounts created after 13 November 2023 [must have 12 testers for 14 days in a row](https://support.google.com/googleplay/android-developer/answer/14151465) before they may release. Check your account type, then gather testers from the start. They also become a source of real phone data, which we do not have yet.

## 12. Sound list

| Group | Contents | Priority |
|---|---|---|
| Car | Engine following speed, brakes, skids, horn | MVP |
| Road | A different tire sound per surface, potholes | MVP |
| Trays | Soft clatter, hard clatter, falling | MVP |
| Ambience | Morning birds, market, traffic, cheering pupils | MVP |
| Menu and results | Buttons, stars, failure, achievements | MVP |
| Music | 1 menu song, 2 driving songs | MVP |
| Police | Siren, whistle | MVP |
| Radio | Several stations and a presenter | 1.0 |

**The sound of the trays matters most**: players must be able to hear that they are too rough without looking at the meter. All audio must be original or commercially licensed, with proof of the license kept.

## 13. Done criteria

| ID | Feature | Done when | Priority |
|---|---|---|---|
| S-01 | Main menu | From the icon to driving in at most 3 taps | MVP |
| S-02 | Pause | Every event in section 6 passes, and the mission clock stops | MVP |
| S-03 | Settings | All values remain after the game is force-closed | MVP |
| S-04 | Sound | Every volume works on its own, and there is no sound after the game closes | MVP |
| S-05 | Achievements | 20 achievements unlock as specified, offline included | MVP |
| S-06 | Play Games | Signs in automatically. If that fails, the game stays normal without an error message | MVP |
| S-07 | Crash and analytics | A test crash appears on the dashboard | MVP |
| S-08 | Tutorial | Same as F-12 in the main PRD | MVP |
| S-09 | Google sign-in | Progress is restored after reinstalling on another device | 1.0 |
| S-10 | Progress conflict | No progress is lost without the player's choice | 1.0 |
| S-11 | Account deletion | Cloud data is deleted from the game and from the web | 1.0 |
| S-12 | Ads and purchases | A reward is given exactly once, and purchases can be restored | 1.0 |
| S-13 | Consent | No ad SDK is active before consent | 1.0 |
| S-14 | Leaderboard | Impossible times are refused | 1.0 |

## 14. Placement in code

Follows ARCHITECTURE.md. Every outside service hides behind an interface, so SDKs can be swapped and PC keeps working without Google services.

| Feature | Domain | Data or platform | Presentation |
|---|---|---|---|
| Achievements | `AchievementTracker` | `IAchievementPlatform` → Play Games, Game Center, empty (PC) | `AchievementsViewModel` |
| Settings | `GameSettings` | `ISettingsRepository` → JSON | `SettingsViewModel` |
| Account | `PlayerAccount` | `IAccountService` | `AccountViewModel` |
| Cloud save | `ProgressConflict` | `ICloudSave` | `ConflictViewModel` |
| Ads | `RewardOffer` | `IRewardedAds` | - |

## 15. Order of work

| Step | Contents | Reason |
|---|---|---|
| 1 | Sound, pause menu, settings | The quickest way to make a prototype feel like a game, without outside services |
| 2 | Main menu, tutorial, local achievements | New players can play without an explanation |
| 3 | Play Games, crash reports, analytics | Needs a Play Console account. Required for the closed test |
| 4 | Google sign-in, cloud save, account deletion | Needs a backend and a web page |
| 5 | Leaderboard, daily orders, ads, purchases | Only useful once the game is proven to be liked |

Red lights, police, fuel and coins from the main PRD are done between steps 1 and 2, because some achievements depend on them.

## 16. Open decisions

| # | Question | Suggestion | Note |
|---|---|---|---|
| 1 | Backend for accounts and cloud saves? | Unity Authentication + Cloud Save | Designed for Android, iOS and PC together. Compare price and PC support with Firebase before step 4 |
| 2 | Personal or organization Play Console account? | Organization, if the studio is a legal entity | The 12-tester rule targets personal accounts |
| 3 | Official target age? | 13 and up | Decides the ad and data rules |
| 4 | Source of music and sound? | Licensed libraries for the MVP, a composer for 1.0 | Needs a budget |
