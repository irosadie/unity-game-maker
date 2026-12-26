# PRD: NARIK, an Online Motorbike Taxi Simulator

"Narik" is what Indonesian drivers call going out to work for fares; "ojek" is a motorbike taxi.

| | |
|---|---|
| Version | 1.1, the vertical slice has been built |
| Date | 26 December 2026 |
| Platform | Android first. iOS is considered after a stable release |
| Engine | Unity 6.3 LTS (`6000.3.30f1`, already installed), URP, C# |
| Length of one play | 3 to 7 minutes, target average 5 to 5.5 minutes |
| Name | "NARIK" is still a working name, its trademark has not been checked |

## 1. Summary

NARIK is a 3D simulation game about a working day of an online motorbike taxi driver. One session is one **shift**: take 2 to 3 orders, face one big problem on the road, then go home with money. The money goes to fuel, servicing, bike upgrades and instalments. The story ends on day 30.

**The promise to players:** five minutes that feel like really working the road. Traffic jams, rainstorms, flat tires and odd customers, but always a decision you can make.

### Main decisions in this PRD

| Decision | Choice | Reason |
|---|---|---|
| Session length | Orders stop being offered at second 225, a session cannot pass 7 minutes | Tested through simulation, see chapter 5 |
| Incidents | At most 1 big and 2 small per shift | Realistic without feeling like punishment |
| Fuel and bike condition | Carried over between shifts | Makes servicing and refuelling a decision, not a random nuisance |
| Roads | Based on splines, not a grid | Bends and hills are the main request |
| MVP | 3 polished maps, not 6 half-done ones | Map quality is the main thing that sets us apart |
| Connection | Fully playable offline | Suits playing on the go, saves data |
| Monetization | Rewarded ads the player chooses. No forced ads | A short session is ruined when cut by an ad |

### Status on 26 December 2026

| Part | Status |
|---|---|
| Map 2, Hills | Fully playable: 31 segments, 8.58 km, climbs up to 17%. Open from day 1 for now |
| Map 1 and Map 3 | Not made yet |
| Drone and driver's-eye cameras | Finished, can be switched at any time while riding |
| Sign-up, base, shift, recap, instalment flow | Finished and tested. The day 30 ending screen exists, but has not been played up to |
| Food, passenger and parcel orders | Finished |
| Storm, flood, landslide, fallen tree, accident | Finished |
| Out of fuel, flat tire, breakdown, servicing | Finished. At most one flat tire per shift |
| Distance to a fuel seller | Furthest 338 m. The 200 m target has not been reached |
| Ads, analytics and store release | Not made yet |
| Testing on a real phone | Not yet. Only an Android 14 emulator and a Mac build |

## 2. Opportunity and competitors

The market is proven. **Ojol The Game** (CodeXplore) is reported to have 5 to 10 million downloads, with sources disagreeing on the exact number. Features listed on the App Store: taking orders, upgrading bike and phone, customer ratings, weekly leaderboards and Squads. It has ads and in-app purchases. There is also **Ojol Life** by Maleo.

The gap we aim for is a hypothesis that needs validating by playing both games and reading their Play Store reviews:

1. **Terrain that matters.** Climbs, descents and bends change how you ride.
2. **Weather and damage as mechanics.** Storms, floods, flats and breakdowns have warning signs, choices and consequences.
3. **Sessions that finish.** Every shift has a start, a peak and an end in under 7 minutes.
4. **A story that ends.** There is a 30-day goal, not just endless coin collecting.

## 3. Target players

| Persona | Play situation | What they look for |
|---|---|---|
| **Dimas, 19**, student | A phone of around Rp2 million, plays between classes | Quick challenges, cool bikes, jokes |
| **Rina, 27**, office worker | Plays on the train, one session per trip | Starts fast, can be left, needs no internet |
| **Pak Joko, 38**, ojek driver | Plays while waiting for orders | Correct details: pickup pins that are off, parking attendants, change |

Target age **13 and up**. The game is not aimed at children.

## 4. Design pillars

Every feature must support at least one pillar. If not, it is dropped.

1. **It makes sense.** Problems in the game feel like something that has happened on the road.
2. **There is always a choice.** Every incident has at least two ways out at different prices.
3. **Pleasant to ride.** The bike must be fun even without an order.
4. **Respect for the player's time.** Quick to start, quick to finish, safe when interrupted.

**Not made:** multiplayer, a giant open city, blood or graphic injury, real-money prizes, gambling or gacha, real ojek brands, and precise replicas of city maps.

## 5. Structure of a 3 to 7 minute session

| Stage | Time | Contents |
|---|---|---|
| Loading the map | at most 8 s | Tips and weather forecast |
| Briefing | at most 8 s, can be skipped | Today's mission, bike condition, a "Go!" button |
| Active shift | 2 to 5 minutes | 2 to 3 orders and incidents |
| Recap | ±25 s | Earnings, rating, mission, a "Next shift" button |

**Rules that protect the length:**

- `S-1` New orders stop being offered after second 225 of the shift.
- `S-2` The dispatcher picks distances by the time left. The last order is automatically shorter.
- `S-3` A big incident may not appear after second 180 or with less than 40 seconds left on the deadline.
- `S-4` Every order has a deadline. Past it the rating drops, 30 seconds later the customer cancels. Even an idle player cannot stretch the session.
- `S-5` After one order is finished, the **Go home** button is active. This is the way out for a short session.
- `S-6` The tutorial is a special shift of about 4 minutes with 2 orders.

**Simulation results** (20,000 shifts per row, `tools/sim_balance.py`):

| Map | Beginner, median | Skilled, median | Longest | Orders per shift |
|---|---|---|---|---|
| Outskirts | 5:00 | 5:32 | 6:22 | 2.3 to 2.8 |
| Hills | 5:04 | 5:30 | 6:24 | 2.1 to 2.6 |
| Metropolitan | 5:23 | 4:59 | 6:38 | 2.0 to 2.3 |

This simulation uses assumed average speeds and does not model players who get lost or stand still. The numbers must be tested again with playtest data.

## 6. Flow from A to Z

```mermaid
flowchart TD
  A[Open the game] --> B{Is there a save?}
  B -- No --> C[Partner sign-up: name, jacket, plate]
  C --> D[Tutorial shift]
  B -- Yes --> E[Base]
  B -- Interrupted shift --> P[Offer to resume the shift]
  D --> E
  E --> F[Check the bike: fuel, service, upgrades]
  E --> G[Choose map and time]
  F --> G
  G --> H[Briefing: weather and mission]
  H --> I[Ride around, look for orders]
  I --> J{Order offered}
  J -- Declined or timed out --> I
  J -- Accepted --> K[Pick up a passenger, food or parcel]
  K --> L[Deliver: jams, weather, incidents]
  L -- Arrived --> M[Hand over and get paid]
  L -- Cancelled or failed --> N[Penalty]
  M --> O{Time left?}
  N --> O
  O -- Yes --> I
  O -- No, or Go home --> Q[Shift recap]
  P --> I
  Q --> R{Instalment day?}
  R -- Yes --> S[Pay or ask for relief]
  R -- No --> T{Day 30?}
  S --> T
  T -- Not yet --> E
  T -- Yes --> U[The end, then free mode]
```

## 7. Order system

### 7.1 Riding around for orders

- The minimap shows **busy zones** (market, station, school, food court) that change with the hour.
- Inside a zone, orders appear every 3 to 5 seconds and fares rise 10 to 25%. Outside, every 5 to 8 seconds.
- If there is no order for 12 seconds, the system must give an offer. Players must not be idle.

### 7.2 Offer card

The card holds: order type, pickup and delivery distance, net earnings, traffic on the route and the customer's note. Time to choose: 8 seconds. Declining is allowed, but an acceptance rate below 60% lowers the quality of offers.

### 7.3 Three order types

| Type | At pickup | On the road | On arrival |
|---|---|---|---|
| **Passenger** | Answer the chat, find the waving person, put on the helmet | A **comfort** bar: drops through hard braking, potholes and speeding | Paid in cash or by balance |
| **Food** | Queue, then **match the order** with the receipt | An **order contents** bar: soup spills when leaning or jolted | Follow the note: knock, leave with security, or hang on the fence |
| **Parcel** | Check the packaging, you may ask to open a suspicious parcel | Documents race the clock, fragile goods need a smooth ride | Hand over with a code |

### 7.4 Customer types

| Type | Trait | Effect on play |
|---|---|---|
| In a hurry | "I'm late for an interview!" | Deadline 20% shorter, a big tip when on time |
| Afraid of speed | "Slowly please, I get scared easily" | Dislikes going above 40 km/h, comfort is 1.7 times more sensitive |
| Carrying shopping | A lot of bags | Acceleration drops 15%, felt more on climbs |
| Talkative | Pours their heart out | Your answers affect the tip |
| Student | Small fare, asks to go through the alleys | Shortcuts count as a bonus |
| Birthday cake | The most fragile order | Fare up 30%, jolts do 2 times the damage |

### 7.5 Short interactions, at most 10 seconds each

- **Match the order:** choose 1 of 3 bags whose contents match the receipt.
- **Change:** tap notes and coins until it is exact. Too little lowers the rating, too much costs you.
- **Parking attendant:** appears suddenly as you are about to leave. Pay Rp2,000 or go, followed by a whistle.

Fares are always shown in multiples of Rp500 so counting change makes sense.

### 7.6 Rating and pay

```
fare   = (6,000 + 2,700 × app km) × map factor × type factor
rating = 5 − lateness − comfort or contents − interaction mistakes − violations
```

One metre in the world is shown as 5 metres in the app. A 500 metre route reads 2.5 km, so its fare feels natural even though the trip takes about a minute.

The account rating is the average of the last 20 orders. Below 4.2, good offers become fewer. Below 3.8 for 3 shifts, the player enters a **coaching shift** to restore the account. No account is ever lost permanently.

## 8. Riding

### 8.1 Controls

**Landscape** orientation. The left thumb steers, the right thumb does gas and brake. Small buttons: horn and action (pick up, refuel, patch).

| Mode | For whom | How it works |
|---|---|---|
| **Relaxed** (default) | New players | Automatic gas, the player focuses on steering and braking |
| Manual | Skilled players | Full gas and brake, 10% XP bonus |
| Tilt the phone | Optional | Steer with the motion sensor, adjustable sensitivity |

Buttons are at least 48 dp, their positions can be moved, and there is a left-handed mode.

### 8.2 Riding feel

- Traffic drives on the **left**. The bike can weave between cars and use the alleys.
- An arcade-realistic model: body lean follows speed and bend radius, suspension travel is visible.
- Nearly brushing a car gives an effect and a small "Smooth slip" bonus. Real contact still costs you.
- A light crash only makes you wobble. A hard one brings the bike down, the player is up again within 3 seconds. No blood.
- Being stuck for more than 4 seconds brings up a **Back to road** button.

| Condition | Grip | Effect |
|---|---|---|
| Dry asphalt | 100% | Normal |
| Wet | 78% | Longer braking distance |
| Storm or puddle | 62% | Tires can slip under hard braking |
| Sand or gravel | 65% | Bends run wide |

### 8.3 Climbs and descents

- **Up:** speed drops with the bike's power and load. A weak bike with a passenger may be down to 15 km/h on a 14% climb.
- **Down:** the bike speeds up by itself. Holding the brake for more than 6 seconds heats it, its power falls to as low as 40%, and smoke appears. The answer is braking on and off or stopping for a moment.
- **Hairpins:** there is a sign and a safe-speed line on the road. Too fast means running wide into the oncoming lane.

### 8.4 Camera

A rear camera that follows the road by default, plus a helmet view. In bends the camera looks towards the exit. Camera shake can be turned off.

## 9. Maps

### 9.1 Road building rules

All roads use **splines**. One set of spline data produces the road shape, traffic lanes, GPS routes and minimap, so the four never disagree.

| Element | Limit |
|---|---|
| Straight without variation | At most 120 m |
| Ordinary bend | Radius 30 m or more, safe at ±40 km/h |
| Sharp bend | Radius 18 to 30 m, a sign is required |
| Hairpin | Radius 12 m, safe at ±25 km/h, sign and mirror required |
| Ordinary climb | Up to 10% |
| Extreme climb | 14%, at most 80 m long |
| Road width | Alley 3 to 4 m, local 7 m, arterial 14 m |
| Total road per map | 4 to 5 km |
| Alternative routes | At least 2 for every pair of zones |

The last rule matters: when a flood or accident closes a road, the destination must still be reachable. This is checked automatically in the editor.

### 9.2 MVP maps

#### Map 1: Outskirts, fare ×1.0, open from the start
- **Mood:** housing, rice fields, food stalls and railway tracks. Inspired by the outskirts of Bekasi.
- **Shape:** nearly flat. Long winding field roads, branching alleys, one main road.
- **Typical challenges:** a rail crossing, speed bumps, chickens crossing, and a road closed for a wedding party.
- **The moment to remember:** the barrier starts to come down, and you choose between waiting 15 seconds or going round through the alleys.
- **Lesson:** basic controls, shortcuts, reading the GPS.

#### Map 2: Hills, fare ×1.25, opens at level 3
- **Mood:** tea plantations, villas, grilled corn stalls and fog. Inspired by Lembang.
- **Shape:** 60 m of height difference, a main road circling the hill, 5 hairpins, one steep shortcut.
- **Typical challenges:** hot brakes, fog, small landslides, vegetable trucks crawling uphill.
- **The moment to remember:** coming down the mountain in a storm with a meatball soup order full to the brim.
- **Lesson:** momentum, braking on and off, choosing a strong bike.

#### Map 3: Metropolitan, fare ×1.5, opens at level 6
- **Mood:** high-rises, flyovers, neighbourhoods behind the offices. Inspired by Jakarta.
- **Shape:** curving arterials, flyovers, a roundabout, U-turns and dense alleys.
- **Typical challenges:** layered jams, traffic cameras, a flooded underpass, buses cutting across lanes.
- **The moment to remember:** slipping between two jammed lanes while the passenger's interview countdown is running.
- **Lesson:** reading traffic and choosing routes.

### 9.3 Maps after release

| Order | Map | What sets it apart |
|---|---|---|
| 4 | Coast (inspired by Bali) | A winding cliff road, sand on the asphalt, tourists, sea wind |
| 5 | River City (inspired by Pekanbaru) | Long bridges, blazing heat, haze |
| 6 | Old Town (inspired by Yogyakarta) | Pedicabs, horse carts, brick alleys, cultural events |

### 9.4 Variation against boredom

Every map has 4 times of day (morning, midday, afternoon, night), 5 kinds of weather, and 6 to 8 event locations that are shuffled. At least 25 pickup and drop-off points per map.

## 10. Traffic and jams

| Level | GPS colour | Car speed | Gap for motorbikes |
|---|---|---|---|
| Flowing | Green | 35 to 50 km/h | Wide |
| Dense | Yellow | 15 to 30 km/h | Medium |
| Jammed | Red | 0 to 12 km/h | Narrow, always at least 1.1 m on one side |

- The cause of a jam must be **visible**: a red light, a waiting minibus, roadworks, an accident or a flood.
- The GPS offers a **main route** and a **shortcut**, each with an estimated time.
- Vehicles: family cars, minibuses, buses, trucks, three-wheelers, other motorbikes. Each has habits that can be learned, for example minibuses stop suddenly after their indicator blinks.
- Lights take turns per direction. **Turning left straight away** is allowed where a sign permits it.
- Running a light, riding against traffic or using the pavement is recorded as a violation. Tickets happen only where there is a camera or an officer, and cameras always have a warning sign.
- Two vehicles locked against each other for more than 8 seconds outside the player's view are moved.

## 11. Weather and rainstorms

| Weather | Visibility | Effect |
|---|---|---|
| Clear | 100% | Normal |
| Scorching | 100% | Stamina drops faster at midday |
| Drizzle | 85% | The road starts to get slippery |
| **Rainstorm** | 55% | Slippery, side wind, lightning, puddles |
| Fog | 45% | Lights required, cars only visible up close |

### Course of a storm (±75 seconds)

1. **Signs, 10 seconds.** The sky darkens, wind shakes the trees, a message comes in on the drivers' group.
2. **Choice.** Stop to put on a raincoat (4 seconds), shelter at a bus stop, or ride on.
3. **Peak, 45 seconds.** Wind pushes the bike one way for 1 to 2 seconds, preceded by leaves flying in the same direction. Lightning lights the road. Puddles grow at low points.
4. **Consequence.** One road may be closed by a fallen tree or flood. The GPS recalculates the route.
5. **Easing, 20 seconds.** The road is still wet, and food orders rise by 20%.

**Puddles** have a depth that can be read from a gauge post and the car in front:

| Depth | Slow (below 15 km/h) | Fast |
|---|---|---|
| Ankle deep | Safe | Splashes, comfort drops |
| Knee deep | 15% chance of a breakdown | 70% chance of a breakdown |
| Above the knee | Closed, you must go round | Closed |

Lightning flashes can be reduced in settings for light-sensitive players.

## 12. Fuel, damage and servicing

Four bike conditions carry over from shift to shift: **fuel, tires, engine, brakes**.

### 12.1 Fuel

- One shift uses about 22 to 28% of the tank, so refuelling is needed every 3 shifts. Climbs and full gas use more.
- Warnings at 20% (yellow icon) and 8% (the bike starts to stutter). The briefing also warns when there is not enough fuel.
- **Petrol station:** hold the button to fill. Stopping exactly on a round amount gives a small bonus. Full from empty costs Rp30,000.
- **Bottled fuel at a stall:** 25% more expensive, but close and quick.

**When fuel runs out on the road:**

| Choice | Time | Cost |
|---|---|---|
| Push the bike to the nearest seller | 10 to 25 s, depending on distance | The price of retail fuel |
| Call a fellow driver | 15 s | Rp15,000, gives 15% fuel |
| Watch an ad (at most 1 per shift) | The ad's length, the shift clock stops | Free, gives 15% fuel |

The map must have a fuel seller within 200 m of any point.

### 12.2 Flat tire

- Causes: hitting a pothole at speed, a nail, or worn tires. Potholes are always visible from at least 25 m in daylight.
- Signs: steering pulls to one side, a squealing sound, top speed 20 km/h.

| Choice | Time | Cost | Consequence |
|---|---|---|---|
| **Patch it yourself** (needs a kit) | 12 to 18 s, a timing tap game | Rp4,000 | The quickest when skilled |
| Tire repairman | 20 s plus the ride there | Rp12,000 | A certain result |
| Ride on anyway | 0 | Rp35,000 later | Damaged rim, comfort plummets |

### 12.3 Breakdowns and other damage

| Problem | Cause | Solution |
|---|---|---|
| Flood breakdown | Charging through a puddle | Dry the spark plug: 3 sliding steps, 10 to 15 s |
| Hot brakes | A long descent | Stop for 5 s or brake on and off |
| Hot engine | Full gas uphill | Ease off the gas, power drops temporarily |
| Weak V-belt or chain | Not serviced for a long time | Acceleration drops 20%, a workshop visit is required |

### 12.4 Servicing

- Bike condition drops 6 to 12 points per shift, plus crash damage.
- **Light service** Rp600 per point. Below 45 the chance of an engine incident doubles, below 25 the bike may not be used.
- **No dead ends:** when there is not enough money, the workshop lends up to Rp50,000, taken as 25% of the next shift's earnings.
- Servicing takes only two taps from the Base, and there is a "Maintain all" button.

## 13. Incident director

One system controls all events so a shift feels alive without piling up bad luck.

- `I-1` At most **1 big incident** and **2 small ones** per shift.
- `I-2` At least 35 seconds between incidents. None in the first 20 seconds.
- `I-3` Every incident gives at least 1.5 seconds of warning before it has an effect.
- `I-4` The same big incident does not appear two shifts in a row.
- `I-5` The chance of a big incident is 22% on map 1 and 32% on maps 2 and 3.
- `I-6` After two bad shifts in a row, the chance of a big incident is halved. The player is not told.
- `I-7` Running out of fuel and the consequences of a neglected bike are **not** random incidents. They result from the player's decisions and do not use the quota.

| Big | Small |
|---|---|
| Flat tire, flood breakdown, fallen tree, an accident closing the road, a small landslide, a wedding party closing the road | A cat or chicken crossing, a waiting minibus, roadworks, a document check, a pickup pin that is off, a customer changing the destination |

## 14. Economy, progress and story

### 14.1 The 30-day story

Your bike was bought on credit. Pay it off within 30 days while helping your family. One shift equals one day, so the game is finished in about 2.5 to 3 hours of play.

| Day | Instalment | Event |
|---|---|---|
| 7 | Rp120,000 | An old friend invites you into the drivers' community |
| 14 | Rp180,000 | Your younger sibling tells you they got into university |
| 21 | Rp240,000 | A big storm, a special evacuation shift |
| 28 | Rp300,000 | The last instalment |
| 30 | - | The ending: you receive the ownership papers, then free mode |

**When you cannot pay:** the first missed instalment can be postponed 3 days with a 10% penalty. Miss it again and the bike is replaced by a weaker borrowed one until the debt is paid. The story has three endings: paid on time, paid late, and paid with savings.

### 14.2 Economy simulation results

Starting with Rp50,000, instalments already deducted, upgrades not deducted:

| Player | Balance day 7 | Day 14 | Day 30 | Cost per shift | Ever missed an instalment |
|---|---|---|---|---|---|
| Beginner | Rp110 thousand | Rp131 thousand | Rp172 thousand | Rp13,600 | 11% |
| Average | Rp168 thousand | Rp237 thousand | Rp328 thousand | Rp13,900 | 0% |
| Skilled | Rp219 thousand | Rp336 thousand | Rp537 thousand | Rp14,700 | 0% |

This means an average player can buy one new bike and a few upgrades before the end, with a real risk when overspending. Upgrades are not modelled yet, so these numbers are the upper limit for spending.

### 14.3 Shopping

| Bike | Price | Character |
|---|---|---|
| Inherited underbone | Free | Frugal and tough |
| Automatic 110 | Rp150,000 | Nimble in jams |
| Maxi 155 | Rp280,000 | Comfortable, easier passenger ratings |
| Sport 150 | Rp450,000 | Fast and strong uphill, less comfortable |

| Upgrade | Price per tier (3 tiers) | Effect per tier |
|---|---|---|
| Engine | Rp35, 50, 70 thousand | Acceleration +8% |
| Brakes | Rp25, 40, 55 thousand | Braking +10%, resists heat better |
| Tires | Rp25, 40, 55 thousand | Wet grip +6%, chance of a flat −20% |
| Suspension | Rp30, 45, 60 thousand | Jolts −12% |

One-time gear: passenger raincoat (Rp25,000), thermal bag (Rp40,000), patch kit (Rp20,000), windbreaker (Rp30,000).

### 14.4 Levels, missions and stamina

- XP from orders, ratings and missions. Map 2 opens at level 3 (target day 9), Map 3 at level 6 (target day 19).
- One main mission per shift with a Rp15,000 bonus, for example "Deliver meatball soup without spilling" or "Go home without a violation".
- **Stamina** is restored automatically every shift. Within a shift it drops faster in scorching heat and rain. When low, the screen edges darken until the player stops at a stall for a moment. Stamina is **not** a limit on how much you can play.

## 15. Screens and display

| Screen | Required contents |
|---|---|
| Title | The player's bike in a city mood, a Play button |
| Partner sign-up | Name, jacket colour, number plate. Finished in under 30 seconds |
| Base | The 3D bike, balance, day number, next instalment, the Start button |
| Garage | Fuel, tires, engine, brakes, "Maintain all", upgrades, bikes |
| Choose a shift | Map, time, weather forecast, estimated earnings |
| HUD | Directions, time left, customer bar, speed, fuel, minimap |
| Order card | The offer and a countdown |
| Interactions | Chat, match the order, change, patching, drying the spark plug |
| Pause | Continue, settings, end the shift |
| Recap | Earnings, costs, rating, mission, next shift |
| Instalments and ending | Pay, postpone, and the closing scene |
| Settings | Controls, graphics, sound, language, accessibility, delete data |

**HUD rules:** a warning appears only when relevant. No more than 5 elements visible during normal riding. The middle of the screen is always empty.

**Accessibility:** text can be enlarged, bars are not told apart by colour alone, vibration and shaking can be turned off, captions for all important sounds.

## 16. Art and sound

- **Style:** realistic 3D. Kept in check on cheap phones with LOD, texture compression and vehicle limits per class. The asset list is in `docs/ASSETS.md`.
- **Identity:** Indonesian streets. Catfish stall banners, tangled cables, orange water tanks, carts, food stalls and neighbourhood guard posts.
- **Brand colours:** minibus blue, yellow and white. Green is deliberately avoided so it does not resemble existing ojek brands.
- **Brands:** all names of apps, bikes, shops and restaurants are fictional.
- **Sound:** a different engine per bike, rain that changes under a shelter, horns, the parking attendant's whistle, and the rail crossing bell.
- **Music:** lo-fi with a touch of dangdut and gamelan, can be turned off. All assets must be licensed or self-made, and recorded in `docs/LICENSES.md`.

## 17. Technical

### 17.1 Project settings

| Item | Decision |
|---|---|
| Rendering | URP Forward+, Vulkan first, OpenGL ES 3.0 as fallback |
| Build | IL2CPP, ARM64, Android App Bundle |
| Target API | 36 |
| Minimum API | 26 (Android 8.0). Unity 6.3 itself supports API 25 and up |
| 16 KB memory pages | Must pass. All native plugins are checked before use |
| Unity packages | Input System, Cinemachine, Splines, Addressables, Localization, Test Framework |
| Not used | DOTS. The number of vehicles is still fine with object pooling and Burst |

The toolchain on this Mac is ready: the Android module, SDK 36, NDK 27.2, and Unity's own OpenJDK.

### 17.2 Performance targets

| | Low | Mid-range |
|---|---|---|
| Example class | 3 GB RAM, Adreno 610 GPU | 6 GB RAM, Mali-G68 GPU or better |
| Frame rate | A steady 30 fps | 60 fps |
| Render resolution | 70% | 85 to 100% |
| Triangles on screen | 150 thousand | 350 thousand |
| Active vehicles | 25 | 45 |
| Shadows | The player's bike only | Everything, 40 m distance |
| Total memory | Under 700 MB | Under 1.1 GB |

For both: download size under **150 MB**, from opening the game to the Base in under 10 seconds, map loading under 8 seconds, and never below 80% of the target fps after 15 minutes of play (heat test).

### 17.3 Architecture

```
Assets/_Narik/
  Scripts/
    Core/       GameState, SaveService, EventBus, TimeScale
    Vehicle/    BikeController, BikeStats, SurfaceProbe, Wear
    Roads/      RoadNetwork (spline), LaneGraph, RoutePlanner, RoadMeshBuilder
    Traffic/    TrafficSpawner, VehicleAgent, TrafficLight, Congestion
    Orders/     Dispatcher, OrderFlow, Customer, Rating, Fare
    World/      WeatherSystem, StormSequence, FloodZone, IncidentDirector
    Economy/    Wallet, Installment, Garage, Shop
    UI/         HUD, Phone, MiniGames, Screens
  Data/         ScriptableObjects: maps, bikes, customers, incidents, dialogue
  Maps/  Art/  Audio/
  Tests/        EditMode, PlayMode
```

- **Core logic is separate from Unity.** Fares, ratings, economy and dispatcher are pure C# so they can be tested without opening a scene.
- **All numbers live in ScriptableObjects.** Changing a fare needs no code change.
- **Bike physics:** one Rigidbody with kinematic steering and raycasts to the road, not a two-wheel simulation. More stable on cheap phones.
- **Traffic:** vehicles follow spline lanes and are active only within ±180 m. Distant ones use simple logic.
- **The random seed of every shift is stored**, so bugs can be repeated exactly.

### 17.4 Saved data

- A local JSON file with a version number, checksum and one backup. Written to a temporary file, then swapped.
- Saved when an order is finished, on returning to the Base, and when the app goes to the background.
- **An incoming call or the system closing the app:** the shift can be resumed from the last order within 24 hours. After that the shift is closed and money already earned still counts.
- No sign-in in the MVP. A cloud backup through Google Play Games comes in the next version.

### 17.5 Analytics

Only after the player's consent, without names or locations. Events recorded: `tutorial_step`, `shift_start`, `shift_complete` (duration, orders, reason for stopping), `order_result`, `incident` (type, choice, result), `refuel`, `service`, `buy`, `installment`, `ad`, `low_fps`.

## 18. Monetization and store rules

**MVP**
- Rewarded ads the player chooses, at most 1 inside a shift (emergency fuel) and 1 at the recap (doubled tip).
- No ad appears by itself. The game can be finished without watching a single one.

**After release:** a one-time "Support NARIK" pack (no ad offers and a bonus jacket) and bike cosmetics. Fuel, game money and advantages are not sold.

**Obligations before release**

| Item | Status in December 2026 |
|---|---|
| Target API 36 | Required for new apps since 31 August 2026 |
| 16 KB support | Required for apps targeting Android 15 and up |
| Closed test | **Personal** developer accounts created after 13 November 2023 need at least 12 testers for 14 days in a row |
| IGRS rating | Suspended by the ministry in April 2026, its reactivation is reported to be targeted for 2026. **Check its status again before release** |
| Others | Privacy policy, Data Safety form, content rating questionnaire, and ad consent |

## 19. Scope and acceptance criteria

**P0** is required in the MVP. **P1** goes into the MVP when P0 is stable. **P2** comes after release.

| ID | Feature | Priority | Accepted when |
|---|---|---|---|
| F-01 | Bike controls and physics | P0 | 8 of 10 new testers finish one lap without help |
| F-02 | Spline road network | P0 | Road shape, car lanes, GPS and minimap come from one set of data |
| F-03 | Climbs, descents, hairpins | P0 | Weak and strong bikes differ by at least 15% in time on the same climb |
| F-04 | Traffic and jams | P0 | 10 minutes of simulation without a permanently locked jam |
| F-05 | Passenger and food orders | P0 | Work from offer to payment, including cancelled and late |
| F-06 | Session length | P0 | 95% of playtest shifts take 3 to 7 minutes, none over 7:30 |
| F-07 | Fuel and petrol stations | P0 | Running out always has a way out, even with a balance of Rp0 |
| F-08 | Flat tires and patching | P0 | All three choices work and their consequences match table 12.2 |
| F-09 | Servicing and bike condition | P0 | Carried over between shifts and kept after the app is closed |
| F-10 | Rainstorm and puddles | P0 | All five phases run, fps stays on target |
| F-11 | Incident director | P0 | 1,000 automatic shifts do not break `I-1` to `I-5` |
| F-12 | Economy and instalments | P0 | There is no state in which the player can no longer play |
| F-13 | Maps 1, 2 and 3 | P0 | Every pair of points stays connected when one road is closed |
| F-14 | Save and resume | P0 | The app is force-killed 50 times without corrupt data |
| F-15 | Tutorial | P0 | 85% of new testers finish it |
| F-16 | 30-day story and ending | P0 | Can be finished from the start without debug tools |
| F-17 | Parcel orders | P1 | Three kinds of parcels with different traits |
| F-18 | Breakdown, hot brakes, hot engine | P1 | Cause and solution are understood without reading long text |
| F-19 | Police checks and traffic cameras | P1 | There is always a warning before a fine |
| F-20 | Rewarded ads | P1 | An ad that fails to load does not hold up the game |
| F-21 | English | P1 | All text goes through the localization table |
| F-22 | Maps 4 to 6 | P2 | Follow the rules of chapter 9 |
| F-23 | Scoreboard, cloud save, iOS | P2 | Decided after release data |

## 20. Stages

The next stage starts only when the previous one's condition passes.

| Stage | Result | Pass condition |
|---|---|---|
| **1. Bike feel** | The bike, one winding hilly track, touch controls, no art | Testers want to repeat without being told. 30 fps on low-end phones |
| **2. One complete order** | Spline roads, traffic, GPS, 1 passenger and 1 food order, recap | New players understand without an explanation. The session fits the range |
| **3. Polished slice** | Map 2 at final quality, storm, flats, fuel, servicing | Looks and feels like a finished game. Size and memory on target |
| **4. Complete contents** | 3 maps, economy, story, all P0 | Can be finished. All P0 criteria pass |
| **5. Closed test** | P1, balancing, fixes | At least 99.5% crash-free, Google Play's 14-day test finished |
| **6. Release** | Indonesia first | The chapter 18 checklist is done |

Map 2 is deliberately built first because it is the hardest technically (height, bends, storms) and best shows what sets this game apart.

## 21. Testing

- **EditMode:** fares, ratings, fuel, instalments, dispatcher and save migration.
- **PlayMode with a bot:** an automatic rider follows the GPS and plays 1,000 shifts. It records duration, dead-end orders, locked jams and balance.
- **Map validation in the editor:** radius, slope, alternative routes and distance to a fuel seller according to chapters 9 and 12.
- **Real devices:** at least 1 low-end and 1 mid-range phone. An emulator only checks function, not performance.
- **Interruptions:** incoming call, screen off, switching apps, low battery, no internet, full storage.

### Starting targets after release

These are internal targets for evaluation, not industry benchmarks.

| Measure | Target |
|---|---|
| Tutorial finished | 85% |
| Day 1 / day 7 retention | 35% / 12% |
| Shifts per app session | 2 or more |
| Players reaching day 7 of the story | 30% |
| Crash-free | 99.5% |

## 22. Risks

| Risk | Impact | Handling |
|---|---|---|
| Touch controls feel stiff | Players leave in the first minute | Proven first of all in Stage 1 |
| Storm and traffic are heavy on cheap phones | Fps collapses | Shader-based rain, vehicle limits per class, testing from Stage 1 |
| Making 3 maps takes long | Release slips | A modular kit and spline road tools. Map 3 can move to the first update |
| Incidents feel unfair | Bad reviews | 1.5 seconds of warning, always a choice, rules `I-1` to `I-6` |
| Seen as copying an ojek brand | Removal from the store | Fictional brands, colours and terms. Check the name before release |
| Seen as encouraging reckless riding | Image and age rating | Violations always cost you, no violent content |
| IGRS rules change | Release held up | Watch from Stage 4 |

## 23. What you need to decide

Without an answer, development uses the recommendation in the right column.

| No | Question | Recommendation |
|---|---|---|
| 1 | Landscape or portrait? | **Landscape**, a wider road view for bends |
| 2 | Visual style | **Decided 26 December 2026: realistic** |
| 3 | May assets be bought from the Unity Asset Store? | **Yes** for generic vehicles and buildings, while typically Indonesian things are self-made |
| 4 | Release with a personal or organization account? | **Organization** if there is a legal entity. First check whether the 12-tester rule applies |
| 5 | Final name and package ID? | Use "NARIK" for now. The package ID cannot change after publishing |

## Final decisions

- **The player's bike must be detailed up close** (revision 26 Dec 2026, "the bike lacks detail"). Made from the LOD0 model plus `tools/motor_detail.py`: body striping and lettering, a speedometer with a needle, the driver's phone in a handlebar holder, switches and brake cables, a front plate matching the rear (AB 1234 XY), red rim trim, exhaust guard. The underbone is about 106 thousand triangles, the Maxi 120 thousand (previously about 28 thousand for the underbone). Smoothness on an Android phone has not been measured. Traffic motorbikes were not changed.

## Appendix A: sample text

- **Drivers' group:** "Careful, the lower road is flooded, small bikes don't force it." / "Melati Street is closed, there's a wedding. Full dangdut show."
- **Late passenger:** "Oh no, HR is already calling..."
- **Scared passenger:** "I'll just close my eyes."
- **Food customer:** "Just leave it on the fence, the baby's asleep. Don't ring the bell please."
- **Parking attendant:** "Keep coming, keep coming... stop! Two thousand, boss."
- **Workshop:** "When was this last serviced, boss, last century?"

Casual language, insulting no group, without swearing.

## Appendix B: sources

- Competitors: [Ojol The Game on the App Store](https://apps.apple.com/app/id1629023470), [AppBrain CodeXplore](https://www.appbrain.com/dev/CodeXplore/), [IDN Times](https://www.idntimes.com/tech/games/viral-game-simulator-ojol-the-game-c1c2-01-w78xc-0678t9), [Apptopia Ojol Life](https://apptopia.com/google-play/app/com.maleo.ojollife/about)
- Target API: [Google Play Console](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en)
- Closed test: [Google Play Console](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en)
- Unity 6.3 on Android: [Unity documentation](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/introducing/requirements-and-compatibility)
- 16 KB pages: [Unity Discussions](https://discussions.unity.com/t/info-unity-engine-support-for-16-kb-memory-page-sizes-android-15/1589588)
- IGRS: [suspension, Katadata](https://katadata.co.id/amp/digital/teknologi/69e2365827af3/komdigi-tunda-sementara-igrs-sampai-investigasi-dugaan-data-bocor-selesai), [reactivation plan, Metro TV](https://www.metrotvnews.com/read/k8oCQjr0-kemkomdigi-pastikan-reaktivasi-igrs-rampung-2026)
