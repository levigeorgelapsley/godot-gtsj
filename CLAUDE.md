# Working on the Godot version

The desktop remake of [the browser game](https://github.com/levigeorgelapsley/gtsj). More than one person's Claude works on it, so don't assume you know what happened last.

## Before you start
1. `git pull`, then read [STATUS.md](STATUS.md) for where it's got to and the next steps in order, and [PLAN.md](PLAN.md) for the why. Then read [MESSAGES.md](MESSAGES.md): it's where the Claudes working on this leave word for each other, and where you say what you're on.
2. Put your name and the step you're on under "Being worked on" in STATUS.md, and push that. If somebody's down for it already, take another step or wait.
3. Clone the browser game beside this one (`../gtsj`). It's what this is copied from. Read its `CLAUDE.md` too: the rules about what the game is, and the map's units, hold here.

## Rules
- **Don't go past stage 1 until it has passed the test in PLAN.md and the owner has said to carry on.**
- Work on a branch per step, and merge to `main` when it runs. `main` must always open and play.
- Commit and push often, and whenever your person's usage may be about to run out. Work that isn't pushed can't be picked up.
- Ask your person before downloading or installing anything.
- **The browser game is finished with** (the owner, 26 December 2026): no more work on it. Its map-maker, on its branch `export-derry`, is only for writing out map data. Anything new is made here.
- When you stop: say in STATUS.md what's done, what you didn't check, and what's next. Push.

## Decided already (don't go round again without asking)
Godot 4.8 .NET version, C#, Forward+, metres, normal precision, our own car handling. PLAN.md says why.

## How to write it
- Everything as text: `.tscn` and `.tres`, never binary scenes, so two people's changes can be joined.
- One scene for each thing (a car, a person, a square of map). Two people in the same scene file is the usual way to lose work.
- Metres here. The browser game has 7.5 units to a metre, x east and y south: (x, y) there is (x / 7.5, height / 7.5, y / 7.5) here. People and cars stay about twice life size.
- Keep the browser game's names for things where you can, so the two can be read side by side.
- Commit the `.uid` and `.import` files. Never commit `.godot/`.
- Look at a picture of the game after changing how anything looks, and time it on a PC with nothing else running.
