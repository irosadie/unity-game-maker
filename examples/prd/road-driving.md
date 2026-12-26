# PRD: Antar Ompreng (working title)

A simulator about delivering MBG meal trays (the free school meal programme) to schools, made with Unity 6. "Antar ompreng" means "deliver the meal trays".

| | |
|---|---|
| Document version | 0.3, 23 December 2026 |
| Architecture | ARCHITECTURE.md |
| Standard features | [standard-features.md](standard-features.md): sign-in, achievements, settings, sound, privacy |
| Engine | Unity 6.3 LTS (`6000.3.30f1`, already installed on this machine), URP |
| Platform | **Android is the main platform**, landscape. Foundations for iOS and PC must exist from the start |
| Project class | Production grade |
| Mode | Single player, playable offline *(assumption)* |
| Target players | 13 and up, fans of Indonesian simulator games *(assumption)*. Easy mode must be playable by small children |

Everything marked *(assumption)* is collected in [section 14](#14-open-decisions). All gameplay numbers are starting values to be tuned during playtests.

---

## 1. Summary

The player is a driver for an MBG kitchen. Every morning they load meal trays, then deliver them to a school over smooth asphalt, potholed asphalt, dirt roads and city traffic jams. They must arrive on time, with the trays intact, without a ticket.

**The heart of the fun is one dilemma: speeding risks a crash that spills the trays, going slowly makes the food late.** Every other feature (potholes, red lights, police, turbo) exists to strengthen this dilemma.

### What sets it apart
- **Cargo that feels alive.** In many driving games cargo is only a number. Here every hard brake and pothole visibly affects the trays.
- **Indonesian roads players know**: speed bumps, wedding parties closing the road, spill-over markets, minibuses waiting for passengers.
- **Driving properly pays off**, instead of only avoiding punishment.

A direct competitor already exists: a quick search finds "Mobil MBG Drive Truck Sim" (developer BONY) on Google Play. Its gameplay and rating have not been checked. Play it before the design is locked.

## 2. Goals and limits

### Goals
1. One mission is finished in 3-6 minutes, suited to playing on a phone.
2. New players understand how to play during the first mission without reading long text.
3. Smooth on mid-to-low-end Android phones (see [section 11](#11-technical-specification)).
4. Android is released first, but shared code must not depend on Android, so iOS and PC can follow without a rewrite.

### Non-goals for version 1.0
- A limitless open world, online multiplayer, or leaving the car to walk around.
- A detailed engine simulation (clutch, engine temperature).
- Copying real places, institutions or brands. "Real roads" is taken to mean **realistic road surfaces and mood**, not a map of an actual city.

## 3. Game flow

```
Pick a mission → Load the trays → Drive → Unload at the school → Results & stars
     ↑                                                                  │
     └──────── Upgrade / buy a car / unlock a map ←── Coins ────────────┘
```

1. **Pick a mission**: the player sees the destination school, number of trays, target arrival time and road type.
2. **Load**: the trays are loaded at the kitchen. In later missions the player chooses the amount: more cargo, more profit, but a heavier car.
3. **Drive**: follow the GPS, or take a shortcut that is shorter but rougher.
4. **Unload**: park in the school area, then the trays are counted and the pupils react.
5. **Results**: stars, coins, fines, and progress towards the next car or map.

## 4. Core mechanics

### 4.1 Condition of the trays
Every mission starts with 100% of the cargo. Trays can spill after a hard impact or jolt, and there is an element of luck.

- Causes: an impact or jolt of 40% and up (a crash at about 26 km/h or more, 100% = 65 km/h; a speed bump taken above 28 km/h, 100% = 70 km/h), or the truck rolling over. A die is then thrown behind the scenes: a 4, 5 or 6 means a spill. Hard braking, bends, potholes and slow bumps spill nothing. Easy mode brakes by itself at speed bumps.
- Model: compute the smoothed G-force at the cargo's position. Above a threshold of `0.35 G`, damage grows by `(G − threshold) × factor × time ÷ suspension quality`.
- The amount spilled is proportional to the strength: 10% (a 40% impact) to 25% (a 100% impact), divided by suspension quality, so one crash does not fail the mission at once.
- **Trays are not simulated one by one with physics.** The cargo uses a single condition value plus an animation of the shifting stack. This is lighter on phones and easier to tune.
- Feedback: a cargo meter, the sound of trays clattering, and phone vibration.

### 4.2 Time: two different clocks
The national nutrition agency's rule allows at most 4 hours between cooking and eating ([ANTARA](https://megapolitan.antaranews.com/berita/544597/bgn-resmi-berlakukan-batas-waktu-konsumsi-mbg-maksimal-4-jam-setelah-makanan-matang)). This real rule is used as a mechanic.

| Clock | Purpose | If missed |
|---|---|---|
| **Target arrival** | The school's meal schedule | Lose a star |
| **Safe limit** | 4 hours after cooking, printed on the tray label | Mission failed, the food may not be handed out |

Time scale: 1 real minute = 9 minutes in the game. Delivery times follow the real MBG schedule: morning 08:00, midday 10:00, afternoon 15:00. Bad weather pushes back the target in proportion to the time lost, but the safe limit does not move.

| Level | Cooked | Departure | Target arrival | Safe limit |
|---|---|---|---|---|
| 1 | 05:00 | 07:30 | 08:00 | 09:00 |
| 2 | 05:00 | 07:15 | 08:00 | 09:00 |
| 3 | 07:00 | 09:15 | 10:00 | 11:00 |
| 4 | 07:00 | 09:20 | 10:00 | 11:00 |
| 5 | 12:00 | 14:10 | 15:00 | 16:00 |

### 4.3 Stars

| Result | Condition |
|---|---|
| Failed | Past the safe limit, or fewer than 70% of the trays are fit to serve |
| ★ | Arrived before the safe limit, ≥ 70% fit to serve |
| ★★ | Arrived before the target, ≥ 85% fit to serve |
| ★★★ | Arrived before the target, ≥ 95% fit to serve, no violations |

### 4.4 Fuel
- Used up faster when speeding, using turbo, carrying heavy cargo, or driving on dirt.
- Refilled with jerrycans on the road (+20%) or by stopping at a petrol station (full, costs coins, takes time).
- A full tank lasts 3.5 km, but it does not start full, so jerrycans on the road need to be picked up.
- When it runs out: a tow truck comes, the player pays coins and loses 60 seconds. The mission does not fail at once.

**In the prototype:** departure with a 55% tank, 3 jerrycans on the route, the tow charges 20 coins and fills up to 50%. Rough roads use 1.3 times more. Cargo weight is not counted yet and there is no petrol station.

### 4.5 Turbo
- Filled by pickups, and a little by smooth driving.
- Speed rises about 35% for 3 seconds. Fuel burns 2 times faster, and a crash during turbo is harder, so trays are more likely to spill.
- It pays most on straight asphalt and is risky on rough roads, so the player has to choose the moment.

### 4.6 Red lights and police

**Red lights** last at most 12 seconds so waiting stays reasonable. Stopping properly gives a **Good Driver Bonus** (coins and a little turbo).

| Violation | Unwatched | Traffic camera | Police present |
|---|---|---|---|
| Running a red light | Loses the ★★★ condition | Automatic fine | Chased, level 1 |
| Speeding in a school zone | Loses the ★★★ condition | Automatic fine | Chased, level 1 |
| Hitting a vehicle | Loses the ★★★ condition | Automatic fine | Chased, level 2 |
| Hitting a police car | - | - | Chased, level 3 |

**During a chase**, speed and a die decide the outcome:
- **Pulling over** (braking to a stop): normal fine, 20 seconds lost.
- **Turbo active at 100 km/h or more**: always escapes.
- **Reached 75 km/h or more** by the time the police decide (after 8 seconds): luck, like a dice duel (not shown), about a 6 in 10 chance of escaping.
- **Below 75 km/h**, or out of luck: caught, a double fine and 60 seconds lost.

| Level | Response |
|---|---|
| 1 | One police motorbike, ordering you to pull over |
| 2 | One patrol car, trying to overtake and block |
| 3 | Two patrol cars and a roadblock |

Running is deliberately costly: wild manoeuvres spill the trays. There is no bribery mechanic.

**In the prototype:** 1 to 4 crossings with lights per level (amber 2 seconds, red 7 seconds). As the player approaches, there is a 50% chance the light turns red; otherwise it stays green. Easy mode stops by itself, unless the player holds Gas. Only running a red light triggers a chase, by **one patrol car** (not a motorbike). Pulling over means stopping: a fine of 25 coins and 20 seconds. Caught (slow or unlucky): 50 coins and 60 seconds. The patrol car chases at up to 125 km/h, so it stays visible behind.

**Tickets (in the prototype):** after stopping or being caught, the screen becomes a short film with black bars, music and dialogue text. The film is rendered live in the game (not a video), so the truck, cargo, place and weather match what is being played:

1. The truck signals left and pulls over by itself, the patrol car follows and stops behind it.
2. The patrol car's door opens, the officer gets out and walks along the truck.
3. From inside the cabin: the window goes down, the officer salutes and gives a warning, the driver answers.
4. The officer writes the ticket, then the ticket card appears: the fine, the coins deducted and the time lost. The player presses **Drive on**.

The full film (about 27 seconds) plays only for the first ticket since the game was opened; after that a short version without dialogue. The **Skip** button (or `Enter`/`Space`) goes straight to the card. The delivery clock stops during the film.

**Cars do not pass through each other:** every vehicle has a footprint on the road and cannot move into another vehicle's footprint. When police are around, other cars pull over.

### When two rules meet

One event is punished only once, and only one warning is shown.

| Meeting | What applies |
|---|---|
| Several warnings at once | Police chase, out of fuel, red light ahead (while still moving), fresh news (weather, bonus, spill), then advice: puddle, speed bump, bend, fuel running low |
| Police chase, fuel running low | Fuel does not drop during a chase, so nobody gets a ticket and a tow at once |
| Out of fuel, the truck rolls through a red light | Not a violation, because the truck is stopping by itself |
| Running another light during a chase | No second chase |
| Arriving at school during a chase | The normal 25 coin fine, mentioned on the results screen. It does not count as pulling over and does not use a Duty Letter |
| Duty Letter and stars | The letter removes the fine and the time, not the violation: stars are still capped at two |
| Failed through spilling or lateness | The "no red lights run" streak is not broken |
| Restarting after running a light | That streak is still broken |
| Bad weather | The target arrival moves back, the safe limit does not |

### Other cars pulling over

Now and then a car going the same way signals and pulls over to the left. Every other one is sudden: it cuts across to the right with an indicator that is sometimes wrong. At most 4 times per trip (2 of them sudden), at least 30 seconds apart, and not near a crossing or school. When it is time but no car is ahead, one that is out of sight is moved to the front, and it slows down until the player is close enough.

### 4.7 Pickups

| Item | Effect | Release |
|---|---|---|
| Coin | Currency | MVP |
| Jerrycan | Fuel +20% | MVP |
| Turbo | Fills 1 turbo | MVP |
| Wrench | Repairs the car by 25% | 1.0 |
| Straps | Tray damage −50% for 15 seconds | 1.0 |
| Magnet | Pulls in coins for 10 seconds | 1.0 |

Coins are also placed on risky shortcuts, not only on the main route.

## 5. Road surfaces

| Surface | Grip | Jolts | Character |
|---|---|---|---|
| Smooth asphalt | 1.00 | Low | Fast, but many red lights and police |
| Concrete | 0.95 | Low | Rhythmic joints |
| Broken asphalt | 0.85 | High | Potholes and patches, avoidable by steering |
| Paving/alley | 0.85 | Medium | Narrow, many speed bumps |
| Macadam/stones | 0.65 | Very high | A slippery, bumpy shortcut |
| Dry dirt | 0.60 | Medium | Dusty, slips easily |
| Muddy dirt | 0.40 | Medium | You can get stuck, suits a 4x4 |

Rain lowers the grip of asphalt to 0.75 and turns dry dirt into mud. Potholes must be visible from far enough away to react. If not, players feel cheated.

### Weather

The player chooses in Settings: **Automatic** (default, the weather changes by itself during the trip), Clear, Hot, Rain, Storm or Fog.

| Weather | What is seen | Effect on play |
|---|---|---|
| Clear | As usual | - |
| Hot | Glaring light, pale sky | Fuel burns 1.15 times faster (air conditioning) |
| Rain | Overcast sky, wet road, puddles, mud splashes | Grip about 0.67, braking 0.7, shallow floods |
| Storm | Heavy rain, lightning, wind, trees swaying hard | Grip about 0.55, the car is pushed by the wind, floods |
| Fog | Short visibility | Other cars and Easy mode are slower |

**In the prototype:** there are floods at 5 points on the route. Rushing through one holds the car back and can drop trays; Easy mode slows down by itself. Automatic starts clear, hot or foggy, changes for the first time after 22 seconds, then every 30-45 seconds, and a storm is always preceded by rain. The road gets wet in 9 seconds and takes 30 seconds to dry.

## 6. Maps

| # | Map | Mood | Main challenge | Unlock | Release |
|---|---|---|---|---|---|
| 1 | **Sukamaju Town** | Small town, asphalt partly smooth and partly broken | Red lights, police, minibuses | Start | MVP |
| 2 | **Sumber Rejeki Village** | Rice fields, dirt roads, wooden bridges | Potholes, mud, livestock | 15 ★ | MVP |
| 3 | **Metropolitan** | High-rises, flyovers | Traffic jams, traffic cameras, floods | 35 ★ | 1.0 |
| 4 | **Mountains** | Sharp bends, climbs | Fog, landslides, brakes | 55 ★ | 1.0 |
| 5 | **Coast** | Fishing village, ferry crossing | Tidal floods, ferry schedule | 80 ★ | After release |

- Every map has 10 missions (at most 30 ★), is about 2 × 2 km, with routes of 2-4 km.
- Every route has at least one alternative road with truly different pros and cons.
- All place names are fictional.

## 7. Vehicles

| Vehicle | Cargo | Speed | Suspension | Off-road | Price (coins) | Release |
|---|---|---|---|---|---|---|
| **Little Truck** (old pickup) | 60 | ●●○○○ | ●●○○○ | ●●○○○ | Free | MVP |
| **Swifty** (blind van) | 80 | ●●●●○ | ●●●○○ | ●○○○○ | 1,500 | MVP |
| **Boxy** (box van) | 120 | ●●●○○ | ●●●○○ | ●●○○○ | 3,500 | MVP |
| **Rhino** (4x4) | 100 | ●●●○○ | ●●●●○ | ●●●●● | 6,500 | 1.0 |
| **Jumbo** (box truck) | 200 | ●●○○○ | ●●●○○ | ●●○○○ | 10,000 | 1.0 |
| **Whisper** (electric van) | 140 | ●●●●○ | ●●●●● | ●●○○○ | 14,000 | After release |

**Levels in the prototype** (ahead of the table above): level 1 uses an open pickup (60 trays). Once level 1 is delivered, level 2 opens: a closed truck with the kitchen's emblem and lettering (80 trays), on the same route, with the trays inside the box.

- **Upgrades**, 5 levels each: engine, suspension, tires, tank, cargo rack.
- **Cosmetics**: colours, truck-tail stickers, horns, lights. They do not affect performance.
- No real brand names or designs.

## 8. Economy

```
Income = trays fit to serve × map rate × star multiplier
         + coins on the road + bonus − fuel − fines − repairs
```

Rate per tray for Maps 1-5: 2 / 2.5 / 3 / 3.5 / 4. Star multiplier: ★ 1.0, ★★ 1.25, ★★★ 1.5.

An estimate when the player averages ★★, without fines or repairs, and saves every coin:

| Vehicle used | Map | Net per mission | Next purchase | Roughly |
|---|---|---|---|---|
| Little Truck | 1 | 160 | Swifty (1,500) | 10 missions |
| Swifty | 2 | 260 | Boxy (3,500) | 14 missions |
| Boxy | 3 | 455 | Rhino (6,500) | 15 missions |
| Boxy | 3 | 455 | Jumbo (10,000) | 22 missions |
| Jumbo | 5 | 990 | Whisper (14,000) | 15 missions |

This assumes a full load and every tray fit to serve, so in practice it takes a little longer. Missions can be repeated, and **Daily Orders** (3 random missions a day) are an extra source of coins.

**Monetization** *(assumption)*: free, with rewarded ads the player chooses (such as doubling coins) and a "no ads" purchase. No ads while driving, no loot boxes.

## 9. Extra ideas

The answer to "what else?". Sorted by impact against the cost of making it.

### Suggested for the MVP

| Idea | Why it is good |
|---|---|
| **Trays can spill** (4.1) | Gives meaning to rough roads. Without it, potholes are only decoration |
| **The 4-hour safe limit** (4.2) | Time pressure that comes from a real rule |
| **Good Driver Bonus** (4.6) | Stopping at a red light becomes a strategy, not a punishment |
| **Pupils' reactions** when the food arrives | A warm moment that is cheap to make |
| **A horn** to shoo chickens and goats | Funny, easy to make, typically Indonesian |

### Suggested for 1.0

| Idea | Explanation |
|---|---|
| **Several schools in one route** | The player decides the delivery order. Large variety from the same assets |
| **Collect empty trays** | A relaxed return trip where speeding is fine |
| **Road events** | A wedding party closing the road, a spill-over market, a rail crossing, a broken-down truck |
| **Traffic with character** | Waiting minibuses, motorbikes signalling left and turning right, novelty carts |
| **More weather** | Potholes hidden under puddles, roads closed by floods |
| **Special cargo** | Soup (spills easily), eggs (break easily), fruit (tough) |
| **Radio** | Dangdut koplo, pop, and a presenter with traffic news. Music must be original or licensed |

### After release

| Idea | Explanation |
|---|---|
| **Ghost races** | Opponents from friends' recorded routes, without a real-time server |
| **Run the kitchen** | Grow the fleet and hire drivers |
| **Photo mode** | Material for players to share on social media |
| **Seasonal events** | Ramadan, Independence Day (17 August), rainy season |

### Better avoided
- **Hitting pedestrians.** Townspeople always jump out of the way, and the player loses the ★★★ condition.
- **Jokes about pupils with food poisoning.** Real cases exist, so the reputational risk is large.
- **Political messages**, whether for or against the programme.

## 10. Controls, camera and display

- **Two modes**, chosen on the opening screen:
  - **Easy** (main button): automatic gas, assisted steering, the car does not leave the road and keeps its distance. Untouched, the food still arrives, but only for ★. For ★★★ the player must overtake, pick lanes and use turbo.
  - **Simulator**: gas, brake and steering fully in the player's hands.
- **Steering**, chosen in Settings: arrow buttons (default), round wheel, tilting the phone, or holding the left/right side of the screen. All four already work.
- **Keyboard** (laptop/PC): `W`/`↑` gas, `S`/`↓` brake/reverse, `A`/`D` or `←`/`→` steer (the on-screen wheel turns along), left `Shift` turbo, `H` horn. Menus: `Enter` play/continue, `M` Simulator mode, `Esc`/`P` pause, `R` restart.
- **Controls**: left-right buttons (default), virtual wheel, or tilt. Plus gas, brake, turbo and horn.
- **Camera**: behind the car (default), bonnet, and interior (1.0).
- **Assists**: anti-skid and light automatic braking, on by default for new players.

```
┌──────────────────────────────────────────────────────────┐
│ [Minimap]      Target 08:30 · Safe 10:00     Coins 1,250  │
│                                              Violations ●○○│
│                     ↑ 200 m, turn right                   │
│                                                          │
│ Trays   ████████░░ 57/60                    45 km/h      │
│ Fuel    █████░░░░░                                        │
│ [◄] [►]                  [Horn] [Turbo] [Brake] [Gas]     │
└──────────────────────────────────────────────────────────┘
```

**Accessibility**: status is never told apart by colour alone, vibration can be turned off, button size can be changed.

**Visual style**: realistic. Textures from photos of real surfaces, morning light, shadows, reflections, rice fields and Indonesian villages. Rewritten in version 0.3, because the low-poly style looked like a cheap game.

## 11. Technical specification

| Area | Choice |
|---|---|
| Pattern | MVVM for the UI, a pure C# domain for game rules, Unity components for gameplay. Details in ARCHITECTURE.md |
| Rendering | URP with Mobile and PC profiles, baked lighting, LOD, GPU instancing |
| UI | UI Toolkit with data binding |
| Car physics | Start with `WheelCollider`. If it is not stable enough on rough roads, switch to raycast suspension. Decided in the prototype phase |
| Roads | Unity Splines and modular prefabs. The surface type is read from the physics material |
| Traffic | A waypoint lane graph, pooled vehicles, active only around the player |
| Police | State machine: Patrol → Chase → Block → Search → Done |
| Data | ScriptableObjects for cars, missions, surfaces and economy, so tuning needs no code changes |
| Map assets | Addressables, loaded per map |
| Input and camera | Input System and Cinemachine |
| Save | A local JSON file with a version number and a backup |

### Performance targets
- Low-end phones (4 GB RAM): a steady 30 FPS. Mid-range: 60 FPS.
- Map loading at most 10 seconds on low-end phones.
- Initial download at most 200 MB.
- At most 25 active AI vehicles at a time.

### Things to watch
- **Unity 6.3 LTS support ends in December 2027** ([Unity](https://unity.com/releases/unity-6/support)). Lock the version during production, then schedule an upgrade before that date.
- **Google Play requires 16 KB memory page support** for apps targeting Android 15 and up ([Android Developers](https://android-developers.googleblog.com/2025/05/prepare-play-apps-for-devices-with-16kb-page-size.html)). Check every native plugin, ad SDKs above all.
- The latest target API level requirement is **not verified yet**. Check it in Play Console before the release build.

## 12. Requirements and done criteria (MVP)

| ID | Requirement | Done when |
|---|---|---|
| F-01 | Driving | The car can be controlled by touch and does not flip on normal roads |
| F-02 | Road surfaces | At least 4 surfaces feel different without looking at the info display |
| F-03 | Tray condition | On the same route, a smooth style keeps ≥ 95%, a reckless style < 70% |
| F-04 | Time | The target and safe limit run correctly, and stop while the game is paused |
| F-05 | Fuel and turbo | Consumption follows rules 4.4 and 4.5, running out calls a tow |
| F-06 | Traffic lights | A violation is recorded only when crossing the line on red |
| F-07 | Police | Levels 1 and 2 work, pulling over and escaping can both be completed |
| F-08 | AI traffic | Obeys lights and has no permanent jam within 15 minutes |
| F-09 | Missions | 20 missions on 2 maps can be completed |
| F-10 | Progress | 3 cars and upgrades can be bought, maps unlock by stars |
| F-11 | Save | Progress remains after the app is force-closed |
| F-12 | Tutorial | 4 of 5 new testers finish mission 1 without help |
| F-13 | Performance | Meets the targets of section 11 on the test devices |
| F-14 | Cross-platform | Android, iOS and PC builds succeed at the end of every stage, and platform `#if` exists only in `PlatformFactory` |
| F-15 | Quality | Game rules have automatic tests, and all tests pass before a build |

The MVP also includes every **S-xx** requirement with MVP priority in [standard-features.md](standard-features.md).

**Outside the MVP**: traffic cameras, level 3 police, multiple schools, road events, Google sign-in, ads, leaderboards.

## 13. Stages, metrics and risks

### Stages
Durations are left out because the team size is unknown. Every stage must pass its condition before moving on.

| Stage | Contents | Condition to continue |
|---|---|---|
| **0a. Foundation** | Folder structure, MVVM, save, tests, builds | Android and PC run, iOS builds successfully |
| **0b. Prototype** | 1 car, 1 road with 4 surfaces, tray meter, traffic, realistic graphics | Testers want to repeat the route without being told |
| **1. Vertical slice** | 1 complete mission on Map 1 at final quality, red lights, level 1 police | 30 FPS on low-end phones |
| **2. MVP** | All of F-01 to F-15, and S-xx with MVP priority | Passes the closed test |
| **3. Release 1.0** | Maps 3-4, 2 new vehicles, road events, monetization | Crash-free ≥ 99.5% |
| **4. After release** | Map 5, electric van, ghosts, seasonal events | Based on player data |

Status on 23 December 2026: 0a is finished for Android and macOS, iOS has not been built. Prototype 0b is playable on the emulator with realistic graphics; what remains is testing with players.

| Already playable | Not made yet |
|---|---|
| One 1 km route: kitchen, village, macadam, rice fields, dirt road, school | Other maps and missions |
| Two-way traffic, potholes, speed bumps, cars that signal and pull over | Traffic cameras, police levels 2 and 3 |
| Trays that shift and fall, stars, coins, turbo | Garage, upgrades, petrol station |
| Red lights, a patrol car chase, fuel and jerrycans | School zones, motorbikes |
| Easy and Simulator modes, pause, sound on/off | People on the road and pupils at school |
| Weather: automatic or chosen (clear, hot, rain, storm, fog), slippery roads and shallow floods | Wipers and headlights in the rain |

**Stage 0b matters most.** If protecting the trays on this one route is not fun yet, more maps and cars will not help.

### Starting metrics
These numbers are hypotheses, not market research:
- Mission 1 completion ≥ 85%.
- Return on day 1 ≥ 35%, day 7 ≥ 12%.
- An average of ≥ 3 missions per session.
- 40-60% of missions end with ★★ (a sign of balanced difficulty).

### Risks

| Risk | Handling |
|---|---|
| The car feels odd to drive | Settled in stage 0b, before making maps |
| Taken for an official government product | Fictional kitchen and logo, a disclaimer on the opening screen and store page, no logos of the nutrition agency or police |
| MBG is a sensitive topic | A positive, neutral tone. "MBG" is used only on signs and trucks as a pun ("Makan Bareng Gembira", happy meals together), not in the app name, icon or store title |
| The Play Store thinks it is an official government app | The emblem and names on trucks and kitchen are our own parody (Satuan Pelayanan Perut Gembul, "Round Belly Service Unit"; an emblem of a sprouting bowl lifted by two children, `ArtSource/logo-dapur-grid/logo.svg`). Real institutional emblems and names are not used, store page included. The store description says it is a fictional game not affiliated with any institution |
| Many players are children | Set a target age, follow the Google Play families policy, collect as little data as possible |
| Features keep growing | New ideas go into section 9, not straight into the MVP |
| Traffic and police are heavy on phones | A limit on vehicles, simpler AI in the distance |

## 14. Open decisions

| # | Question | Current assumption | Impact if changed |
|---|---|---|---|
| 1 | Team size and release target? | Unknown | Schedule and number of maps |
| 2 | Visual style? | **Decided: realistic** | - |
| 3 | Business model? | Free with rewarded ads | Section 8 and policy matters |
| 4 | Use the word "MBG" in the title? | Not in the title, fine in the description | Trademark risk and store search |
