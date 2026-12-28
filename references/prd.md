# Writing a PRD

The goal is one document that can be worked from directly. Write it in the user's language (normally Indonesian), with tables for numbers and sentences for reasons. Complete samples are in `examples/prd/`: `casual-gliding.md` for casual games, `driving-simulator.md` for simulators, `road-driving.md` for driving on roads, `timed-sessions-and-economy.md` for fixed-length sessions, random events and a 30-day economy, and `standard-features.md` for the list of features people expect (accounts, achievements, settings, sound, privacy). Remember that some numbers there have been overtaken by revisions; what counts is final-decisions.md.

## Reading references

1. Open every picture. Note for each: which moment it is, and **why** that moment is satisfying (speed visible in the foam, the grand scale of the world, a body leaning into the bend, a calm pause).
2. Work out where it comes from. Ad screenshots are often not the actual game; write that down as a note.
3. Make a table "what makes it satisfying" -> "its form in our game", then a table "deliberately different". Characters, names, logos and assets from the reference are not copied.
4. Search the web for similar games when it helps, and cite the sources.

## Outline

1. **Summary**: one core sentence, three pillars. Proposals that break a pillar are refused.
2. **References and what sets us apart**
3. **Target players** and play situations (one hand, often muted, poor signal, so it must work offline). If children are part of the audience, the rules on ads and children's data apply; decide here
4. **Goals and non-goals** of version 1.0
5. **Game flow**: the loops of seconds, levels and sessions. When the user states a play duration, write the rules that **guarantee** it (when to stop offering, a hard limit, the longest route) and prove it with a small simulation before building the game (motorbike-and-city.md)
6. **Controls**: one rule that holds everywhere, with acceptance criteria
7. **Motion model**: every parameter with a starting value, camera included. For risky choices and supplies along the way, write the expected value and the minimum count. Derive them from the feel you want (jump height, time to the peak, braking distance) using math.md, and write down the derived numbers too so impossible ones show up at once. For simulators, add a **physics pass test** table with number ranges like the one in vehicles.md
8. **Levels and missions**: types, structure, scoring
9. **Characters**: personality, list of animations, view from behind
10. **Satisfaction** (table below)
11. **World and visual direction**, with the technique plan (technique, where, engine feature, cost, tier, risk) from visual-techniques.md
12. **Progress and economy**
13. **Monetization**: rewarded ads the player chooses, costume packs whose contents are visible. No paid loot boxes, fake countdowns, disguised close buttons, or ads in the first session
14. **Screen flow**, the first 60 seconds, settings (graphics quality with Auto as default), accessibility
15. **Functional requirements**: P0 / P1 / P2, every row testable
16. **Technical requirements**: performance budget and store compliance (check the latest rules on the web, not from memory)
17. **When two rules meet**: a table of every possible meeting, each row becomes a test (rules-and-screens.md). Required as soon as more than three rules can be active at once
18. **Metrics**
19. **Final decisions**: filled from the user's revisions; this section wins over the others
20. **Open decisions**
21. **Phases, order of cuts, risks**

## The satisfaction table

Fill it in for every important event; an event is not finished until its row is complete.

| Event | Visual | Sound | Vibration |
|---|---|---|---|
| Going fast | foam stretches, wind lines, field of view widens | a rush that rises with speed | - |
| Takeoff | a curtain of water breaks into droplets | the water fades, wind remains | light |
| Boost / portal | field of view widens, a slight camera shake, light trails | a low thrust | medium |
| Coin | the coin flies to the player | one step up the scale per coin (pentatonic) | very light |
| Smooth landing | symmetrical foam wings, ripples | a harmonious chord | soft |
| Hard fall | a crown of water, drops on the lens | "splash" | firm |
| A hit | circling stars, a bump | a funny "bonk" | firm |
| Finish | slow motion, confetti or petals | a closing melody | two taps |

## Starting performance budget

60 fps on mid-range phones and at least a steady 30 fps on 4 GB RAM phones; download under 150 MB; playing within 5 seconds. Sluncur ended up using about 125-175 draw calls and 200-480 thousand triangles. Those numbers run at a smooth 60 fps on an emulator with a Mac GPU, but **have never been measured on a real phone**, so do not use them as proof of safety.
