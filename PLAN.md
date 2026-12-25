# Moving Grand Theft St Johnston to Godot

Written 25 December 2026, from the browser game at `9f8e735`. Figures marked *measured* were taken on the target PC. Everything marked *guess* is one.

## The short version

- It's a remake that reuses the map, sounds, rules and numbers. The code that draws things has to be written again.
- **Build one street first (stage 1) and time it.** Carry on only if it passes the test below.
- Use Godot 4.8, C#, and a normal Windows .exe.
- The browser game stays live and untouched the whole time.

## Why move

One frame at 60 a second has 16.7 ms to spend. *Measured* on High, on an i5-10300H, GTX 1650 and 8 GB of memory:

| | Post office | Pub | Lifford |
|---|---|---|---|
| Game rules | 1.7 ms | 1.6 ms | 1.5 ms |
| Processor sending things to be drawn | 6.8 ms | 6.8 ms | 5.2 ms |
| Graphics card | 5.4 ms | 5.3 ms | 4.5 ms |
| Separate things drawn | about 530 | about 610 | about 350 |

These were taken in a small test window. At 1080p, before the last round of optimising, the card took 5 to 9 ms.

So the game fits in 60 frames a second now, without much to spare. The biggest part is the processor sending things to be drawn, all of it on one core in a browser. Godot can spread that work out and does it in compiled code, so it should shrink a lot (*guess*). That room is what bigger crowds, more traffic and better shadows would use.

What a move **won't** do by itself: make the models or textures look better, or fix gameplay.

## Choices

| Choice | Pick | Why |
|---|---|---|
| Engine | Godot 4.8 | Free, light enough for 8 GB. Epic recommends 32 GB for Unreal |
| Language | C# | The rules run every frame for about 135 people and 65 cars. Browsers compile JavaScript to fast code; GDScript is interpreted and could be many times slower at this (*guess*, test it in stage 1). C# also reads more like the code we have. Needs the .NET 10 SDK |
| Renderer | Forward+ | Real lamps at night, which the browser version fakes |
| Units | Metres | The browser game uses 7.5 units to a metre. Divide everything by 7.5 once, on the way in |
| Size of numbers | Normal precision | The map is 11.5 x 18.25 km. Normal numbers are good to about a millimetre there. The special large-world build costs speed and means compiling Godot ourselves |
| Physics | Our own car handling, moved across | It already feels right. Use Godot's physics for bodies, debris and what's solid |

**Watch the scale:** people and cars are drawn about twice life size against the map. Keep that, or every door, road and speed has to change.

## What comes across

| Part | From | How |
|---|---|---|
| Roads, buildings, rivers, land, hills, place names | `maps/foyle.js` (1.8 MB) | Export once to a data file. **As it is** |
| Sounds | `sound/*.mp3`, `clips.js` | **As it is**, with their credits |
| Jobs, prices, weapons, speeds, what people say | `story.js`, `economy.js`, `vehicles.js`, `craft.js` | Numbers and words as they are, code rewritten |
| Garda, traffic, people's days, fighting | `garda.js`, `worldcars.js`, `world.js`, `combat.js` | Translate. Mostly plain sums |
| Car handling | `updateCar` in `index.html` | Translate line by line, and check against the old one |
| Cars, houses, churches, people | `real/`, `people/` | They're made by code, so there are no model files. Export the finished shapes from the running game as .glb files, then use those |
| About 50 graphics effects | `onBeforeCompile` and `ShaderMaterial` | Rewrite. Several (fog, shadows, sky, glow, reflections) come with Godot |
| Menus, map, on-screen display | 2D canvas code | Rebuild with Godot's own |
| Streaming the map in pieces | `game/stream.js` | Rewrite: same 341 m squares, loaded on other cores |

In all it's about 23,600 lines of code, many of them long. The racing maps (Cape Town, Inishyock, Mamore) and split screen stay behind.

## Stages

Each one ends with something to play.

1. **One street.** Carrigans around the post office, exported from the real map: road, houses, hills behind, one car to drive, him on foot, 30 people and 15 cars moving, day and night. Keyboard and controller.
2. **The whole valley.** Every road, building, field and river, streamed in. Drive Killea to Lifford with no loading.
3. **A living town.** Traffic, people's days, all the vehicles, damage, getting in and out, boats and aircraft.
4. **Trouble.** Weapons, blood, Garda and stars, being lifted.
5. **Things to do.** The seven jobs, shops and rooms, money, garage, activities, saving.
6. **Better than before.** What the room was for: bigger crowds, real lamps, better shadows and water.

**Cost** (*guess*): stage 1 is most of one 5-hour limit. Getting to the end of stage 5, where the browser game is now, is 5 to 10 of them.

## The test after stage 1

Same street, same PC, same time of day, 1080p, against the browser game on High:

- [ ] Processor time a frame is **half or less**
- [ ] No pause over 50 ms in a five-minute drive, after the first minute
- [ ] Uses under 2 GB of memory
- [ ] The car feels the same with a controller (you're the judge)
- [ ] It looks at least as good (so are you)

If the first one fails, stop. The browser version is then the better place to spend the time.

## What could go wrong

- **Losing the look.** The style is spread through 50 small effects. Compare pictures from the same spots at every stage.
- **The new version never catching up.** Stop adding to the browser game once stage 2 starts, or do everything twice.
- **Freezes when something first appears.** The browser game had these. In Godot, load each effect behind the loading screen, and test for it from stage 1.
- **Sharing it.** People download a file instead of opening a link, and Windows may warn about an .exe it doesn't know. Phones are a separate job.

## Before stage 1

1. Download Godot 4.8 (.NET version) from godotengine.org, and the .NET 10 SDK from Microsoft.
2. Write the exporter: a page in the browser game's `tools/` that saves the map as data and the models (done as our own packed files, not .glb: STATUS.md says why).
3. Take the comparison pictures and timings from the browser game (`tools/_cost.js`).

## Read more

- [Godot 4.8 released](https://godotengine.org/blog/release)
- [Large world coordinates](https://docs.godotengine.org/en/stable/tutorials/physics/large_world_coordinates.html)
- [What Epic recommends for Unreal](https://dev.epicgames.com/documentation/en-us/unreal-engine/hardware-and-software-specifications-for-unreal-engine)
- How the browser game is put together: `docs/ROAM-API.md` in its repo
