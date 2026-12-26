# Rules, economy and screens

Lessons from Antar Ompreng that hold for any game with several rules at once, coins and menus. Example code in `examples/road/`: rules in `Domain/`, screens in `Presentation/` and `UI/`.

Contents: [Rules that meet](#rules-that-meet) · [One warning](#only-one-warning) · [Chances](#chances-and-expected-value) · [Coins and garage](#coins-and-the-garage) · [Achievements and daily missions](#achievements-and-daily-missions) · [Saves](#saves) · [HUD and buttons](#hud-and-buttons) · [Languages](#languages) · [Online features](#online-features) · [Architecture](#architecture)

## Rules that meet

The user asked: "analyse the game flow, make sure no rule overlaps another". Do it from the PRD on: write all rules in the rows and columns of a table, then answer every meeting that can happen. A complete sample is in `examples/prd/road-driving.md`, "When two rules meet".

The principles used:
1. **One event is punished once.** Fuel does not drop during a police chase, so nobody gets a ticket and a tow at the same time.
2. **What cannot be avoided is not a violation.** Running out of fuel and rolling through a red light does not count.
3. **Protection does not erase the record.** A fine waiver removes the fine and the time, but the stars are still capped at two.
4. **Restarting is not a shortcut.** A violation still breaks the streak even when the level is restarted.
5. **Anything still in progress is settled when the level ends.** Arriving during a chase = an ordinary fine, mentioned on the results screen.
6. **Soft limits may move back, hard limits may not.** Weather pushes back the target, not the fail limit.

Every row of the table becomes one test.

## Only one warning

Stacked warnings are not read. Choose one through a pure function (`NoticeBoard.Choose`) that can be tested: whatever needs action **now**, then fresh news, then advice. The order in Antar Ompreng: chased, out of fuel, red light while moving, news (weather, bonus, spill), red light while already stopped, puddle, speed bump, bend, fuel running low. Notice the red light appears twice: once the player has stopped, other news may replace it.

The message says what can be done, not the formula behind it.

## Chances and expected value

- For risky choices, compute `chance × outcome` on both sides before setting numbers. A difference of about 20 % makes the choice feel real; more than double means only one choice makes sense.
- A random event n times: the chance of it happening at least once is `1 - (1-p)ⁿ`. This is what players feel, not p. When the user complains "too many", check n first, then p.
- Small randomness on a value already proportional to the event (hard impacts spill more) feels fair. Randomness that beats skill does not.
- Dice are passed in as a `Func<int>` so tests can decide the result.
- Things that must be the same on every phone on the same day (daily missions) use `Formulas.StableHash` on the date, not `GetHashCode` or `System.Random`, whose results may differ between versions.
- Emergency brake: an event that waits for a condition (empty road, a car near the player) always has a time limit and a fallback result. Otherwise the game hangs with no visible cause.

## Coins and the garage

- Coins without a use were questioned by the user at once. Provide somewhere to spend them from the first coin on.
- The Antar Ompreng garage: paint 300 (4 colours), horns 400-500, other drivers 700, upgrades 800-1,500 (tank, turbo, bumper, rain tires), a fine waiver 400 for 3 uses. Once-in-a-lifetime spending totals 7,800; all achievements give 3,900. So half must come from playing. Recompute these two numbers whenever you add an item.
- Time to save up = price / net income per level. A sensible starting target: the first item within 2-3 plays, the most expensive within 10-15. This is a proposal, not tested on players.
- An upgrade softens one particular difficulty, it does not make everything easy. Rain tires give back **part** of the grip (`Lerp(grip, 1, help)`).
- Buying asks for confirmation first. A free item is always there as the starting choice.

## Achievements and daily missions

- The first version unlocked about five achievements on the first trip. Too cheap. The accepted set of 20: 4 at the start, 9 about skill and courage (within 15 plays), 7 long-term.
- Every achievement uses a different measure or a very different target. The test: a perfect first play unlocks **exactly two**.
- Reward mischief that works out too (near misses, arriving at the last minute), counted only when the player arrives.
- Three daily missions: one about arriving, one about driving well, one about something done on the road. That way two missions are not completed by the same thing.
- Counts from failed plays still go in when the event really happened.

## Saves

- IDs of items, missions and achievements are stored, so they **never change**. A changed mission target = a new ID (`red_lights_2`).
- Raising an achievement's target does not take it away from existing players. New achievements are computed from the old record when the save is opened.
- There is always a test that opens a save from an older version.
- Impossible records (a time faster than top speed allows) are refused before being saved or sent.

## HUD and buttons

Reference 1920 × 1080, UI Toolkit.

| Thing | Final value | The complaint |
|---|---|---|
| Space left and right of button text | at least 32 px, width follows the text, uniform across a page | "text too tight against the button edge" |
| Level cards | 32 px between cards, 16 px inside | the two numbers were once swapped |
| HUD contents | what the dashboard already shows is not repeated; time and distance are enough at the top | "isn't the top part redundant?" |
| Wheel, gas and brake buttons | rendered in Blender, moving along when a keyboard is used | |

- For every number on screen ask: which decision changes because of it? None = remove it.
- **No text covers other text.** Extra labels (such as "Afraid of speed") get their own row, they are not placed over the title. The recorder in the skeleton checks it in every picture (`Gameplay/TextOverlap.cs`, UI Toolkit and uGUI) and logs `CAPTURE OVERLAP`. It measures letters, not label boxes, and does not count text hidden behind an opaque panel. Test with the longest contents: place names, prices in the millions, and the longer language.
- Things covering a button or the speedometer are not caught by that check; look at the pictures.
- `SafeAreaPadding` for phone notches. Capture at 16:9 and 20:9.
- In UI Toolkit, the more specific USS rule wins silently, and elements written later in UXML cover earlier ones (subtitles once vanished behind the film bars).
- Typing a name into a text field must not trigger keyboard shortcuts.

## Languages

- **English is the starting language**, Indonesian can be chosen in settings (an Antar Ompreng decision; for other games ask about the market). A game always offers both.
- One table (`Strings`: key, English, Indonesian) and `Loc.T("key")`. No text directly in code or UXML. Avoid `const` or `static readonly` for text because the value locks to the first language.
- Tests: every key has both languages with the same `{0}` holes, and every key on screen is in the table.
- Capture every screen in both languages; the text lengths differ.

## Online features

In order of value: full play without an account or a signal first, then announcements, then optional sign-in, with leaderboards last.

- Everything goes through an interface (`IOnlineService`) with an empty version. Without the configuration file, the buttons disappear and the build still succeeds.
- Sign-in must come with account deletion. What is sent to the server must match the data safety form.
- The level list lives on two sides (game and server); adding a level means changing both.
- A working design is in `examples/prd/online.md`, its code in `examples/road/Data/Online/`. Keys and secrets are never copied to another project.

## Architecture

The user is used to Kotlin Multiplatform and MVVM. "Use a common pattern" means **the pattern that is usual in Unity**, not a copy of KMP. Explain it with its equivalents:

| Unity | Equivalent |
|---|---|
| `Domain` (pure C#, no `UnityEngine`) | use cases and entities |
| `Presentation`: UI Toolkit + ViewModel | screen + ViewModel |
| `Gameplay`: MonoBehaviour | platform part |
| `Data`: JSON repository | repository |
| `App/AppBootstrap` | Koin module |
| `PlatformFactory` (the only `#if UNITY_ANDROID`) | expect/actual |

Presentation and Gameplay do not know each other; only App connects them. The borders are guarded by `.asmdef` files, so a violation fails to compile. For small forward-moving games, the layout in gameplay.md is more compact and still fine.
