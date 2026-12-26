# PRD: Sluncur (working title)

**A relaxed gliding game: a chubby cat surfs on water, opens a paraglider when airborne, and glides freely along a path towards its mission.** "Sluncur" comes from the Indonesian word for gliding.

| | |
|---|---|
| Version | 1.0 (draft for review) |
| Date | 25 December 2026 |
| Platform | Android and iOS, portrait, one thumb |
| Genre | Casual arcade, 3D third person, no game over |
| Status | Waiting for 5 decisions in [section 18](#18-open-decisions) |

---

## 1. Summary

The player controls **Moci**, a courier cat that delivers parcels along rivers, lakes and the sky. On water it stands on a surfboard. As soon as a wave or waterfall throws it up, a **cat-eared paraglider** inflates and it floats. Every mission has a clear goal, but how to get there is free: the path is a wide corridor that guides, not a rail.

What we sell is **the feel of gliding**: dive, rush, swing up, land softly on water, then do it again. If the first 60 seconds do not feel good without a score, without rewards and without final graphics, this game does not deserve to continue. That is why the first development stage tests only that.

### Three pillars

Every feature proposal is tested against these three pillars. A feature that breaks one of them is refused.

1. **It flows.** Motion never stops suddenly. Mistakes cost speed, they do not start you over.
2. **Free but guided.** Players always know where to go, and can always choose which way.
3. **The cat is alive.** Moci reacts to everything that happens, and stays adorable even though the camera sees it from behind.

---

## 2. References and what sets us apart

### What the screenshots show

The four screenshots come from an Instagram ad by `timesurferevolution`. That is an **ad video**, so it may not match the actual gameplay.

| Moment in the ad | What makes it satisfying | Applied in Sluncur |
|---|---|---|
| Speeding along a river with a long foam trail | Speed is visible in the foam and water lines | A long foam trail whose width follows the speed |
| Floating under a giant flower | Scale: a small character, a grand world | One giant landmark in every mission |
| Leaning sharply over a river bend | The turn is felt through the whole body | Board, body, tail and camera all lean |
| Silence on a misty lake | A calm pause after tension | Every mission closes with a calm zone |

### Similar games

- **Surf Evolution** (App Store): launched with a slingshot, chasing the furthest distance, then upgrading the board, slingshot and income [[6]](#sources). Its link with the ad account above is not confirmed.
- **Time Surfer** (Kumobius): one-touch control over hills, with a time-rewind mechanic [[7]](#sources).

Both chase distance or survival. The gap for Sluncur is **a journey with a destination**: every glide has a beginning, a peak and a warm ending.

### Deliberately different

The gliding mechanic may inspire, but assets and identity must be original. The hula-statue character, red board, giant upside-down flower, and the name and logo of the reference game are **not copied**.

| Aspect | Reference (from the ad) | Sluncur |
|---|---|---|
| Character | A toy-like human | A chubby cat with feline expressions and habits |
| Flying | Jumps with the board; the account icon shows a hang glider | A steerable paraglider with a cat-eared canopy |
| Goal | Not visible in the ad | Missions with a clear goal and recipient |
| World | Rainforest | Stylized nature of the Indonesian archipelago |

---

## 3. Target players

| Segment | Need | Effect on the design |
|---|---|---|
| **People looking to relax** (main, 18–35) | Unwinding for 3–10 minutes | No punishment, no time limit, no energy |
| **Cat lovers** (main) | A cute character to collect and share | Costumes, cat habits, photo moments |
| **Mastery seekers** (secondary) | A reason to repeat | Optional targets, secret routes, combo chains |

**Play situation:** one hand, often muted, unstable signal. So the game must be playable offline, and all important feedback must be readable without audio.

---

## 4. Goals and limits

### Goals

- New players are gliding within 5 seconds of the game opening, without passing a menu.
- Players understand the controls without reading a tutorial paragraph.
- Players want one more mission because it feels good, not from fear of missing a reward.

### Non-goals for version 1.0

Multiplayer, combat or enemies, a limitless open world, real-time leaderboards, paid gacha or loot boxes, an energy system, and a level editor.

---

## 5. Game flow

```
SECONDS    Hold (dive) → Release (swing up) → Turn → Smooth landing
              ↑______________________________________________|

MISSION    Receive a parcel → Glide freely along the path → Reach the goal → Funny reaction → Reward
(1.5–2.5 minutes)

SESSION    2–4 missions → Upgrade gear or buy a costume → Unlock a mission or a new world
(5–10 minutes)
```

---

## 6. Controls

One rule holds on water and in the air, so players learn only once:

> **Hold = down and fast. Release = up and floating. Slide = turn.**

| Input | On water (surfing) | In the air (paraglider) |
|---|---|---|
| **Hold** | Presses the board, faster down the waves | Dives, speed rises |
| **Release** | Jumps when right at the crest of a wave | Swings up, then floats slowly |
| **Slide left/right** | The board carves | The paraglider turns and leans |
| **No touch** | Keeps gliding with the current | Keeps floating steadily |

**Paraglider rules**

- Inflates automatically when the estimated air time is over 1.2 seconds. Small hops do not open it.
- Inflates in 0.35 seconds with a "fwoomp" sound, then folds automatically on touching water.
- There is no special paraglider button.

**Acceptance criteria**

- The visual response appears at most 2 frames after input at 60 fps.
- Slides are relative, so the thumb may start anywhere.
- Jump input is tolerated ±0.15 seconds from the crest of a wave.

---

## 7. Motion model

This is an arcade model, not a simulation. All numbers are **starting points for tuning**, stored as data so they can change without touching code.

### 7.1 Paraglider

| Parameter | Starting value |
|---|---|
| Normal floating speed | 14 m/s |
| Sink rate while floating | 1.2 m/s (about 11.7 m forward per 1 m down) |
| Maximum dive speed | 32 m/s |
| Maximum dive angle | 35° |
| Game gravity (`g`) | 14 m/s² |
| Upswing efficiency (`η`) | 0.7 |
| Maximum turn rate | 55°/s |
| Updraft push | +4 m/s vertical |

**The upswing** turns speed into height:

```
gain     = η × (v_start² − v_float²) / (2 × g)
example  = 0.7 × (30² − 14²) / 28 ≈ 17.6 m
```

Without energy loss, a dive from 14 to 30 m/s takes about 25.1 m. So one dive-and-swing cycle loses about 7.5 m. Skilled players can fly far, but still need updrafts, waves or waterfalls to gain height. This is what makes routes interesting.

### 7.2 Surfing

| Parameter | Starting value |
|---|---|
| Cruise speed with the current | 12 m/s |
| Maximum speed on water | 28 m/s |
| Minimum speed | 5 m/s (never stops before the goal) |

### 7.3 Landing

| Angle of approach | Result | Speed left |
|---|---|---|
| < 20° | **Smooth**: a long thin foam trail, a harmonious note, combo +1 | 95% |
| 20–45° | **Fair**: a medium splash | 80% |
| > 45° | **Splash**: a big splash, Moci gets soaked and shakes its fur | 50% |

"Splash" must be **funny**, not feel like failure. Moci stays on the board and control returns to the player within 0.6 seconds.

### 7.4 Camera

- Follow distance 7 m and field of view 60°, widening smoothly to 75° at top speed.
- The camera leans at most 8° in turns. The "Reduce motion" option turns off leaning and widening.
- The camera pulls back for 0.8 seconds when a giant landmark first appears, without taking control from the player.
- Moci is always in the middle third of the screen and not covered by the thumb.

---

## 8. Free path and missions

### 8.1 How the path works

The path is a **wide corridor** around the centre line of a river or valley, not a rail.

| Element | Rule |
|---|---|
| Corridor width | 40 m on narrow rivers, up to 120 m on lakes and in the sky |
| Branches | At least 1 per mission. All branches meet again and reach the goal |
| Kinds of branches | Water route (steady), sky route (needs skill), secret route (holds collectibles) |
| Corridor edge | A side wind gently turns the player. No invisible wall that stops motion |
| Stuck | When the player barely advances for 3 seconds, a wave pushes them back onto the path |

**Guidance, from the most subtle:**

1. Natural composition: the goal's landmark, light and direction of the current.
2. A trail of floating goldfish forming a line that is pleasant to follow.
3. After 4 seconds of moving away from the goal, fireflies fly in the right direction.
4. After 8 seconds, a small direction marker appears at the edge of the screen.

### 8.2 Mission types

| Mission | Goal | Peak moment | Priority |
|---|---|---|---|
| **Deliver a Parcel** | Bring a parcel to the recipient at the end of the path | The recipient's reaction when opening it | P0 |
| **Spot Landing** | Fly, then land on a lotus target | Ripples form a perfect circle | P0 |
| **Fetch the Kittens** | Find 3 kittens and bring them home | They line up on the board and lean along | P0 |
| **Follow the Guide** | Fly close to a bird, wind dragon or manta ray | Flying side by side, the music swells | P1 |
| **Nature Photo** | Pass close to a landmark, the photo is taken automatically | A photo album that can be shared | P1 |

### 8.3 Structure of a mission

The path is 1.6–2.7 km long. At an average speed of 18 m/s, that takes 90–150 seconds. The first mission is deliberately shorter, about 60 seconds.

| Phase | Share | Contents |
|---|---|---|
| Departure | 10% | The recipient and goal are shown, gliding starts at once |
| Flow | 30% | Small waves and wide bends to build a rhythm |
| Flight | 35% | A big jump, the paraglider inflates, a giant landmark |
| Peak | 15% | The longest dive or a narrow gap |
| Calm | 10% | Flat water, the music thins out, arrival |

### 8.4 Scoring

Every mission gives up to 3 **paw prints**:

1. Reaching the goal. Always earned, because a mission cannot fail.
2. Completing the optional challenge, for example "5 smooth landings".
3. Finding the collectible on the secret route.

The next world opens with 15 of 30 paw prints. A player who only reaches the goals gets 10, so they need 5 more from whichever challenges they like.

---

## 9. Character: Moci

### Concept

A chubby orange-and-white cat, about 2.5 heads tall, carrying a small courier bag. It is brave in the air, but **does not like getting wet**. That contrast is the source of its humour.

### Adorable from behind

The camera almost always sees Moci's back, so its charm must not depend on the face.

| Part | Behaviour |
|---|---|
| **Ears** | Fold back at speed, stand up when a kitten or secret is near |
| **Tail** | Acts as a rudder: against the turn, puffs up when startled |
| **Bottom** | Wiggles before a big jump, like a cat about to pounce |
| **Cheeks and fur** | Flutter in the wind while diving |
| **Paws** | Pink pads show while hanging from the paraglider |
| **Looking back** | Glances at the camera every 15–25 seconds when things are calm |

### P0 animation list

Neutral glide, turn left/right, press the board, wind-up, jump, open the paraglider, hang, dive, swing up, smooth landing, splash landing, shake fur, look back, hand over a parcel, celebrate, and *loaf* (sitting like a bread loaf on calm water).

### Paraglider

The canopy's silhouette has **two cat ears**. This shape becomes the game's signature: used in the app icon, logo and ads, and easy to recognize at small sizes.

### Customization

Fur pattern, board, paraglider canopy, hat and foam trail. All of it changes only the look, not the abilities.

---

## 10. Satisfaction specification

This section matters as much as the mechanics. Every event must have complete feedback before it counts as finished.

| Event | Visual | Sound | Vibration |
|---|---|---|---|
| Gliding fast | Foam stretches, water lines, spray beside the board | The rush of water rises with speed | None |
| Takeoff | A curtain of water breaks into droplets | The water fades, wind remains | Light |
| Paraglider inflates | The canopy bounces once, dust of light | A soft "fwoomp" | Medium |
| Dive | Wind lines, fur pulled back | The wind rises, the music is muffled | Rises slowly |
| Upswing | A spiral trail from the canopy tips | The music returns in full | Light |
| Picking up a fish | The fish spins into the bag | One step up the scale per fish | Very light |
| Smooth landing | Two symmetrical foam wings, long ripples | A harmonious chord | Soft, drawn out |
| Splash | A big crown of water, drops on the lens | "Splash" and "mrrp!" | One firm tap |
| Reaching the goal | Slow motion for 0.5 seconds, petals flying | A closing melody | A two-tap pattern |

**Audio rules**

- Fish notes use a pentatonic scale so any order sounds harmonious.
- Layered music: base, rhythm, melody. Layers are added with speed and combo.
- The timbre blends kalimba, bamboo flute and wooden bars with a calm lo-fi tone.

**Combo rules:** smooth landings, consecutive fish and passing close to objects add to the chain. A combo enriches music and effects and gives a fish bonus of at most 50%. A splash halves the chain, it does not erase it.

---

## 11. Worlds and content

| World | Mood | Typical elements | Giant landmark | Release |
|---|---|---|---|---|
| **1. Morning River** | Misty rainforest, morning light | Mangrove roots, small rapids, hornbills | An ancient hollow tree | 1.0 |
| **2. Cloud Lake** | Karst cliffs above a sea of clouds | Updrafts, caves, waterfalls into the sky | An upside-down waterfall | 1.0 |
| **3. Sunset Bay** | Golden sea, long waves | Pinisi ships, dolphins, a lighthouse | A leaping whale | 1.0 |
| **4. Terraced Fields** | Green terraces, kites | Gliding between water plots | A dragon kite | After release |
| **5. Sea of Stars** | Night, glowing plankton | A trail that lights up when touched | A sky jellyfish | After release |

**Contents of version 1.0:** 3 worlds × 10 missions = **30 missions**. One world uses about 12 terrain chunks that are rearranged, with at least one unique part per mission.

### Visual direction

- **Stylized 3D**, not photorealistic: rounded shapes, painted textures, soft light.
- Fog gives depth and hides the limit of the view distance.
- The world uses muted, natural colours. Moci and interactive objects use warm ones, so the eye always finds the cat.
- No text inside the game world.

---

## 12. Progress and economy

There is only **one currency**: fish.

### Gear upgrades

| Gear | Effect from level 0 to 10 |
|---|---|
| Board | Cruise speed +15% |
| Canopy | Sink rate 1.2 to 0.9 m/s |
| Upswing | Efficiency 0.70 up to 0.80 |
| Magnet | Fish pickup range 2 to 5 m |

- Cost of level n: `50 × 1.25^(n−1)` fish. One piece of gear up to level 10 is about 1,660 fish, all four about 6,650.
- Average income per mission: 120 (world 1), 160 (world 2), 200 (world 3). Finishing 30 missions once gives about 4,800 fish, or 72% of all upgrades.
- **Every mission must be possible without any upgrade.** Upgrades make flying nicer, they are not a condition for progress.

### Reasons to come back

- **Daily Letter (P1):** one mission with a unique rule per day. Missing it erases nothing.
- **Kitten Album (P0):** every kitten has a name and habits, and lives on the pier afterwards.
- **Free Glide (P1):** explore finished worlds without a mission and without a HUD.

---

## 13. Monetization

The principle: ads never break the flow. An interruption damages the only thing this game sells.

| Source | Rule | Priority |
|---|---|---|
| **Rewarded ads** | The player's choice: double the fish after a mission, or try a costume for one mission. At most 6 per day | P0 |
| **Costume packs** | Fixed price, contents visible before buying | P0 |
| **Support Moci** (one-time purchase) | Removes all interstitial ads, the double bonus is always active, one costume set | P0 |
| **Interstitial ads** | Only A/B tested during the soft launch: after mission 6, at most 1 per 3 missions, never in the middle of a mission | P1 |

Starting prices to test: Support Moci Rp49,000, costume packs Rp19,000–Rp39,000.

**Forbidden:** paid loot boxes, fake countdowns, disguised close buttons, and ads in the first session.

---

## 14. Screen flow and UX

```
First open:    Logo (≤ 2 s) → gliding at once (mission 1) → Results → Pier
Later opens:   Pier → Mission map → Mission → Results → Next mission / Pier
```

| Screen | Contents |
|---|---|
| **Pier** (home) | Moci relaxing with the kittens. One main button: "Glide" |
| **Map** | The river from above, missions as stops, paw prints earned |
| **In a mission** | Fish count, a small goal at the top, pause button. The HUD fades after 3 seconds without a change |
| **Results** | The recipient's reaction, paw prints, fish, "Next mission". Can be skipped after 1 second |
| **Wardrobe** | Costume preview from front and back |
| **Settings** | Sound, music, vibration, reduce motion, sensitivity, language, privacy |

### The first 60 seconds

| Time | What happens | What is learned |
|---|---|---|
| 0–5 s | Moci is already gliding, fish lined up to one side | Slide to turn |
| 5–15 s | A slope of waves, an icon of a thumb holding | Hold to go fast |
| 15–20 s | The crest of a wave, an icon of a thumb lifting | Release to jump |
| 20–45 s | A waterfall, the paraglider inflates, the world opens wide | Hold and release in the air |
| 45–60 s | Calm water, landing, the parcel is received | The goal of the game |

A hint appears only when the player has not made the move within 2 seconds.

### Accessibility

- Options for "Reduce motion", turn sensitivity and vibration off.
- A "tap to lock" option instead of holding a finger.
- Information is never told apart by colour alone.
- Minimum touch area 48 × 48 dp, minimum text contrast 4.5:1.
- Languages at release: Indonesian and English.

---

## 15. Functional requirements

**P0** required for release 1.0, **P1** wanted, **P2** after release.

| ID | Requirement | Priority | Acceptance criteria |
|---|---|---|---|
| F-01 | Surfing and paragliding motion | P0 | Going from water to air and back without a pause or a jump in position |
| F-02 | One-thumb control | P0 | 8 of 10 new testers turn, dive and swing up without spoken help |
| F-03 | Free path corridor | P0 | Players cannot be stuck for more than 3 seconds anywhere |
| F-04 | Path branches | P0 | All branches in 30 missions reach the goal |
| F-05 | Layered guidance | P0 | 9 of 10 testers reach the goal without asking the way |
| F-06 | Three P0 mission types | P0 | New missions are made from data, without changing code |
| F-07 | Moci's animations and reactions | P0 | All P0 animations installed and blending smoothly |
| F-08 | Visual, sound and vibration feedback | P0 | Every row of the table in section 10 is met |
| F-09 | Local save | P0 | Progress is not lost when the app is force-closed mid-mission |
| F-10 | Offline play | P0 | All missions are playable in airplane mode |
| F-11 | Upgrades and costumes | P0 | A purchase with fish is recorded exactly once |
| F-12 | Rewarded ads and purchases | P0 | Rewards arrive, and purchases can be restored on a new device |
| F-13 | Analytics and crash reports | P0 | The events of section 17 are sent, including the offline queue |
| F-14 | Privacy consent | P0 | No tracking before the player chooses |
| F-15 | Kitten Album and Pier | P0 | Kittens found appear on the pier and remain after the game is reopened |
| F-16 | Accessibility and two languages | P0 | All options of section 14 work, no text is cut off on a 360 dp screen |
| F-17 | Daily Letter | P1 | Changes with the local date and works offline |
| F-18 | Free Glide | P1 | Can be left at any time without losing fish |
| F-19 | Photo mode and sharing | P1 | Portrait picture saved without the HUD |
| F-20 | Cloud save | P1 | Conflicts are resolved without deleting the highest progress |
| F-21 | Follow the Guide and Nature Photo missions | P1 | Use the same mission data format as F-06 |
| F-22 | Worlds 4 and 5 | P2 | Downloaded separately from the initial package |

---

## 16. Technical requirements

### Recommendation: Unity 6 LTS with URP

The reasons: 3D and water shader performance on mid-range phones, haptic vibration, and mature ad and purchase SDKs. The prototype is also made in Unity so the motion tuning carries straight over.

The alternative is Three.js with Capacitor. Choose it if the game must be playable from a web link, at the risk of lower performance on cheap Android phones.

### Main components

| Component | Responsibility |
|---|---|
| `GlideController` | Motion states: `Surf`, `Launch`, `Glide`, `Dive`, `Swoop`, `Land` |
| `RouteSystem` | Spline, corridor width, branches, returning wind |
| `ChunkStreamer` | Loads terrain chunks ahead and releases those behind |
| `MissionRunner` | Reads mission data, checks goals, computes rewards |
| `FeedbackBus` | Receives events, then triggers visuals, sound, vibration and camera |
| `CatAnimator` | Base animation plus procedural motion of ears, tail and fur |
| `SaveService` | Versioned local save with atomic writes |

Sample mission data:

```json
{
  "id": "w1_m03",
  "type": "delivery",
  "world": "morning_river",
  "chunks": ["start_a", "bend_wide", "falls_big", "ancient_tree", "calm_end"],
  "recipient": "old_otter",
  "optionalGoal": { "type": "smooth_landing", "count": 5 },
  "secretId": "kitten_oyen",
  "baseReward": 120
}
```

### Performance budget

Low reference device: Android with 4 GB RAM and a GPU comparable to Adreno 610.

| Metric | Target |
|---|---|
| Frame rate | 60 fps on mid-range, at least a steady 30 fps on the low reference device |
| Draw calls | ≤ 150 |
| Triangles on screen | ≤ 200 thousand (Moci ≤ 12 thousand) |
| Memory | ≤ 900 MB |
| Initial download size | ≤ 150 MB |
| Time until playable | ≤ 5 seconds on mid-range |
| Crash-free sessions | ≥ 99.5% |
| Temperature | Does not fall below 30 fps after 20 minutes of play |

### Compliance

| Obligation | Rule |
|---|---|
| **Google Play target API** | New apps and updates must target Android 16 (API 36), in force since 31 August 2026 [[1]](#sources) |
| **16 KB memory pages** | Required for apps targeting Android 15 and up. From 1 February 2027, updates without support cannot be released [[2]](#sources). Check every ad SDK and native plugin too |
| **Ad tracking on iOS** | Ask for App Tracking Transparency permission before tracking. The game works normally when refused |
| **Personal data** | No accounts in 1.0, minimum data, deletion requests available |
| **Children and age rating** | Fill in the rating questionnaire in every store. Indonesian rules (personal data law, child protection rule, IGRS rating) and the rules on children in target countries **have not been verified for this PRD** and need a legal expert before the soft launch |

---

## 17. Success metrics

**Main metric:** missions finished per active player per day. It rises only when players enjoy the motion and want to go on.

| Metric | Minimum to continue | Target | Market reference 2026 |
|---|---|---|---|
| D1 retention | 25% | ≥ 30% | Median about 22% [[4]](#sources), top quartile slightly above 30% [[3]](#sources) |
| D7 retention | 5% | ≥ 7% | Median slightly below 4%, top quartile 6–7% [[3]](#sources) |
| D30 retention | 1% | ≥ 1.8% | Median 0.69–0.79%, top quartile 1.6–1.8% [[3]](#sources) |
| Average session length | 4 minutes | ≥ 5 minutes | Top quartile about 5.2 minutes [[3]](#sources) |
| Play time per day | 12 minutes | ≥ 22 minutes | Top quartile 22–24 minutes [[3]](#sources) |
| First mission finished | 85% | ≥ 92% | Internal target |
| Missions repeated voluntarily | 10% | ≥ 20% | Internal target |
| Players watching a rewarded ad per day | 20% | ≥ 35% | Internal target |

The market references cover **all mobile game genres**, because numbers specific to gliding games were not found. The global average acquisition cost is reported at US$0.56 per install, up 30% in a year [[5]](#sources). Test acquisition cost from Stage 2 with real gameplay videos before making 30 missions.

### P0 analytics events

| Event | Main properties |
|---|---|
| `tutorial_step` | step, time, whether a hint appeared |
| `mission_start` | mission id, attempt number, gear levels |
| `mission_complete` | duration, paw prints, branch chosen, share of time in the air |
| `mission_quit` | position on the path (%), last recorded reason |
| `landing` | landing type, speed (summarized per mission) |
| `guide_shown` | mission id, guidance level, position |
| `upgrade_buy`, `cosmetic_equip` | item, level, price |
| `ad_reward`, `iap_purchase` | placement, product, result |
| `performance_sample` | average fps, device model, mission id |

`mission_quit` and `guide_shown` are mapped to path positions to find boring or confusing parts.

---

## 18. Open decisions

| # | Question | Recommendation | Needed before |
|---|---|---|---|
| 1 | Unity or web (Three.js)? | Unity 6 LTS | Stage 1 |
| 2 | Who does the work, and how many people? | Decide first; a dated schedule can only be made after this | Stage 1 |
| 3 | Are children under 13 part of the target? | No, but prepare a child-friendly flow because the visuals appeal to them | Stage 2 |
| 4 | Final name of game and character? | "Sluncur" and "Moci" as working names; check trademarks and store availability | Stage 3 |
| 5 | Assets self-made, bought or commissioned? | Moci and the paraglider are commissioned; the environment may use adapted licensed assets | Stage 2 |

---

## 19. Development stages

The next stage starts only when the pass condition is met.

| Stage | Contents | Pass condition |
|---|---|---|
| **1. Feel test** | Grey-box terrain, a capsule with ears, water and air motion, camera | 7 of 10 testers ask to play again without being offered |
| **2. Vertical slice** | World 1 with 3 missions, final Moci, water, sound and vibration | F-01 to F-05 pass, a steady 30 fps on the low reference device |
| **3. Alpha** | Complete world 1 (10 missions), economy, pier, save | Players finish world 1 without blocking bugs |
| **4. Beta** | 30 missions, monetization, analytics, two languages | All P0 pass, crash-free ≥ 99.5% |
| **5. Soft launch** | Limited release, A/B tests, tuning | The metrics of section 17 are reached |
| **6. Global release** | Full launch, then worlds 4 and 5 | – |

**If Stage 1 fails,** repeat the motion tuning or stop the project. Graphics and content will not save motion that does not feel good.

### Order of cuts

When time or money runs short, cut from the top: interstitial ads, Daily Letter, cloud save, photo mode, world 3, then the upgrade tree. **Do not cut** the feel of motion, the feedback of section 10, or Moci's animations.

---

## 20. Risks

| Risk | Impact | Mitigation |
|---|---|---|
| The motion feels ordinary | Fatal | Stage 1 exists to test feel before making assets |
| The free path makes players get lost | High | Layered guidance, a heat map of `guide_shown` |
| Without game over it feels bland | High | Optional challenges, secret routes, combos; watched through the mission repeat rate |
| Water and fog are heavy on cheap phones | High | Test on the reference device from Stage 2, offer three quality levels |
| Nausea from camera motion | Medium | 8° lean limit, "Reduce motion" option |
| Content runs out too fast | Medium | Modular terrain chunks, Daily Letter, Free Glide |
| Too similar to the reference game | Medium | The original identity of section 2, an asset review before release |
| Ads that do not match the game | Medium | All ad material is recorded from real gameplay |

---

## Sources

Accessed 25 December 2026.

1. [Android Developers: Google Play target API requirements](https://developer.android.com/google/play/requirements/target-sdk)
2. [Android Developers: 16 KB page size support](https://developer.android.com/guide/practices/page-sizes)
3. [GameDev Reports: summary of the GameAnalytics 2026 benchmark](https://gamedevreports.substack.com/p/gameanalytics-mobile-and-pc-game) (16,262 mobile games)
4. [Game Growth Advisor: mobile game KPI benchmarks 2026](https://gamegrowthadvisor.com/blog/2026-03-17-mobile-game-kpis-benchmarks-2026/)
5. [GameDev Reports: summary of Adjust Gaming App Insights 2026](https://gamedevreports.substack.com/p/adjust-gaming-app-insights-report)
6. [App Store: Surf Evolution](https://apps.apple.com/ca/app/surf-evolution/id6759137551)
7. [AppSpy: Time Surfer review](https://www.appspy.com/review/6631/time-surfer)

Sources 3, 4 and 5 are third-party summaries, not the original reports. Numbers without a source in this document are design proposals that need testing.
