# The branches waiting to be tried

**Done, 31 December 2026: the six are in `main`, built and tested. Kept for what to look at by hand.**

For whoever's Claude picks this up on a PC that can build the game. Written 31 December 2026 by Levi's Claude, on a PC with **no .NET and no Godot**.

**(As it was written:) None of what's below had been built or run.** It was written, and read over against the source. Expect compile errors first. None of it is in `main`, which still has v0.6.0's code. Don't merge a branch until it has been built, tested and played, and Levi has said so.

| Branch | Comes off | What it is | Its own test |
|---|---|---|---|
| `sinking-cars` | `main` | A car driven into the river sinks and leaves him swimming, where it used to go back on the road | `--foyle` (step 7 is new) |
| `fast-travel` | `main` | Eugene's taxi: F (R / RB) on the big map, to a town he has been in already, for a fare, and the clock moves on | `--travel` |
| `chavs` | `main` | Four grown chavs on Letterkenny's Main Street who sell cocaine: he runs and punches twice as fast for a while, and the screen pounds like a heart | `--chavs` |
| `dermie` | `main` | Dermie's house in St Johnston to go into, and his job of breaking Noah out of the barracks | `--jobs=jailbreak`, `--rooms` |
| `online` | `main` | Playing over the internet: one hosts, up to seven join with a code | `--online` |
| `split-one` | `online` | Split screen in the one copy of the game, stage 1 | `--halves` |
| `split-screen` | `online` | Split screen as a second copy of the game. **Put aside:** `split-one` took its place. Kept in case that doesn't work. Never merge both | `--splittest` |

## Trying one
1. `git fetch origin`, then `git switch <branch>`. This file is only in `main`: `git show origin/main:BRANCHES.md` reads it from any branch.
2. `dotnet build`. Mend what the compiler says on that branch, and push it.
3. Open the project in Godot once. It makes a `.uid` file for each new `.cs` file: **commit those**.
4. Its own test: `$GODOT --path . --headless --fixed-fps 60 -- --travel` (or whichever). Then the older ones: `--rooms`, `--jobs` and so on. `tools/check.sh`, on the branch `check`, runs those.
5. Play it, and look at a picture of it.
6. Say in STATUS.md what was found.

STATUS.md on `sinking-cars`, `chavs`, `online`, `split-one` and `split-screen` says more about each. `fast-travel` and `dermie` have only what's here.

## The order
`sinking-cars`, `fast-travel`, `chavs`, `dermie`, `online`, then `split-one`, which has `online` in it already. The small ones first. Merge one, build and test, then the next.

Every pair was tried in git without being merged. `dermie` goes in cleanly with all of them. The rest touch in these places, so keep both sides:

| | Conflicts in |
|---|---|
| `sinking-cars` with `fast-travel` | `Jack.cs` (the first line of `Climb`) |
| `sinking-cars` with `chavs` | `Main.cs`, MESSAGES.md |
| `sinking-cars` with `online` or `split-one` | `Main.cs`, `Hud.cs`, MESSAGES.md |
| `fast-travel` with `chavs`, `online` or `split-one` | `Parts.cs` |
| `chavs` with `online` or `split-one` | `Main.cs`, MESSAGES.md |

The notes put in `main` with this file may add a conflict in STATUS.md, IDEAS.md or MESSAGES.md.

## What to look at in each
- **`fast-travel`** (`src/Taxi.cs`, `src/TaxiTest.cs`). The fare is 4 euro and 1.20 a kilometre. Refused with stars, in a job, on the water, or with drums or salmon. His own car comes too if it's by him. A game saved before it starts with no towns been in, so the list is empty till he has gone to some. Look at the hint along the bottom of the big map on a narrow screen. The ground-has-loaded test counts game time, so it could fail on a slow PC with nothing wrong.
- **`chavs`** (`src/Chavs.cs`, `src/ChavsTest.cs`). Levi's own two lines ("Dyou ever ride a doll on coke") are the first talk he hears on foot, said again till he has heard the end. Look at the tracksuits, the ground they stand on, and whether the pounding is too much.
- **`dermie`** (`src/Dermie.cs`, `src/DermieRoom.cs`). The green house with the board fence, put over the middle one of a terrace of three. Dermie is Dezzie's son, and Noah is Dermie's, and is twenty-two. The job comes up after "pension": lift the keys, open the second cell, pick Noah up outside, lose the guards, bring him home, 200 euro. Look at whether the new front hides the old one, whether the porch and gutter stick through, whether he can get in at the gate, and whether Noah is seen in the cell on a second go after failing.
- **`split-one`**. Player 2 walks, drives and rides along, and that's all: no fighting, health, guards, money, jobs, doors, boats or swimming yet. He's warned at 200 m from player 1 and brought back at 280 m, and waits while player 1 is indoors. Windows, water, trees and grass are drawn for where player 1 is. Stages 2 to 4 wait until Levi has played stage 1. Changed since its first push: the scope and the speech bubbles should keep to player 1's half at any size of window.
- **`online`**. The internet code needs the host's router to open a port (UPnP). It has never been tried between two houses.
