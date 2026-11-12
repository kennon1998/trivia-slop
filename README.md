# Trivia Slop

A colorful online party trivia game for up to 8 players, built in Unity 6 (6000.6.6f1, URP 2D). Steam (Windows) comes first, with mobile planned later.

**For the full feature list, see [FEATURES.md](FEATURES.md).**

## How it plays

1. One player clicks **HOST GAME**, picks a name, color and look, and gets a 6-letter **room code**.
2. Friends click **JOIN GAME** on their own machines and type the code. The room holds up to 8 players.
3. The host picks the number of rounds and the categories, then presses **START**.
4. Each round shows a question with a 20-second timer. Click an answer, or press **1–4** or **A–D**.
5. The reveal shows who picked what. Points are 500 for a correct answer, plus a speed bonus of up to 500, times a difficulty multiplier, plus a streak bonus.
6. An animated scoreboard follows each round. The game ends on a winner podium, and the host can choose **PLAY AGAIN**.

## Project layout

| Path | What |
|---|---|
| `TriviaSlop/` | The Unity project |
| `TriviaSlop/Assets/Scripts/App.cs` | Boot code and the screen state machine. The whole UI is built in code, so the scene only holds a camera. |
| `TriviaSlop/Assets/Scripts/Net/` | Online play: `Net.cs` (sessions, Relay, messages), `TriviaHost.cs` (authoritative game rules), `NetModels.cs` |
| `TriviaSlop/Assets/Scripts/UI/` | Screens, widgets, the avatar characters, backdrop and confetti |
| `TriviaSlop/Assets/Scripts/Core/` | `Palette.cs` (art bible), `Ease.cs`/`Fx.cs` (tweens and juice), `Sfx.cs` (synthesized audio), `QuestionBank.cs` |
| `TriviaSlop/Assets/StreamingAssets/Questions/` | Question packs (`*.json`), one file per source |
| `scripts/fetch-opentdb.mjs` | Downloads the Open Trivia DB pack (`npm run fetch-questions`) |
| `scripts/build-fact-pack.mjs` | Builds the 18,742-question Wikidata fact pack (`npm run build-facts`) |

## Networking

The game uses Unity Multiplayer Services: a private session with a Relay connection and a join code, plus Netcode for GameObjects for transport. The host's machine runs `TriviaHost`, which owns the rules and the clock. On every change it broadcasts the full game state as JSON (`ts.state`), and clients send small commands back (`ts.cmd`). Answer timing uses each client's own clock, clamped by the host's clock, so players on laggy connections aren't penalized.

The project is linked to the Unity Cloud project **TriviaSlop**. Players sign in anonymously.

## Testing multiplayer on one PC

Build with **Trivia Slop → 3. Build Windows (Development)**. Then host in the Editor, copy the room code and launch bots:

```
Builds\Windows\TriviaSlop.exe -autojoin ABC123 -botname Robo -screen-fullscreen 0 -screen-width 640 -screen-height 360
```

Each bot joins and guesses an answer every round (`DevBot.cs`). Development builds and the Editor use a fresh sign-in profile on each launch, so several copies can run side by side.

## Questions and licensing

The game ships with 24,038 questions: 18,742 original questions generated from public-domain Wikidata facts (`factpack.json`), plus 5,296 verified questions from [Open Trivia Database](https://opentdb.com), licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). They're credited on the title screen.

- Keep `opentdb.json` **unmodified**, in its own file. Any edited version must be released under CC BY-SA 4.0. See `Trivia question licensing for games.md`.
- To add your own questions, create another pack file in the same folder using the same schema (`id, category, difficulty, type, prompt, correct, distractors`). It loads automatically.

## Fonts

Lilita One and Fredoka, both under the SIL Open Font License (the license files are in `Assets/Fonts`).
