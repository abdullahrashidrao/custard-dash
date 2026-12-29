# Claude Code prompts

Paste one prompt, let Claude Code finish it, and play the result on your phone. Go to the next one only when the "Done when" line is true.

## 1. Set up the project

Done when: The chicken shows on your own phone.

```text
Read CLAUDE.md and Docs/GAME_DESIGN.md first. We are building Custard Dash in Unity, one step at a time. This is step 1: set up the project.

1. Check what this computer already has: the Unity plugin's using-unity skill, the Unity CLI, a Unity 6 Editor with Android and Web build support, and Git. Show me a short list of what is missing. Ask me once before you install anything or accept Unity's terms. I sign in to Unity myself, with the free Personal license.
2. Create a 2D URP project named WobbleRun inside this folder, with --no-cloud. Do not add accounts, analytics or Remote Config.
3. Import the pictures from Art/Sprites. Make one landscape scene: teal kitchen background, custard filling the lower half, and the chicken standing on it. Match Art/Reference.
4. Create the folders, the rules assembly, the test assembly and the Tuning asset that CLAUDE.md describes. Put every number from the design file into Tuning.
5. Ask which phone I have. Android: build and install over USB, and tell me how to turn on USB debugging. iPhone: make a Web build I can open in Safari on the same Wi-Fi.
6. Set up Git with a Unity .gitignore and make the first commit.

Done when I see the chicken on my own phone and the Unity console has no errors. Then stop, and tell me how to open the project again tomorrow.
```

## 2. Make the movement feel good

Done when: Stomping and sinking are fun with nothing else in the game.

```text
Step 2: the feel. This is the most important step. Build only the movement. No obstacles, score or menus.

Build:
- Running, stomping, sinking, swimming up, getting stuck, and air, exactly as "Movement" and "Air" in Docs/GAME_DESIGN.md. Include every item in the "feel fair" list.
- What the player sees: a hard custard plate under each stomp that melts away, a cracked block around her when stuck, a surface that wobbles and splashes, the right chicken picture for each state, and three air bubbles.
- What the player feels: a short buzz on a stomp, a long buzz when stuck, and simple placeholder sounds you make in code.
- When air runs out, fade and start again at once.
- A small gear button that opens sliders for stomp time, sink time, rise time, stuck time, tap limit, air and speed. Changes work immediately. Add a "Copy values" button so I can paste my favourites to you.

Write tests first for these rules: tap against hold at 0.15 s, a tap near the surface counts as a stomp, a touch while stuck does nothing, air fills at the surface, and the same touches always give the same result.

Done when the tests pass and it is on my phone at a steady speed. Then ask me three things: Does a stomp feel heavy? Did you get stuck when you did not mean to? Is sinking too fast or too slow? Change the numbers from my answers until I say it feels good.
```

## 3. Add danger

Done when: You can lose, laugh and restart in one second.

```text
Step 3: danger. Add the first things that can end a run.

Build:
- Biscuit walls and strawberries, with the hit areas in Docs/GAME_DESIGN.md. Make hit areas slightly kinder than the picture, never harsher.
- A course maker that works from a seed and follows the "Making a course" rules. Use only these two obstacles for now.
- Cherries that mark one safe path.
- The giant spoon. It must be visible at the left edge when it is close, with a growing shadow and a scraping sound.
- The three ways to lose. Each one gets its own funny moment under 0.7 seconds. Then "Tap to run" starts a new run with a new seed.
- A debug switch, only in development builds, that draws the hit areas.

Tests: each obstacle is safe exactly where the design says, the same seed gives the same course, and the spoon distance follows the rules.

Done when I can play ten runs in a row without touching a menu, and every loss is clearly my own mistake. If I say "that was unfair", replay that seed and look at the hit areas before you change numbers.
```

## 4. Get it ready for 10 testers

Done when: Ten people can open it on their own phones.

```text
Step 4: make a version for Test 1. Ten people will play it without any help from me.

Build:
- Score and best score, using the points table in Docs/GAME_DESIGN.md. Show a small "+25" or "+50" where a risky move happens.
- A start screen with only the title and "Tap to run". The first 100 metres must teach the game by itself: cherries lead her down under the first biscuit, and a small hand picture shows "tap" and later "hold". No text lessons.
- Better sound: a deep stomp, a gulp, a crack, and simple music that is muffled while she is under.
- Hide the gear button. It opens only after five quick taps on the title.
- On the end screen, in small grey text: runs played today and longest run. I read it from the tester's phone. Do not send anything anywhere.
- Two builds: a Web build for a link, and an Android file.

Check the Web build in a phone-sized landscape window, and tell me the download size and how long it takes to load.

Then explain my choices for sharing the link, including whether each one is public. Ask me before you upload anything.

Finally, write Docs/TEST_1.md: one page I can use on the day, with what to say to a tester, what not to say, a small table for 10 people, and the pass rule: at least 7 of 10 play five runs or more without being asked.
```

## 5. Build the full course

Done when: A test robot finishes 1,000 courses.

```text
Step 5: the full course. Test 1 passed, so now we build the whole run.

Build:
- Ladle, raisins and whisk, with the hit areas and whisk timing in Docs/GAME_DESIGN.md.
- Warm, hot and cold custard. Each needs its own colour, surface and bubbles, so I can tell them apart in one second, also if I am colour-blind. Show the change about 15 metres before it starts.
- The complete "Making a course" rules, including all spacing rules.
- The Daily Bowl, with its seed from the UTC date.
- A test robot in plain C#. It knows the course, works out a safe path with the same movement rules as the player, and keeps 0.1 m and 0.1 s to spare. If a course cannot be finished, the game uses the next seed.

Tests: the robot checks 1,000 random courses of 1,000 metres and the next 60 Daily Bowls. Report how many failed and which obstacle caused each failure. If more than 1 in 100 needs a new seed, fix the spacing rules, not the robot.

Also show me a picture of three sample courses drawn as long maps, so I can see if they look varied.

Done when no player can get a course that cannot be finished, and I have played past 600 metres or watched the robot do it.
```

## 6. Make it look finished

Done when: It looks like the picture in Art/Reference.

```text
Step 6: make it look and sound finished. Do not change any gameplay number in this step.

Match "Wobble Run game screen.png" in Art/Reference. Take a screenshot of the game, put it next to that picture, and list the five biggest differences. Fix those first. Then do it again.

Then add:
- Movement in the chicken: squash on a stomp, stretch when she dives, wobbling comb and tail, and a scared look when the spoon is close.
- Custard that looks thick: slow waves, drips from her boots, a trail when she dives, and light coming down from the surface.
- A tiny camera kick on a stomp and a short freeze of 0.05 seconds when she loses. Add a "less motion" setting that turns both off.
- Kitchen background in three layers that move at different speeds.
- Final sounds. List the sounds we need and where I can get them with a license for a paid game. I choose and download them.

Rules: red is only for things the player must notice. Hard custard is the only pale, cracked thing on the screen. Check that the chicken is easy to see in warm, hot and cold custard.

Done when you show me three screenshots from different places in a run and I say yes.
```

## 7. Add characters and saving

Done when: Cherries and characters are still there after closing the game.

```text
Step 7: characters and saving.

Build:
- Saving on the phone: cherries, best score, today's Daily Bowl score, unlocked characters, chosen character and settings. If the save file is damaged, start fresh without crashing. Keep one backup copy.
- The five characters in Docs/GAME_DESIGN.md. Draw the four new ones to match the chicken: same outline, same size, four poses each. Show me one character first and wait for my yes before you draw the others.
- A character screen: swipe between them, see the difference in one short sentence and a small animation, and unlock with cherries. No random boxes.
- Thin biscuits that only the sumo wrestler can break.
- The Daily Bowl always uses the chicken.
- A share button after a Daily Bowl run. It makes a small score picture and opens the phone's own share menu. Step 8 puts an adult check in front of it, because it leaves the game.

Tests: save and load, a damaged save file, spending cherries can never go below zero, and the robot finishes 200 courses with each character. If one character cannot, change that character's numbers and tell me.

Done when I can close the game fully, open it again and find everything as it was.
```

## 8. Add menus and settings

Done when: A child can start playing without help.

```text
Step 8: menus. A child of six must be able to start a run without reading.

Build:
- Home screen: one big play button, then Daily Bowl, Characters and Settings. Use pictures first and words second.
- Pause: when I press pause, take a call or leave the app. Coming back shows a 3-2-1 count.
- Settings: music, sounds, buzz, less motion, and a page with credits and the privacy text.
- One adult check that we can reuse: hold two corners for three seconds, then answer a simple multiplication. Use it before sharing, buying and outside links.
- A friendly "take a break" card after 30 minutes of play. It can be closed with one tap.
- All words in one language file, so we can add languages later. Text must stay readable on the smallest phone.

Check every screen at three shapes: 16:9, 20:9 with a notch, and a tablet. Show me one picture of each. Buttons must be at least 9 mm on a real phone and never under the notch.

Done when I give the phone to somebody who has never seen the game, and they start a run in under five seconds.
```

## 9. Make the Android app

Done when: It installs and runs on a real Android phone.

```text
Step 9: the Android app.

- Ask me for the final game name and my package name, like com.mycompany.wobblerun. Explain that the package name can never be changed later.
- Make the app icon: the chicken's scared face in goggles, clear at a small size. Make every size Android needs, and a launch screen.
- Set up the build for Google Play: an app bundle, 64-bit, and the target Android version Google asks for today. Look up the current rule, do not guess.
- Explain the signing key in simple words. I choose and type its passwords myself, and you must not see or save them. Tell me exactly which file to back up, and what happens if I lose it.
- Remove every permission the game does not need. List the ones that are left and why each is there. For now there should be almost none.
- Make a debug build and install it on my phone. Test with airplane mode on, with a low battery warning, and after 20 minutes in the background.

Done when the game runs from the home screen icon on my phone with no computer connected.
```

## 10. Make it fast

Done when: 60 frames per second on a cheap phone.

```text
Step 10: speed. The target is a steady 60 frames per second on my cheapest Android phone, for ten minutes, without the phone getting hot.

1. Measure first. Use the Unity Profiler on the phone, not only in the Editor. Give me a small table: average frames per second, the slowest 1% of frames, memory, app size and start time.
2. Name the three biggest causes, with numbers. Then fix them one at a time and measure again after each one.
3. Check that a run creates no garbage, that pictures are packed together, and that the custard surface and effects are cheap to draw.
4. Add a simple low-quality mode that starts by itself on slow phones. It may remove effects, but never anything the player needs to see.
5. Run all tests and the robot again. The game rules must not change.

Limits: app under 100 MB, start under 3 seconds, no frame over 33 ms during a run.

Done when the table shows we meet the limits, or you tell me clearly which one we miss and what it would cost to fix.
```

## 11. Add ads and purchases

Done when: Test ads and test purchases work.

```text
Step 11: money, in test mode only. Children will play this game, so be careful here. Before you write code, read today's rules and give me a short summary with links: the Google Play Families policy, Google's list of Families self-certified ad SDKs, and Apple's guidelines 1.3, 3.1.1 and 5.1.4.

Ads:
- Use one ad SDK that is on Google's certified list today. On 9 December 2026 the list had Unity Ads and AdMob, but not LevelPlay. Check again. Do not use mediation unless every part of it is allowed.
- Mark every player as a child, with no personalised ads and no advertising ID. Do this before the SDK starts.
- Reward ads only: one second chance per run, or double cherries after a run. If no ad is ready, hide the button.

Purchases:
- Golden Boots, $3.99 once: all rewards without ads. Character pack, $1.99 once: all characters. Both must come back with "Restore purchases".
- The adult check comes before the store window. Show real prices from the store.

Tests: the ad fails, the ad is closed early, no internet, the purchase is cancelled, and restore works on a second phone.

If a service needs an account, stop and tell me what to create. I do it myself and type the IDs. Real ads stay off until I say a lawyer has checked the plan.
```

## 12. Write the privacy text and store page

Done when: Every store question has an answer.

```text
Step 12: privacy and the store page.

1. Look inside the finished game and list every piece of data that the game or any SDK can read, store or send. Check the code and each SDK's own privacy page. Do not guess.
2. From that list, write Docs/PRIVACY.md in plain English, and draft answers for Google's Data safety form, Google's target age and ads questions, Apple's privacy labels and both age ratings. Mark every answer you are not sure about, so I can ask a lawyer.
3. Write the store page: a title up to 30 characters, a short description up to 80, and a long description. Do not write "For Kids", because Apple keeps those words for its Kids Category. Do not promise anything the game does not do.
4. Make the pictures: five landscape screenshots from the real game with a few words on each, and Google's feature graphic. The first one shows hard custard and soft custard side by side.
5. Plan a 20-second video from real play: the shots, in order, with seconds.
6. Search both stores for names close to "Custard Dash" and show me what you find.

Put everything in a folder called Store, with a checklist of what I must type or upload myself. Do not submit anything.
```

## 13. Run the closed test

Done when: 12 testers have joined and played.

```text
Step 13: the closed test on Google Play.

- Read Google's current rule for new personal accounts and tell me if it has changed. In December 2026 it was 12 testers for 14 days in a row before I can ask for a public release.
- Make the release build. Check that it has no gear button, no hit areas and no debug text, and that ads are in the mode I chose.
- Give me a click-by-click guide for the Play Console: create the app, upload, add testers and send the link. I do the clicks and accept the terms myself.
- Write the message I send to testers. It says how to join, that they must stay in for 14 days, and three things to try.
- Make Docs/TEST_NOTES.md, where I paste what testers say. Each time I ask, group the notes into: broken, confusing, not fun. Suggest the three most important fixes.
- After each fix, raise the version number, run all tests, and make a new build.

Done when 12 testers have been in for 14 days, nothing crashes, and you have drafted my answers for Google's questions about the test.
```

## 14. Read the results and decide

Done when: You know if players come back.

```text
Step 14: read the small launch and help me decide.

I will paste numbers from the Play Console: new players, how many came back after 1 day and 7 days, crashes, ratings and reviews.

1. Check that we have at least 500 new players and at least 7 full days for each of them. If not, say so and stop. Do not guess from small numbers.
2. Compare with our pass rule: 28% back the next day and 7% back after a week. Tell me in one sentence if we pass, are close, or fail.
3. If we are close, find where players leave: the first run, the first biscuit, hot custard, or after a few days. Use the reviews and the end-screen numbers that testers sent me. Suggest at most two changes, and say how each could move the numbers.
4. If we fail clearly, say so honestly. List what we can reuse in another game.

Then make only the changes I choose, with tests, and prepare the next version.
```

## 15. Make the iPhone app

Done when: It runs on a real iPhone.

```text
Step 15: the iPhone app. This step needs a Mac with Xcode.

- Check the Mac first: macOS version, Xcode version, Unity's iOS build support and free disk space. Tell me what is missing.
- Build the Xcode project. Tell me exactly where to choose my own Apple team. I sign in and accept Apple's terms myself.
- Fix what is different on iPhone: the notch and home bar, buzz, sound when the silent switch is on, the share menu, and leaving and returning to the game.
- Set up the two purchases for the App Store in test mode, with "Restore purchases". Keep ads in test mode.
- Do not choose the Kids Category. Compare our ads and adult check with Apple's guidelines 1.3 and 5.1.4 as they are today, and tell me about any risk.
- Fill in Apple's privacy file for the game and each SDK.
- Prepare a TestFlight build, and give me a click-by-click guide for App Store Connect.

Run all tests and the robot again. Check that today's Daily Bowl is exactly the same course on the iPhone and on Android.

Done when the game runs on a real iPhone and the TestFlight build is ready for me to send.
```

## Prompts for any time

### Start a new day

```text
Read CLAUDE.md, Docs/GAME_DESIGN.md and the last five Git commits. Tell me in five lines: which step we are on, what works, what is not finished, and what I should test first. Do not change anything yet.
```

### Something feels wrong

```text
When I play, this happens: [say what you felt and when, for example "I tap to stomp but she gets stuck"]. First make it happen again, or find the numbers that cause it. Tell me the cause in one sentence. Then make the smallest change that fixes it, run the tests, and tell me which number or rule changed.
```

### Something is broken

```text
This is broken: [say what you see, and paste the error or a screenshot]. Find the real cause before you change code. Add a test that fails because of this problem, fix it, and show me that the test passes now. If your first fix does not work, stop and explain what you learned before you try again.
```

### Go back

```text
I do not like the last change. Show me the last five commits in plain words and ask which one I want to return to. Keep a copy of the current version in a branch before you go back.
```

### Check everything

```text
Act as a strict tester who has never seen this game. Run all tests and the robot, play five runs, and look at every screen. List the ten worst problems, from most to least important, each with how to see it. Do not fix anything until I choose.
```
