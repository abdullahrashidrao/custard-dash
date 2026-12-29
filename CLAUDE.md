# Custard Dash

A one-finger endless runner for Android and iPhone, made in Unity 6 (2D). A chicken runs across a giant bowl of custard. Hit the custard and it goes hard. Leave it alone and it goes soft and she sinks.

Read `Docs/GAME_DESIGN.md` before you change gameplay. It has every rule and number. If my request and that file disagree, ask me, then update the file.

## Working with me

- Use short, plain English. I test the game on my phone and tell you how it feels.
- We build one step at a time from `Docs/PROMPTS.md`. Finish the step, then stop. Do not start the next step until I ask.
- If I describe a feeling ("she sinks too fast"), find the cause, change as little as possible, and tell me which number changed.
- Ask me before you: install software, accept terms, create an account, spend money, upload or publish anything, or delete my files.
- I type passwords, keys and payment details myself. Never put them in the project or in Git.

## Folders

- This folder is the Unity project (`Assets/`, `Packages/`, `ProjectSettings/`).
- `Assets/Resources/Sprites/` has the finished pictures, as PNG with clear backgrounds. `Art/Reference/` shows the look to match.
- `Docs/` has the design and the prompts.

## Unity rules

- For any Unity work, use the Unity plugin's `using-unity` skill and follow the guide it points to. Work through the Unity CLI and the open Editor. Do not hand-edit scene files or `manifest.json`.
- Create the project with `--no-cloud`. Do not add player accounts, analytics, crash reporting, Remote Config, Cloud Save or online leaderboards, even if a guide adds them by default. This game collects nothing about players.
- Landscape only. Respect the safe area on phones with a notch. Use the Input System. One finger does everything in a run.

## How the code is organised

- Game rules are plain C# in `Assets/Game/Rules`, in their own assembly with no reference to UnityEngine. They cover movement, air, stuck, spoon, score and course making. Each rule has an Edit Mode test.
- Every number that affects feel lives in one ScriptableObject called `Tuning`. No magic numbers in other files.
- Rules run at a fixed 60 steps a second. The same seed must give the same course on every phone, so use our own small random number generator for courses. Never use `UnityEngine.Random` or `System.Random` there.
- The chicken is moved by the rules, not by Rigidbody2D. The custard surface is a line of springs that is only for show. Use Unity physics only for crumbs and splashes.
- Reuse objects from pools. Create no garbage during a run. The target is 60 frames per second on a cheap Android phone.

## Look

- Flat, bright cartoon with thick brown outlines. Custard yellow #FFD449, boot red #E2323B, kitchen teal #7CCFCB, outline brown #4A2412.
- Hard custard is always pale and cracked, so players can see when it is hard. Nothing else may look like that.
- Use the sprites in `Assets/Resources/Sprites`. Draw new art to match them.

## Safe for kids

- No names, accounts, chat, location, contacts, or links out of the game without an adult check.
- No loot boxes, no waiting timers, no ads that appear by themselves.
- Ads, when we reach step 11, are reward ads only, marked as child-directed, never personalised.

## Before you say a step is done

1. All tests pass and the Unity console has no errors.
2. You played the changed part once in Play mode and checked it does what the step says.
3. You saved a Git commit with a clear message.
4. You told me, in at most six lines: what changed, how to try it on my phone, and what to look for.

If something could not be checked, say so. Do not call it done.
