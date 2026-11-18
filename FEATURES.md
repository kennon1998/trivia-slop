# Trivia Slop: Feature Guide

This document covers everything currently in the game: what players see, how each system works, and where it lives in the code. For setup and build instructions, see `README.md`.

**Engine:** Unity 6000.6.6f1, Universal Render Pipeline (2D)
**Players:** 1–8, each on their own device, online
**Platforms:** Windows/Steam first; the project is set up so mobile can be added later
**Question pool:** 24,038 questions in 13 lobby categories

---

## 1. The game loop at a glance

```
Title → Profile (name, color, look) → Host or Join → Lobby
   → [ Round intro → Question (20 s) → Reveal → Brawl (2.7 s) → Scoreboard ] × rounds
   → Winner podium → Play Again (back to Lobby) or Leave
```

Every screen change uses a 0.3-second fade. All motion runs on unscaled time, so the UI keeps animating even if the game is paused.

---

## 2. Screens

### 2.1 Title screen / main menu (`UI/Screens/TitleScreen.cs`)
The menu is built to match the mockup in `Design/reference/main-menu-mockup.png`, and all of it moves.
- **Sky backdrop:** flat turquoise with huge lighter rounded shapes breathing in the corners, plus colored dots (yellow and lavender top-left, coral and yellow top-right) that drift and bob. It cross-fades to the purple game stage when you leave the menu.
- **Logo:** "TriviaSlop" in cream Fredoka Bold with a thick navy outline and a deep-teal drop shadow. Each letter drops in one after another, then the word waves continuously (bob, tilt, squash and stretch).
- **Burst dashes:** three colored dashes (coral, lemon, lavender) fan out on each side of the logo and keep popping outward.
- **Tagline:** "party trivia for up to 8 friends".
- **Menu:** **HOST GAME** (coral), **JOIN GAME** (lemon), **SETTINGS** and **QUIT** (cream), all juicy buttons (see §6.2).
- **Characters, as in the mockup:**
  - Bottom-left: a big yellow character waving its right hand, with yellow excitement lines popping over its head, and a little pink buddy.
  - Bottom-right: a big coral character with happy squinty eyes waving its left hand, with coral excitement lines, and a little lavender buddy.
  - They all breathe, blink, look around and hop at random. Click one to poke it: it jumps, squeaks and looks shocked.
- **Credits line:** attribution for the question source and license, plus a live count of loaded questions.

### 2.2 Profile screen (`UI/Screens/ProfileScreen.cs`)
- Used for both hosting and joining. The title changes to "HOST A ROOM" or "JOIN A ROOM".
- **Avatar preview** on a pedestal. It bounces and grins every time you change something, and you can poke it.
- **Hat picker:** `<` / `>` arrows cycle through 11 looks, with the hat's name shown between the arrows: No Hat, Party Hat, Cap, Beanie, Top Hat, Cowboy Hat, Propeller Cap, Chef Hat, Wizard Hat, Viking Helmet and Flower (§6.5).
- **Unlockable hats:** four hats start locked: Top Hat (win a game), Propeller Cap (play 5 games), Wizard Hat (get 5 in a row) and Viking Helmet (win 3 games). Locked hats still preview, with a lemon "LOCKED: …" label, and you can't start until you pick an unlocked one. Results are saved locally (`Career` in `Net/NetModels.cs`). The podium shows a toast when a game unlocks a hat. Solo games count toward games played but not wins.
- **Name field:** up to 12 characters, with a small typing tick sound.
- **Color swatches:** 8 colors. The selected one grows; the others shrink slightly.
- **Room code field** (join only): 6 letters or digits, uppercased automatically.
- **Validation:** an empty name or a short code shakes the field, plays a buzz and shows a toast.
- **While connecting:** the button reads "CONNECTING…" and is disabled. Errors show as friendly toasts, such as "No room with that code." or "That room is full (8 players)."
- Your name, color and look are saved between sessions.

### 2.3 Lobby (`UI/Screens/LobbyScreen.cs`)
- **Room code:** each character sits on its own cream tile in an answer color. The tiles pop in one by one, then bob gently in a wave. **COPY** puts the code on the clipboard and pops the tiles.
- **Eight player slots** in a 4 × 2 grid:
  - Filled slots show the player's avatar and name. The host gets a **gold crown**, and your own slot gets a **YOU** tag.
  - Empty slots pulse "waiting…".
  - When someone joins, their slot pops elastically, the avatar hops, a chime plays and a small burst of confetti fires in their color.
- **Host controls:**
  - **Rounds** stepper (− / +), from 5 to 30 in steps of 5.
  - **Category chips (13 plus ALL):** General, Movies & TV, Music, Books, Games, Anime & Cartoons, Science & Tech, Animals & Nature, Geography, History, Sports, Art & Culture, and Food & Drink. Pick several, or ALL. The live count of questions in your pool shows above START.
  - **BRAWLS: ON / OFF** turns the post-question brawl (§2.5) on or off for the room.
  - **START!** is disabled if no questions are loaded.
- **Everyone else** sees "waiting for **[host]** to start".

### 2.4 Game screen: intro, question, reveal (`UI/Screens/GameScreen.cs`)

**Round intro (about 3 s)**
- A giant "ROUND 3" banner (or "FINAL ROUND!") slams in from triple size with a screen flash, a shake and a whoosh, followed by the category name.
- The round, category and difficulty pills pop in at the top. Difficulty is color-coded: easy is mint, medium is sky and hard is bubblegum.

**Question (20 s)**
- The question card spins in with an elastic settle.
- The answer tiles (A–D, or two tiles for true/false) pop in one after another with rising blips.
- **Timer:** a countdown badge hangs off the card, and a bar along its bottom shrinks from mint to lemon to bubblegum. In the last 5 seconds the badge turns red and pops on every tick, the tick sound rises in pitch and the music speeds up 12%.
- **Answering:** click a tile or press **1–4** / **A–D**. Your tile gets a "LOCKED IN" stamp and pops, while the others fade back but keep their colors.
- **Player strip** along the bottom shows every player's avatar, name and current streak:
  - When someone locks in, their avatar hops, a green check pops above it and their face switches to "thinking".
  - Disconnected players fade to 35% opacity.
  - **Streak badge:** at 2 or more correct in a row, a flickering flame-icon badge shows the count (for example, "x4").
  - **On fire:** at 3 or more correct in a row, flames burn on the avatar's head (§3).
  - **Crying:** at 3 or more misses in a row, the avatar cries (§3).
- If every connected player has answered, the reveal starts after a short beat instead of waiting out the clock.

**Reveal (about 5.5 s)**
- A brief drumroll, then the correct tile swells and keeps breathing while the wrong tiles shrink and go grey. The stage lights tint toward the correct tile's color.
- **Who picked what:** mini avatars pop onto each tile, happy on the correct one and sad on the wrong ones.
- **Your verdict banner**, sitting between the question and the tiles:

  | Result | Banner |
  |---|---|
  | Correct | **CORRECT!**, **LIGHTNING!** (1,000+ points) or **ON FIRE! xN** (3+ streak), plus points and "N in a row" |
  | Wrong after a 3+ streak | **FIRE'S OUT!**, "N-answer streak snapped", plus the right answer |
  | Wrong or no answer during a 3+ miss streak | **OOF, AGAIN...** or **STILL TOO SLOW...**, plus the miss count |
  | Wrong | **NOPE!**, plus "it was B: …" |
  | No answer | **TOO SLOW!**, plus the right answer |

- Correct answers fire 46 confetti pieces from the right tile, flash the screen mint and play a rising arpeggio. Wrong answers shake the card and play a descending buzz.
- On the strip, players who were right grin, hop and float "+points" upward. Wrong players frown, and players who didn't answer look shocked.

### 2.5 Brawl (`UI/BrawlDirector.cs`)
About 2.7 seconds of slapstick right after every reveal, played **on the game screen itself**: the characters in the bottom player strip fight while the question, the highlighted correct answer and your verdict banner stay visible. There's no separate arena or title. The host can turn it off in the lobby.
- **Some right, some wrong:** each player who missed is assigned a random player who got it right.
  - The winner winds up, dashes over with a hop and bonks them.
  - A comic **POW! / BONK! / WHAM! / BOOP! / KAPOW! / SMACK!** burst pops with sparks and a small screen shake.
  - The loser spins up and away across the question card, shrinking, until they twinkle out at the screen edge with a *ding*.
  - A winner with several victims chains straight into the next hit, then hops back to their seat while the winners cheer.
- **Nobody right:** banana peels slide in, and everyone slips, flips onto their back and lies there with dizzy stars.
- **Everybody right:** a confetti burst and a wave of victory hops.
- The host decides who hits whom (`TriviaHost.PlanBrawl`), so every screen plays the same fight. Everyone is back in their seat for the next question.
- Synthesized sounds: punch, ding, slip and boing.

### 2.6 Scoreboard (`UI/Screens/ScoreScreen.cs`)
Shown after every reveal, for about 6 seconds:
1. Rows fly in from the left in the **previous** ranking order.
2. "+points" pills pop in, scores count up with ticking sounds, and the bars grow. Players who scored grin and hop; the rest frown.
3. Rows slide into the **new** ranking. Anyone who climbed pops forward.
4. The leader gets the crown, and their rank number turns tangerine.

Each row shows rank, avatar, name, a **streak badge** (2+ in a row), a score bar in the player's color, the score and the points just gained. Players on a 3+ miss streak cry right on the scoreboard.

The footer reads "next question coming up… (N of M done)" or "FINAL RESULTS NEXT!".

### 2.7 Winner podium (`UI/Screens/PodiumScreen.cs`)
The finale plays as a sequence:
1. A tangerine screen flash, a six-note fanfare (with the music ducked underneath) and a burst of confetti.
2. The banner reads **YOU WIN!**, **[NAME] WINS!** or **IT'S A TIE!**.
3. Three podium blocks rise (2nd, 1st, 3rd), each showing the rank, name and points.
4. The top-three avatars drop from the sky with a whoosh, squash on landing and hop. The winner grins under a **jeweled gold crown** with twinkling sparkles.
5. **Streak awards** flank the podium:
   - 🔥 **HOTTEST STREAK:** the player with the longest correct run, shown on fire with "xN in a row".
   - 💧 **COLDEST STREAK:** the player with the longest miss run, shown crying with "xN misses".
6. Places 4 to 8 appear as chips underneath.
7. Confetti rains down, then the buttons appear. The host sees **PLAY AGAIN** (everyone returns to the lobby with scores reset); everyone sees **LEAVE**.

### 2.8 Settings panel (`UI/SettingsPanel.cs`)
- Opens from the title screen, or with **Esc** at any time.
- **Music** and **Sounds** sliders (saved; the sounds slider plays a test blip as you drag).
- **Fullscreen / Windowed** toggle.
- **LEAVE ROOM** (only while in a room).
- **BACK TO GAME** closes it. The panel scales in over a dimmed backdrop.

### 2.9 Toasts and transitions (`App.cs`)
- **Toasts:** a cream pill slides down from the top for messages such as "Room code copied!", connection errors or "The host closed the room."
- **Screen fades:** 0.15 s out and 0.15 s in between every screen.
- **Screen flash:** a full-screen color flash for big moments.

---

## 3. Streaks: on fire and crying

**Resting faces follow your streak** (in a game; menus show the model's open smile). Reactions to answering and the reveal play on top, then the face returns to your streak:

| Streak | Face |
|---|---|
| none yet | blank, straight mouth |
| 1 right | small curved smile |
| 2 right | big open smile |
| 3+ right | **on fire**: squinty grin, cheering arms, flames (stays until you miss) |
| 1 wrong | worried frown, brows tilted up |
| 2 wrong | **angry**: V brows, narrowed eyes, deeper frown, fists shaking |
| 3+ wrong | **crying** (stays until you get one right) |

| | Trigger | What you see |
|---|---|---|
| **Streak badge** | 2+ correct in a row | Flame-icon pill with the count, popping each time it grows |
| **On fire** | 3+ correct in a row (`Avatar.FireAt`) | Wide, tall layered flame tongues (red, tangerine, lemon, cream core) burn out of the top of the head. They flicker on noise, sway, and send up drifting embers over a pulsing heat glow. The avatar pops as it ignites, and its face defaults to a grin. The flames grow from streak 3 up to streak 7. |
| **Fire's out** | Missing during a 3+ streak | The flames shrink away and the verdict banner reads "FIRE'S OUT!" |
| **Crying** | 3+ misses in a row (`Avatar.CryAt`) | Tears well up under both eyes and stream down the cheeks with gravity. The eyes squint, sad eyebrows appear, the pupils look down, the mouth frowns and the body sobs with two quick hiccups every 1.3 s. |
| **Cheering up** | A correct answer | The miss streak resets and the crying stops |

**Tracked per player** (`NetModels.cs` → `PlayerInfo`):
`streak` (current correct run), `missStreak` (current miss run), `bestStreak` (longest correct run this game), `worstMiss` (longest miss run this game), and `lostStreak` (the streak a miss just snapped).

**Code:** `UI/AvatarFire.cs`, `UI/AvatarTears.cs`, `Avatar.SetStreaks()`, `Widgets.FlameBadge()`, and the streak rules in `TriviaHost.Reveal()`.

---

## 4. Scoring

```
correct answer = round((500 + 500 × speed) × difficulty × double × underdog) + streak bonus
speed          = 1 − (seconds taken ÷ 20)          (0–1)
difficulty     = easy 1.0 · medium 1.25 · hard 1.5
double         = 2 on the final round and on one surprise bonus round, else 1
underdog       = 1.5 for whoever is strictly last before the question, else 1
streak bonus   = 50 × min(streak − 1, 5)           (up to +250)
wrong / no answer = 0
```

- An instant correct answer on a hard question with a long streak earns about **1,750** points (double that on a double-points round).
- **Bonus round:** in games of 8+ rounds, one random round between round 3 and the second-to-last gets a "BONUS ROUND! DOUBLE POINTS!" intro. The final round is always double. The round pill shows "x2".
- **Underdog bonus:** the player in last place (if not everyone is tied) scores 1.5× for a correct answer and sees "underdog bonus" in their result.
- **Measured difficulty** (`Core/QuestionStats.cs`): the host records how many players got each question right in `question-stats.json` (in the app's persistent data folder). After 8 answers, a question is re-rated from its real hit rate, with lucky guesses removed (50% on true/false, 25% on four choices): easy if at least 65% of players really knew it, hard if under 30%. Until then the pack label is used, except that true/false questions never count as hard. The packs themselves stay unmodified. DevBot guesses count too, so delete the file after bot testing.
- **Fair timing:** each client measures its own answer time, and the host clamps it to what it saw, so lag doesn't cost points.

---

## 5. Online multiplayer (`Net/`)

| Piece | What it does |
|---|---|
| **Unity Multiplayer Services** | Creates a **private** 8-player session with a **6-character join code**, connected through **Relay**, so there's no port forwarding or IP sharing |
| **Anonymous sign-in** | Players are signed in invisibly at first connect |
| **Host-authoritative rules** (`TriviaHost.cs`) | The host's machine picks questions, runs the clock, checks answers, scores and tracks streaks. Clients never see the answer until the reveal. |
| **State sync** (`Net.cs`) | On every change, the host broadcasts the whole game state as one JSON message (`ts.state`). Clients send small commands back (`ts.cmd`): hello, answer, rounds, groups, start, again. |
| **Joining** | Up to 8 players can join any time, even mid-game, with 0 points. Duplicate names get a number, and duplicate colors are swapped for a free one. |
| **Leaving** | In the lobby, a player who leaves is removed. Mid-game they're greyed out and skipped. If the host leaves, everyone is returned to the title screen with "Lost connection to the host." |
| **Question variety** | The host remembers the last 3,000 questions asked, so repeats are rare. |
| **Testing tool** (`DevBot.cs`) | `TriviaSlop.exe -autojoin CODE -botname Robo` joins a room as a bot that guesses every question, so you can test 8-player games on one PC. |

---

## 6. Look and feel

### 6.1 Art bible (`Core/Palette.cs`)
- **Style:** a candy-pop TV game show. Chunky rounded cards with thick ink outlines and drop shadows bounce on a deep grape stage.
- **Palette:** grape stage `#24104F`, violet glow `#5B2A9E`, cream cards `#FFF6E9`, navy ink `#15213B`, answer colors bubblegum `#FF4F7B` / sky `#2EC4F1` / lemon `#FFC933` / mint `#2EE59D`, and tangerine accent `#FF8A1F`.
- **Menu sky:** turquoise `#22D3E6`, light turquoise `#4FE0EE` and deep teal `#12A9BE`.
- **Player colors:** coral, tangerine, lemon, mint, sky, cobalt, lavender and pink.
- **Art references:** `Design/reference/` holds the main-menu mockup and the character model the game is built from.
- **Every** color in the game comes from this one file.

### 6.2 Juice and animation (`Core/Fx.cs`, `Core/Ease.cs`)
- Easing curves: OutCubic, OutBack, OutElastic, InCubic and InOutSine.
- **Juicy buttons** (`UI/JuicyButton.cs`): they grow and wobble on hover with a soft tick, squash on press, spring back elastically on release and click audibly. A disabled button shakes when clicked.
- Shared effects: scale pop, squash-and-stretch hop, damped shake, fade, move and number count-up. Tweens on the same object never fight each other.
- **Confetti** (`UI/Confetti.cs`): 220 pooled paper bits with gravity, air drag, spin and a 3D-style flutter. Supports bursts and full-screen rain.
- **Backdrop** (`UI/Backdrop.cs`): a vertical gradient, slowly scrolling diagonal stripes, a breathing spotlight and seven drifting glow blobs in parallax layers. It tints toward the correct answer's color and pulses on reveals.

### 6.3 Characters (`UI/Avatar.cs`)
Built to match `Design/reference/character-model.png`, entirely from procedural sprites, so every player color and expression works:
- **Body:** a round ball with a thick navy outline, a warmer shaded crescent on its underside, and a white gloss arc plus a dot hugging the top-left rim.
- **Face:** arched brows, big outlined eyes with large pupils and a white glint, and an open D-shaped smile with a pink tongue (the mouth masks the tongue).
- **Limbs:** stubby arms ending in ball hands, and two round feet, all with outlines and their own little gloss.
- **Always alive:**
  - It breathes: the head squashes and stretches over planted feet.
  - It blinks every 2–5 s, and its pupils look around.
  - Its arms sway gently at its sides.
  - Hops squash on take-off and landing.
- **Moods change the face and the arms:**

  | Mood | Eyes / brows | Mouth | Arms |
  |---|---|---|---|
  | Idle | open, arched brows | open smile + tongue | relaxed, swaying |
  | Happy | squinty ^ ^ eyes, raised brows | big open grin | both up, cheering |
  | Sad | open, brows tilted up in the middle | frown | hanging down |
  | Thinking | eyes glance up-right, one brow raised | flat, crooked | one hand raised |
  | Shocked | open, brows high | little "O" | thrown up |

- **Waving:** the title characters wave one hand while the other relaxes.
- **Hats:** each player picks a hat as their look (§6.5).
- **Streak effects** (§3) are fitted to the new body. Flames burn from the top of the head behind the arms. When crying, tears fall from the new eyes and the arms droop and tremble.

### 6.4 Crown (`UI/Twinkle.cs`, `UIKit.MakeCrown`, `Avatar.SetCrown`)
- A procedurally drawn gold crown: three spikes topped with shiny balls, a tangerine band set with bubblegum, sky and mint jewels, a gradient body with edge shine, a chunky ink outline and a drop shadow.
- Four-point sparkles twinkle around it.
- The crown sits **on the character's head**, tilted, and moves with every breath, hop and cheer. It pops on with an elastic bounce, and replaces the player's hat while it's worn.
- It's worn by the host in the lobby, the leader on the scoreboard and the winner on the podium (who is crowned right after landing).

### 6.5 Hats (`UI/Hats.cs`, `UI/PropellerSpin.cs`)
Built from simple shapes with the same chunky navy outline as the characters. They sit on the head, wobble gently and ride along with every hop and breath.

| Hat | Details |
|---|---|
| No Hat | the plain character, as in the reference model |
| Party Hat | pink cone with polka dots and a yellow pompom, tilted |
| Cap | sky-blue baseball cap with the brim to the side |
| Beanie | mint knit dome, darker cuff and a cream pompom |
| Top Hat | charcoal top hat with a coral band |
| Cowboy Hat | tan crown, wide brim and a leather band |
| Propeller Cap | yellow and coral cap whose propeller really spins |
| Chef Hat | three puffy cream puffs on a band |
| Wizard Hat | purple cone and brim with yellow stars |
| Viking Helmet | steel dome, bronze band and curved horns |
| Flower | a pink flower tucked on the side of the head |

### 6.6 Typography
- **Lilita One** for titles, buttons and numbers, with a thick ink outline and drop shadow on headline text.
- **Fredoka** for questions, answers and names, and **Fredoka Bold** for the TriviaSlop logo.
- Both are SIL Open Font License (license files are in `Assets/Fonts`).

---

## 7. Audio (`Core/Sfx.cs`)
Every sound is **synthesized in code** for now, so there are no audio files to license:

| Sound | Used for |
|---|---|
| Music loop | An 8-second, 120 BPM bouncy loop (C–G–Am–F) with square bass, triangle arpeggio, kick and hats. It speeds up in the last 5 seconds and ducks under the fanfare. |
| Click / hover | Buttons and typing |
| Blip | Joins, answer lock-ins, tile pop-ins and toasts |
| Lock | Locking in your answer |
| Correct / Wrong | The reveal verdict |
| Tick | The final 5 seconds of the timer |
| Whoosh | Screen entrances, cards and drops |
| Reveal | The drumroll before the answer |
| Sting | The winner fanfare |
| Count tick | Scoreboard count-ups |
| Punch / Ding / Slip / Boing | The brawl: hits, knock-out twinkles, banana slips and victory hops |

- Every one-shot gets a small random pitch variation so repeats don't grate.
- Music starts at **30%** volume and sound effects at 80%. Both are saved and set from the Settings panel. (Players who had already set a music level have it halved once.)

---

## 8. Questions (`Core/QuestionBank.cs`, `StreamingAssets/Questions/`)
**24,038 questions** in two packs:

| Pack | Questions | Where it comes from | License |
|---|---|---|---|
| `opentdb.json` | 5,296 | Open Trivia Database, verified set, kept **unmodified** in its own file | CC BY-SA 4.0, credited on the title screen |
| `factpack.json` | 18,742 | **Trivia Slop Fact Pack**: original questions generated from Wikidata facts by `scripts/build-fact-pack.mjs` | Our wording; the facts are CC0 public domain |

**How the fact pack is made.** Fixed question templates are written for this game ("Who directed the film X (1994)?", "What is the capital of Y?", "Which of these actors appeared in Z?"). The builder fills them from Wikidata through the QLever query engine.
- **Wrong answers** come from the same kind of fact: other directors from the same era, other capitals, other current countries, or plausible nearby years.
- **Difficulty** comes from fame: Wikipedia language-link counts, ranked within each template.
- **Quality filters:**
  - only subjects with a single clear answer, such as one director or one author;
  - no giveaway questions, like a landmark whose name contains the answer;
  - "which country" answers and wrong answers are always current countries;
  - every question must have four distinct answers.
- **No AI wrote any of it**, so Steam's AI-content disclosure doesn't apply.
- Every question keeps a `source` link to its Wikidata item.
- Rebuild it with `npm run build-facts` (add `-- --fresh` to re-query).

**Fact pack templates.**
- **Geography:** world capitals (both directions), continents, currencies, official languages, largest-population showdowns, U.S. state capitals, cities, landmarks, rivers, mountains, tallest-mountain showdowns.
- **Science & Tech:** chemical element names, symbols, atomic numbers and discoverers; programming-language designers and release years.
- **Animals & Nature:** animal classes (mammal, bird, reptile…), dog-breed origins.
- **Food & Drink:** dishes, cheeses and drinks by country.
- **Movies & TV:** film directors and release years, "which actor appeared in…", TV networks and first-air years.
- **Books:** authors and publication years.
- **Anime & Cartoons:** manga creators and start years, anime studios.
- **Music:** album and song artists and years, band home countries and formation years, composers.
- **Games:** video game developers and release years.
- **Art & Culture:** painters and painting years.
- **Sports:** athletes' sports, football clubs' countries, Olympic host cities.
- **History:** U.S. presidents by number, war start years.
- **General:** company founders and headquarters countries.

**Questions per lobby category:**

| Category | Questions | Category | Questions |
|---|---|---|---|
| Movies & TV | 4,609 | Science & Tech | 1,267 |
| Geography | 3,177 | General | 907 |
| Music | 3,167 | Art & Culture | 893 |
| Books | 2,693 | Anime & Cartoons | 849 |
| Games | 2,517 | Animals & Nature | 826 |
| Sports | 2,065 | History | 628 |
| | | Food & Drink | 440 |

- **Formats:** multiple choice (4 answers, shuffled every time) and true/false (Open Trivia DB only).
- **Repeats:** the host remembers the last 3,000 questions asked, so repeats are rare.
- **Add your own:** drop another `*.json` pack (same schema, with an optional `group` field) into `StreamingAssets/Questions/` and it loads automatically.

---

## 9. Controls

| Input | Action |
|---|---|
| Mouse | Everything |
| **1 2 3 4** or **A B C D** | Answer during a question |
| **Esc** | Open or close Settings, or go back from the profile screen |
| **Enter** | Submit the name or room code |

---

## 10. Developer tools
- **Trivia Slop menu** in the Unity Editor:
  1. Import TMP Essentials
  2. Setup Project (fonts, player settings, camera)
  3. Build Windows (Development)
- **DevBot** command-line bots for multiplayer testing (§5).
- The whole UI is built in C# at runtime, so the scene only needs a camera, and every layout value lives in code.

---

## 11. Not built yet (ideas for next steps)
- Steamworks integration: store page, friend invites, achievements (for example "Catch fire 10 times").
- Reconnecting a dropped player into a running game, and moving the game to a new host if the host leaves.
- Original questions written in your own voice, with joke wrong answers.
- Picture and audio rounds using original assets.
- Real music and sound effects in place of the synthesized placeholders, plus an AudioMixer.
- Mobile builds (Android and iOS) and touch-tuned layouts.
- Accessibility options: text size, reduced motion, colorblind-safe answer shapes.
