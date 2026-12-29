# Custard Dash

A one-finger endless runner made in Unity 6.7 (2D, URP). A chicken in red boots runs across a giant bowl of custard.
It was called Wobble Run while we built it; the folder and the code still use that name.
Tap and the custard goes hard under her. Let go and it goes soft and she sinks. Hold to swim up. Panic-tap under the custard and she gets stuck.

## Open it

1. Open Unity Hub, click **Add**, choose this folder (`Documents/Games/WobbleRun`), and open it with Unity 6000.7.0f1.
2. Open `Assets/Scenes/Game.unity` and press Play. Click or press Space to play with a mouse.

## Menus (Unity top bar)

- **Custard Dash > Build Scene**: rebuilds the scene and player settings.
- **Custard Dash > Build Android APK (test)**: makes `Builds/Android/CustardDash.apk`.
- **Custard Dash > Make App Icon**: draws the phone icon from the chicken and cherry sprites into `Assets/Art/Icon`, and turns off the Unity start logo.
- **Custard Dash > Build Web**: makes `Builds/Web` (open `index.html` through a local web server).

## Hidden tools

Tap the title 5 times on the home screen: sliders for stomp, sink, rise, stuck, tap limit, air and speed, "Copy values",
and in development builds "Robot plays" (the test robot plays the real game) and "Hit areas".

## Where things are

- `Assets/Game/Rules`: game rules in plain C# (movement, air, stuck, spoon, score, course maker, test robot). No UnityEngine.
- `Assets/Game/Runtime`: drawing, sound, input, saving, screens.
- `Assets/Game/Tests/EditMode`: 61 tests, including the robot on 1,000 courses, 60 Daily Bowls and 200 courses per character.
- `Assets/Game/Tuning.asset`: every number that affects feel.
- `Docs/`: the design (`GAME_DESIGN.md`) and the step prompts (`PROMPTS.md`).
