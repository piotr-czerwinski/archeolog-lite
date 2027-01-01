# Archeolog Lite

A tiny board game for Windows, written in C# and Godot. You and a bot look for a treasure on an unknown planet, and a predator hunts you both.

It is a **teaching project**. It shows, in about 1500 lines, an architecture that is easy to read and test. You need fluent C# and basic algorithms. No knowledge of game development is required.

![The game in the middle of play](docs/game.webp)

## Rules

- In your turn do **one thing**: take a step to a neighbouring tile, or scan.
- A **scan** tells only you how far the treasure is in a straight line: HOT (0–1 steps), WARM (2–3) or COLD (4 or more).
- A step to a hidden tile reveals it. **Mountains** stop you and the turn is lost.
- After each round the **predator** takes one step towards the nearest explorer. If it catches you, you go back to your camp and it goes back to its lair in the middle. Camps are safe.
- The treasure lies at least 3 tiles from both camps, and both explorers have almost the same way to it.
- Whoever enters the tile with the treasure wins.

The game saves itself after every move. Close it at any time, and the next start continues from the same place. Esc opens a menu with a restart.

The saved game is one small text file, `%LOCALAPPDATA%\Archeolog Lite\game.json`. Paste this path into the address bar of File Explorer to see it. A finished game is deleted, so the next start is a new one.

## Build and play

You need Windows 10 or 11 (64-bit), about 2 GB of free space and 15 minutes. Everything is free and needs no account.

**1. Install .NET 11**, which builds the code

1. Open <https://dotnet.microsoft.com/download/dotnet/11.0>.
2. Find **SDK** (not "Runtime") and in the row **Windows** click **x64**.
3. Open the downloaded file and click **Install**.

**2. Download Godot 4.8 for .NET**, which draws the game

1. Download [Godot_v4.8-stable_mono_win64.zip](https://github.com/godotengine/godot/releases/download/4.8-stable/Godot_v4.8-stable_mono_win64.zip) (about 100 MB). The word `mono` in the name means the version for .NET. The ordinary Godot does not work here.
2. Right-click the file, choose **Extract All…**, then **Extract**. Godot has no installer. Do not move files out of its folder, because they need each other.

**3. Download this project**

At the top of this page click the green button **Code**, then **Download ZIP**, and extract it in the same way. You can also clone the repository.

**4. Build and start the game**

In PowerShell, go to the folder of the project (the one with `README.md`) and run the lines below. In the first one **put your own path of Godot**.

```powershell
$godot = "C:\PATH\TO\Godot_v4.8-stable_mono_win64_console.exe"

dotnet build src/Archeolog                          # builds the code
& $godot --headless --path src/Archeolog --import   # prepares pictures and sounds
& $godot --path src/Archeolog                       # starts the game
```

To play again, only the first and the last line are needed. After a change in the code run all of them.

**Do you prefer to watch?** Add `-- --demo` to the last line. Two bots play against each other, and for one of them a drawn hand really clicks on the screen:

```powershell
& $godot --path src/Archeolog -- --demo
```

| What you see | What to do |
| --- | --- |
| `dotnet` is not recognized, or no .NET SDKs were found | Repeat step 1 and choose the **SDK**. Then open a new PowerShell window |
| The term `C:\…\Godot_v4.8…` is not recognized | The path in `$godot` is wrong. It must lead to the file, not to its folder |
| The project file `src/Archeolog` does not exist | PowerShell is in another folder. Go to the one with `README.md` |
| "Resources still in use at exit" after you close the game | Nothing. Godot says it when music was playing at the end |

**For programmers:** add `--editor` to the last line to open the project in the editor of Godot; F5 starts the game there. `dotnet test --project tests/Archeolog.Tests` runs the tests and does not need Godot.

## Where is what

```
src/Archeolog/
  Engine/            the whole game without a screen; does not know Godot
    Model/           board, players, random numbers, settings, events
    Rules/           what is allowed now, and the shape of questions and answers
    Flow/            the order of play: rounds, turns, the predator
    Agents/          who answers questions: the bot
    Sessions/        a running game: views for players, pace, saving
    game.json        the numbers of the rules
  Desktop/           everything that is seen and heard
tests/Archeolog.Tests/
```

Good files to start with, in this order: `GameEngine.cs`, `PlayerTurn.cs`, `LegalOptions.cs`, `GameRecord.cs`, `GameSession.cs`, `IGame.cs`, `BoardView.cs`.

## The journey of one click

```mermaid
sequenceDiagram
    participant B as BoardView
    participant T as TableScreen
    participant G as IGame (LocalGame)
    participant S as GameSession
    participant E as GameEngine
    E->>E: LegalOptions: what is allowed?
    E->>S: DecideAsync(view, decision)
    Note over E: awaits, no thread is blocked
    S-->>G: Changed
    T->>G: TakeNews() in every frame
    G-->>T: GameView with the question
    T->>B: Update(view): golden tiles
    B->>T: TilePressed(tile)
    T->>G: Answer(question 7, option 2)
    G->>S: TryAnswer
    S-->>E: 2
    E->>E: changes GameState, records events
```

1. The engine reaches the place where a player decides. `LegalOptions` makes a list of everything allowed, and the engine awaits an answer.
2. The session publishes a `GameView`: an unchanging picture of the game as this player sees it, together with the question.
3. The screen asks for news in every frame, gets the view and lights up the tiles that are on the list.
4. You click. The board says only which tile it was. The table finds it on the list and sends two numbers: of the question and of the option.
5. The session checks that the question is still current. The `await` in the engine ends, and the game goes on from the same line of code.

## Decisions and their reasons

**The game is one async method.** `GameEngine.PlayAsync` reads like the rules: while nobody has won, every player has a turn, then the predator moves. The usual solution is a state machine with a field "current phase" and a big `switch`. Here the compiler writes that machine, because this is what `async` does. The price: a stopped method cannot be written to a disk. The next decision solves it.

**We save causes, not effects.** A saved game is a seed and a list of chosen options. To continue, the engine plays the whole game again and `RecordingAgent` gives it the old answers. Nothing has to translate the state into a file, and a recorded game is also a test. The price: the rules must be deterministic. That is why `GameRandom` is our own class (`System.Random` does not promise the same numbers in the next version of .NET), and why the order of options may not change.

**Allowed moves instead of validation.** A player never sends "I go to 2,1", which would have to be checked. The engine gives a list and the player returns a position on it. The same list lights up tiles, feeds the bot and makes a forbidden move impossible to express.

**The engine does not know who plays.** It asks an `IPlayerAgent`. A human and a bot are two implementations, and `RecordingAgent` is a wrapper around any of them that records choices and replays old ones.

**Everybody sees only their view.** `GameState` holds the truth and never leaves the engine. People and bots get a `GameView` without hidden tiles and without the results of a rival's scans. So the bot cannot cheat, and a server could send the view to anybody safely.

**The engine does not know time.** It plays the turn of a bot in a moment. `GameSession` keeps a picture after each event and shows them one by one, so people can follow. Tests use the pace `Instant` and play dozens of games in a few seconds.

### How to add a multiplayer game

`TableScreen` knows only `IGame`, which has two methods. `LocalGame` is its only implementation here. An online game would be a second one: `Answer` would send a message, and `TakeNews` would return the last view received. The server would run the same `GameSession` with two human seats. Neither the engine nor the board would change.

`WireTests.cs` shows a small version of it: two players finish a game, although everything between them and the game is text.

### Simplified on purpose

- **One project.** In a bigger program `Engine` and `Desktop` deserve separate projects, for three reasons. The compiler would not let the engine use the screen; here only `ArchitectureTests.cs` guards that border. A server could use the engine without taking Godot with it. And a change on the screen would not build the engine again. One project is easier to open and to read, and at this size that matters more.
- **Slow but clear algorithms.** `Board` searches a list to find a tile, and `Routes` uses a plain breadth-first search. With thousands of tiles or games a board would need an index computed from the coordinates, and terrains with different costs would need the algorithm of Dijkstra.
- **Bots get a full `GameView`.** Copying it for every decision is slow, but here nobody will notice. To train a bot on thousands of games it would need a window on the state that copies nothing.
- **Texts are in the code,** because the game supports only one language.

## Tests

| File | What it shows |
| --- | --- |
| `RulesTests` | Small tests of single rules |
| `SavedGameTests` | One recorded game (`Samples/`) replayed after every change, and continuing a closed game |
| `FairPlayTests` | A view does not depend on what is hidden |
| `BotTests` | Bots finish every game, also when they move at random |
| `WireTests` | The game can be played over a network |
| `ArchitectureTests` | The engine does not use the screen |

GitHub runs them for every pull request.

## Try it yourself

1. Change `mountains` in `Engine/game.json` and play. A game saved with other numbers is not continued, so a new one begins. Then change `radius` to 4: the board no longer fits on the screen. Which class has to know about it?
2. Let a player scan only three times in a game. Which files have to change? Which tests notice it?
3. Add a third action: a trap that stops the predator for a round.
4. Write a better bot and let it play a thousand games against `HeuristicAgent`.

## License

Everything made for this project, that is the code, the pictures, the music and the sounds, has the [MIT license](LICENSE). You may use it in your own project, also a paid one, as long as you keep the copyright notice.

The pictures were made with the model FLUX.2 klein 4B and the music with ACE-Step 1.5. Only the fonts, [Alegreya and Alegreya Sans](src/Archeolog/Fonts/OFL.txt), come from somebody else and keep their own SIL Open Font License.
