# Butterfly Garden

A 2D garden puzzle game for Unity 6 (URP 2D). Portrait, mobile-first, playable with mouse or touch.

Open `Assets/Scenes/SampleScene.unity` and press Play. The single `GameRoot` object builds the whole game at runtime: services, camera, painted backdrop, board and UI.

## The puzzle

Each butterfly faces one direction. Tap it and it flies straight ahead, cell by cell:

| It meets | Result |
|---|---|
| A flower of its own color with room | Lands. The move succeeds. |
| A flower that is **full** | Flies right over it (the flower has bloomed open). |
| A breeze tile | Turns to the breeze direction and keeps flying. |
| Any other flower, a waiting butterfly, a stone, a hedge, the garden edge | Stops and returns. Nothing changes. |
| A vine of color C | Blocked until some flower of color C is full. |

Because a full flower opens a path, **the order of moves decides where later butterflies end up**. A wrong order can strand a butterfly (it flies past every flower into a hedge), so some gardens have real dead ends to plan around. Level 7 ("Open Petals") teaches this on purpose.

The rules live in one place: `Assets/Scripts/Core/Puzzle/Rules.cs`.

## Modules

All game logic is plain C# in `Assets/Scripts/Core` (assembly `ButterflyGarden.Core`), with no rendering code, so it can be unit-tested.

| Module | File(s) |
|---|---|
| Puzzle model and rules | `Core/Puzzle/Board.cs`, `PuzzleState.cs`, `Rules.cs`, `LevelDefinition.cs` |
| Solver and validation | `Core/Puzzle/Solver.cs` (exact DFS + dead-state memo), `LevelAnalyzer.cs` |
| Difficulty rating | `LevelAnalyzer.cs` → `DifficultyModel` |
| Procedural generator | `Core/Levels/LevelGenerator.cs`, `LayoutTemplates.cs` |
| Hand-designed levels 1–10 | `Core/Levels/IntroLevels.cs` |
| Progression curve | `Core/Levels/Progression.cs` |
| Seed management and level access | `Core/Levels/LevelProvider.cs` |
| Persistence | `Core/Meta/GameData.cs`, `SaveSystem.cs` |
| Gem economy and transaction log | `Core/Meta/Wallet.cs`, `EconomyConfig.cs` |
| Boosters | `Core/Meta/BoosterService.cs`, `Core/Session/GameSession.cs` |
| Daily rewards and daily challenge | `Core/Meta/DailyRewards.cs` |
| Achievements | `Core/Meta/Achievements.cs` |
| Cosmetics | `Core/Meta/Cosmetics.cs` |
| Level progress and stars | `Core/Meta/ProgressService.cs` |

The Unity side is in `Assets/Scripts/Game`: `GameRoot` (composition), `GameController` (flow, input, boosters), `View/*` (board, butterflies, flowers, backdrop), `UI/*` (all screens, built in code with uGUI), `Audio/AudioManager` (synthesized sound), `Art/*` (procedural painter).

## How levels are made

* **Levels 1–10** are hand-designed tutorials. Each introduces one idea: tapping, direction, order, stones, chains, capacity, bloomed flowers, breeze, and two mixes.
* **Level 11 onwards** are generated. There is no final level.
  1. `Progression.SpecFor(n)` picks the board size, butterfly count, colors, flower capacities, obstacles, layout templates and a target difficulty for level *n*.
  2. `LevelGenerator` builds the puzzle **backwards from the solved state**. It takes butterflies out of full flowers one at a time and places each where, at that moment of the forward game, its flight ends exactly in that flower. The reversed placement order is a guaranteed solution. Butterflies placed later in this backward process sit on the paths of earlier ones, which creates ordering dependencies.
  3. `LevelAnalyzer` re-checks every candidate with the **independent solver** and measures it: random-play failure rate, blocking chains, bloom flights, branching and search effort.
  4. `LevelProvider` generates several candidates from seeds derived from the level number and keeps the one closest to the target difficulty. It penalizes overshoot more than undershoot, so there are no spikes.
  5. If generation ever failed, a verified fallback (a mirrored and recolored tutorial garden) is used, so the player is never given an unsolvable puzzle. In testing (levels 1–200 plus spot checks up to 10,000), no fallback was needed.
* **Seeds**: level *n* always comes from `SeedFor(n, attempt)`, so it is identical on every run. The save also stores each reached level's seed and, for recent levels, its full JSON, so a level restores exactly after restarting the app.
* **Curve**: logarithmic growth. A new mechanic arrives in an easier level; levels ending in 1 and 6 (from 21 on) are lighter "breather" levels; every 10th is a milestone; every 25th is a challenge with bonus gems. Butterfly count plateaus around 20, and later variety comes from layouts and mechanic mixes.
* `Butterfly Garden → Write Level Report (1-200)` writes `Docs/level_report.csv` with every metric.

Measured averages (current build):

| Levels | Avg difficulty | Avg butterflies | Random-play failure |
|---|---|---|---|
| 1–10 | 2.6 | 3.7 | 2% |
| 11–30 | 4.4 | 6.1 | 4% |
| 31–60 | 6.2 | 8.0 | 10% |
| 61–100 | 7.6 | 10.0 | 10% |
| 101–150 | 8.7 | 11.5 | 15% |
| 151–200 | 9.8 | 13.4 | 16% |

## Economy (configurable)

Edit `Assets/Resources/Config/economy.json`. Defaults:

* First clear of a level: 10 gems; every 10th level +25; every 50th +100; challenge levels +30.
* Daily challenge: 40 gems, once per date.
* Seven-day gift cycle: 20 / 25 + Hint / 35 / 40 + Reveal / 50 + cosmetic / 60 + Clear Stone / 100 + Assist. Missing days never resets the cycle.
* Boosters: Hint 25, Reveal 50, Clear Stone 40, Assist 60. Three free undos per garden, then 10 gems each. Restart is always free.
* Welcome gift: 50 gems, 3 Hints, 2 Reveals, 1 Clear Stone, 2 Assists.
* Achievements pay one-time gems. Cosmetic wings and flowers cost 120–500 gems.

Safety rules:

* Every grant carries an idempotency key (`level:12`, `daily:2026-10-28`, `ach:levels_10`), so a reward can never be paid twice, whether through double taps, replays or reloads.
* Balances never go negative.
* Gems are only spent after the player confirms the price.
* A booster is validated **before** charging. If it can't help (dead end, no safe route, no stones), nothing is charged.
* No energy, no timers, no ads, no purchases, no account. Every level is solvable without boosters.

## Boosters

* **Hint**: highlights a butterfly whose move keeps the puzzle solvable, plus its target flower. It never suggests a dead-end move. In a dead end it tells you to undo, with no charge.
* **Undo**: restores the full previous state (butterflies, flower fills, move count).
* **Reveal**: draws the full flight of the next verified solution move. "Play this move" is a separate, labelled button.
* **Clear Stone**: removes one stone for the current attempt. Removing a stone only adds legal moves, so a solvable puzzle stays solvable.
* **Butterfly Assist**: guides the chosen butterfly home by playing the shortest sequence of **legal** moves that ends with it landing and keeps the garden solvable. No teleporting.

## Art and audio

All artwork is original and drawn by code (`Art/ArtCatalog.cs`): anti-aliased vector shapes, gradients and outlines, baked to PNGs in `Assets/Resources/Art` by `Butterfly Garden → Bake Art`. Wings and petals are drawn in grayscale and tinted, so one drawing serves all six colors and every cosmetic style. Sound effects and the music loop are synthesized at startup (`Audio/AudioManager.cs`).

## Tests

* **EditMode** (`Assets/Tests/EditMode`, 39 tests): rules, solver, dead-end detection, generation and verification of levels 1–100, distant levels (up to 10,000), seed reproducibility and restore, daily puzzle per date, difficulty bounds, transforms, reward formula, duplicate-reward prevention, negative-balance guards, booster payment and usage, hint safety, assist legality, stone clearing, undo/restart, daily claim limits (reloads, clock rollback, missed days), save/restore consistency, corrupt saves, cosmetics.
* **PlayMode** (`Assets/Tests/PlayMode`, 3 tests): runs the real scene. `AutoPlayer` plays levels 1–20 through the real tap path and UI buttons, exercises every booster including gem payments and an unaffordable refusal, and checks rewards and the save file. Two more tests reload the scene to verify persistence and exact level restore.

Run them from `Window → General → Test Runner`. PlayMode tests use a temporary save file, not your real one.

## Limitations

* **Local saves are not secure.** Progress, gems and boosters are stored in a JSON file in `Application.persistentDataPath`. A player can edit it, and nothing syncs between devices. A cheat-resistant or cross-device economy needs a backend, which this version does not have.
* Daily rewards use the device's local date. Moving the clock **back** cannot earn extra claims. Moving it **forward** can claim early: without a trusted server time there is no way to prevent that.
* The font is Unity's built-in LegacyRuntime font.
* Not yet built and tested on a physical phone. Everything was tested in the Unity Editor at 1080×1920.
