# Custard Dash: game design

All values are starting values. They go in the `Tuning` asset, and we change them after playing.

## Measures

- 1 Unity unit = 1 metre. The custard surface is y = 0 and the bowl bottom is y = -4.
- The chicken is about 2 m tall. Her hit area is a circle of radius 0.6 m around her centre.
- Her centre is at y = 0.9 on top and y = -3.2 at the deepest point.

## Levels

A button under PLAY changes the level: **Easy** (green, the start for new players), **Medium** (orange) and **Hard** (purple). Medium is every number in this file as it is. The Daily Bowl is always Medium, so everyone plays the same bowl. Each level keeps its own best score and best distance (the best flag in the custard); the home screen shows the best of the level chosen. The Daily Bowl counts for Medium, and a best from before levels became the Medium best. The robot checks every course with the level's own numbers, so every level can always be finished.

| | Easy | Medium | Hard |
| --- | --- | --- | --- |
| Speed | 5.5 to 8.5 m/s | 7 to 12 m/s | 8 to 14 m/s |
| Sink / rise (top to bottom) | 1.6 s / 1.3 s | 1.2 s / 1.5 s | 1.2 s / 1.5 s |
| Air (cold custard) | 4.5 s (6 s) | 3 s (4.5 s) | 2.6 s (4 s) |
| Stuck | 0.5 s | 0.7 s | 0.7 s |
| Spoon per stuck / backs off after | 1.5 m / 3 s | 2.5 m / 5 s | 3 m / 5 s |
| Space between obstacles | 3.8 s to 3.0 s | 2.4 s to 1.8 s | 2.1 s to 1.6 s |
| Ladle and raisins / fish / whisk from | 150 / 450 / 650 m | 100 / 200 / 300 m | 60 / 150 / 220 m |
| Hit areas | a little smaller | as listed | as listed |
| Flaps, bubbles, gold bar | 4 flaps, 8 in 10 gaps, full at 30 | 3, 6 in 10, 40 | 3, 6 in 10, 50 |

## Movement

She runs right by herself. Speed is 7 m/s at the start and rises evenly to 12 m/s at 1,000 m.

| Where she is | Finger | What happens | Value |
| --- | --- | --- | --- |
| On top | Touch down | Stomp at once. The custard goes hard and she stays up | 0.6 s per stomp |
| On top | No touch | After the last stomp ends, she sinks | 1.2 s from top to bottom |
| Under | Hold | She swims up | 1.5 s from bottom to top |
| Under | Tap | The custard hardens around her. She is stuck: no sinking, no rising | 0.7 s |

Details that make it feel fair:

- While she is under, a touch shorter than 0.15 s is a tap. At 0.15 s it becomes a hold and she starts to rise.
- Within 0.3 m of the surface, a tap counts as a stomp, not as stuck.
- If she reaches the top while the finger is still down, she pops out with a small hop of 0.35 s. She then needs a new tap or she sinks.
- A touch during "stuck" is ignored. It must not make her stuck again.
- The hard custard plate shows under every stomp and melts away in 0.6 s.

## Air

- She has 3 s of air. It goes down while her centre is below the surface and fills at once when she comes up.
- In cold custard she has 4.5 s, because she moves slowly there.
- Show air as three bubbles beside her. The last one blinks and there is a heartbeat sound under 1 s.
- An air bar over her head while she is under: blue above half, orange below half, red and blinking in the last second.

## The spoon

- A giant spoon follows 8 m behind her.
- Each time she is stuck it moves 2.5 m closer.
- Five seconds without being stuck moves it 1 m back, up to 8 m.
- At 0 m it scoops her up and the run ends.

## How a run ends

No air, hitting an obstacle, or the spoon. Then: a short funny moment (under 0.7 s), the score, and one tap to restart. From losing to running again must take under 1 second if the player taps fast.

## Obstacles

| Obstacle | Hit area | Safe place for her centre |
| --- | --- | --- |
| Biscuit wall | 1.6 m wide, from above the screen down to y = -1.6 | Below -2.2 |
| Strawberry | Circle, radius 0.9 m at y = -1.2 | On top, or deep |
| Ladle | 2.0 m wide, from above the screen down to y = 0.3 | Below -0.3 |
| Raisins | 3.0 m wide, on the bottom, up to y = -2.9 | Above -2.3 |
| Whisk | Circle, radius 0.5 m, moves up and down from y = 1 to y = -3 in 4 s | Wherever the whisk is not |
| Gummy fish | Circle, radius 0.55 m. Leaps from y = -3.1 up to y = 1.9 and back in 1.3 s, then hides under the bowl for 1.3 s | On top while it is down or hidden, or just under the custard while it leaps |

## Making a course

| Distance | Custard | Sink speed | Rise speed | Obstacles |
| --- | --- | --- | --- | --- |
| 0 to 100 m | Warm | Normal | Normal | Biscuit, strawberry |
| 100 to 200 m | Warm | Normal | Normal | Add ladle and raisins |
| 200 to 300 m | Hot | 1.4 times | Normal | Add gummy fish |
| 300 to 400 m | Hot | 1.4 times | Normal | Add whisk |
| 400 to 600 m | Cold | 0.7 times | 0.7 times | All |
| After 600 m | Hot or cold, changing every 40 m | As above | As above | All |

The first obstacle is at 30 m. Spacing, measured in seconds of running from the end of one obstacle to the start of the next:

- 2.4 s at the start, shrinking evenly to 1.8 s at 600 m, then it stays there.
- At least 3.4 s between two obstacles that both force her under (biscuit or ladle). Otherwise she cannot breathe.
- At least 2.2 s before and after a whisk or a gummy fish.
- In cold custard, divide every gap by 0.7.
- Never put a biscuit wall and raisins in the same place. There is no room between them.

These gaps were checked in a small simulation outside Unity: 1,000 random courses of 1,000 m, with 0.1 m and 0.1 s to spare, could all be finished. An earlier version, without the last spacing rules and with a bigger, faster whisk, failed on 712 of 1,000. Build the same check into Unity as a test robot, because the real game can differ.

Every course is also checked by the robot while it is made, one obstacle at a time. If the robot cannot pass a new obstacle (or would not have the air to swim up after it), that obstacle is chosen again from the same seed, with a little more space; after 8 tries the game leaves 3 s of empty custard. So the same seed still gives the same course on every phone, and no course can be impossible. Each character's course is checked by a robot playing that character; the Daily Bowl always uses the chicken. (Built version: about 10% of obstacles are chosen again; no empty stretches in 1,000 test courses.)

Cherries always mark one safe path. A new player who follows the cherries must survive.

## Score

| Move | Points |
| --- | --- |
| Each metre | 1 |
| Cherry | 5 |
| Near miss (passing within 0.4 m) | 10 |
| Touching the bottom and coming back up | 25 |
| Coming up with under 0.5 s of air | 50 |

Near misses in a row make a combo: the second is worth x2, the third x3, up to x5. Passing an obstacle without a near miss ends the combo. Obstacles smashed by the sumo or passed with the shield do not count either way.

## Power-ups

One power-up comes every 6 to 10 obstacles, after 60 m. It sits 1.75 m in front of an obstacle, on the robot's safe path (the same path the cherries mark). Power-ups use their own random numbers from the seed, so they never change which obstacles come.

| Power-up | What it does |
| --- | --- |
| Shield | A bubble around her. The next hit pops it instead of ending the run. Then 0.5 s where nothing can hit her. Air and the spoon still count. |
| Air bottle | Air stays full for 4 s. |
| Magnet | For 6 s she picks up cherries up to 3.5 m away. |

## Golden Rush

- A gold bar on the screen fills up: +1 for each cherry, +3 for each near miss, +10 for a golden cherry. It is full at 40.
- When it is full, the Golden Rush starts at once and lasts 5 s. She shines gold and looks a little bigger.
  - Anything she touches is smashed (+20 points each). Smashed things do not count for the combo.
  - Air stays full. The spoon goes back to 8 m.
- The bar does not fill during the rush. After it, 0.75 s where nothing can hit her, so she is never caught by surprise. She blinks during that time.
- The music plays a little faster during the rush.

## Cherry Wave

- At 150 m, then every 250 m (400, 650, 900 ...), right after the next obstacle, comes a stretch with no obstacles.
- Cherries mark a wave: she sinks, swims up, pops out, three times. The middle dip goes deeper, and at its bottom is a golden cherry: 50 points and worth 10 cherries.
- The robot plays every wave while the course is made, so it can always be followed. If cold custard is coming, the dips are made shallower, because she is slower there and could run out of air.
- A banner, "Cherry Wave!", shows 12 m before it starts.
- Waves use no random numbers: the obstacles after a wave are the same as without it, only later.

## Jelly Bounce

- At 70 m, then every 250 m (320, 570, 820 ...), right after the next obstacle, a wobbly pink jelly sits on the custard (2.2 m wide). It comes 1.2 s after she is back on top, so there is time to get up for it.
- If she runs onto it while she is on top, it throws her into the sky at 8 m/s (+15 points). If she is under the custard, she passes below it and nothing happens.
- In the sky gravity is 20 m/s/s. Each new tap is a **flap**: she goes up at 6.5 m/s again. She has 3 flaps (shown as dots over her head). Her centre never goes above 3.1 m.
- Cherries mark the plain arc. More cherries sit higher up, and a golden cherry sits at the top: only a player who flaps reaches them.
- Air stays full in the sky. Landing hardens the custard like a stomp, so she then plays as normal.
- No obstacles come until the longest possible flight is over (every flap used at the top), plus 0.5 s. The robot checks the course as if she never bounced, so every course can still be finished.
- The first bounce in a run shows "Tap to flap!".

## C-U-S-T-A-R-D

- Gold letter badges sit on the safe path: one in front of every second obstacle (after 40 m), and one at the top of every jelly bounce. About 11 in 1,000 m.
- A badge always shows the next letter she needs, so the letters come in order and a missed badge only costs time. The word shows under the gold bar: grey letters turn gold.
- Each letter: 10 points. The seventh spells the word: "C-U-S-T-A-R-D!", 200 points, 25 cherries and a Golden Rush. Then a new word starts.
- A player who takes every badge spells it at about 430 m.

## Air bubbles

- In long gaps between obstacles (at least 9 m of plain custard, after 40 m), 6 in 10 gaps get a big air bubble deep down, at y = -2.3. They come from their own random numbers, so they never change which obstacles come.
- Touching one gives 1.5 s of air back (never more than full), 15 points and 2 on the gold bar.
- It is a choice: diving for it uses time, and the next obstacle may need her on top. Cherries never lead to bubbles, so following the cherries stays safe.

## Bowls

The rules never change, but the look does: every 1,000 m the bowl changes from custard to chocolate pudding, then strawberry jelly, then back to custard. Each has its own warm, hot and cold colours. Hard custard stays pale and cracked in every bowl.

## Reasons to play again

- **Best flag:** a flag stands where her longest run ended. Passing it shows "Farther than ever!"
- **Missions:** three goals at a time, each for one run (for example "Run 150 m", "Grab 15 cherries", "Get 2 near misses", "Fill the Golden Rush", "Bounce on a jelly", "Pop 2 air bubbles", "Grab 3 letters"). A finished mission gives 25 to 75 cherries and is replaced by the next one. They get slowly harder. There are no timers.
- **Sticker book:** 16 stickers, each earned once by doing something in one run. Each new sticker gives 20 cherries. Nothing is random: the same deed always gives the same sticker, so it is not a loot box. The book shows the missing stickers as dark shapes with their goal.

  | Sticker | Goal |
  | --- | --- |
  | Chicken, strawberry, flag | Run 100 m, 300 m, 600 m |
  | Chocolate bowl, jelly bowl | Reach 1,000 m, 2,000 m |
  | Cherry | Grab 40 cherries in one run |
  | Golden cherry | Grab a golden cherry |
  | Star | Fill the Golden Rush |
  | Biscuit | Smash 5 things in one run |
  | Whisk | Make a x3 combo |
  | Raisins | Touch the bottom 5 times in one run |
  | Shield | Get saved by the shield |
  | Air bottle | Pick up 3 power-ups in one run |
  | Bubble | Come up with almost no air |
  | Ladle, spoon | Score 1,000, 2,500 in one run |

- **Chef level:** every point of score fills the chef level bar. Level 1 needs 400 points, and each level needs 200 more than the last. Each new level gives 30 cherries, then 5 more per level, up to 80.
- **Game over** shows finished missions, new stickers, the level bar filling, and either how close she came to her best run or how far she got on the next mission.
- No daily streaks or other timers: nothing punishes a child for not playing.

## Daily Bowl

- One course for everyone each day. The seed is the date in UTC, as YYYYMMDD.
- Always played with the chicken, so it is fair. Try as many times as you like. The best score of the day counts.
- After the run, make a small score picture the player can share with the phone's own share menu.
- Nothing is sent to a server.

## Characters

| Character | Difference | Cherries |
| --- | --- | --- |
| Chicken | Normal | Free |
| Duck | 4 s of air, sinks 20% slower | 200 |
| Grandma | Rises 25% faster, stuck for 1.0 s | 400 |
| Sumo wrestler | Sinks 30% faster, breaks thin biscuits | 600 |
| Astronaut | 5 s of air, sinks 40% slower ("floats") | 800 |

A thin biscuit is a biscuit wall with a visible crack (25% of biscuits after 100 m). Other characters must treat it as a normal wall. A normal run gives about 20 cherries.

## Sound and touch

- Stomp: a deep, short "thup", slightly different each time. Sink: a soft gulp. Stuck: a dry crack.
- Music becomes quiet and muffled while she is under.
- Cherry chime: cherries taken less than 0.7 s apart climb a major scale, so a line of cherries plays a little tune.
- Short buzz on each stomp, long buzz when stuck. Both can be turned off.

## Money (step 11)

- Reward ad: one second chance per run, or double cherries after a run. The player always chooses.
- Golden Boots, $3.99 once: every reward without watching ads.
- Character pack, $1.99 once: all characters now.
- An adult check comes before every purchase.
