# Where things are

## Being worked on
Nobody.

The owner asked for these next (26 December 2026), **one at a time, each finished, merged and pushed before the next is begun**:

1. ~~Finish stage 2~~ (done)
2. ~~A first-person view~~ (done)
3. ~~Better textures, more realism~~ (done)
4. ~~More gruesome violence~~ (done, with the fighting it needed)
5. ~~Derry, the middle of the city~~ (done. The outer estates are not begun)
6. ~~No invisible walls, nobody stuck on a house, Garda and stars, a map on the screen, a better display, plants seen from further off~~ (done, 26 December 2026)

## To run it
Double-click `play.bat`. It wants Godot 4.8 (.NET) in `../godot-tools/godot/` and the .NET 10 SDK in `../godot-tools/dotnet/` (unzipped there, nothing installed). `env.sh` in that folder sets the same up for a Git Bash window: `export DOTNET_ROOT=(that dotnet folder)`, put it on PATH, `GODOT=(the _console.exe)`.

Keys: W A S D, shift to run or boost, space for the handbrake, F in and out of a car, V his own eyes or behind him, left click to hit or fire, right click to aim, Q fists or shotgun, R to load, N day or night, G graphics (low, medium, high, ultra), F11 window, Tab the big map, F1 the keys, Esc stops the game and lets the mouse go (Esc again quits, a click carries on). Controller (`src/Pad.cs`): whichever was touched last; the help on screen changes to its names. Top button in and out, bottom to run or handbrake, RT or left button to hit or fire, LT to aim, right button to boost or load, RB fists or shotgun, LB the big map, right stick pressed for the view, Back for day or night, up on the cross for graphics, Start stops the game and shows all this (Back then quits).

Tests, after `dotnet build`:
- `$GODOT --path . --headless -- --check`: the map's counts, and the car against the browser game's recorded drive
- `$GODOT --path . --disable-vsync -- --play`: presses the keys itself: walks at a wall, gets in, drives, gets out
- `$GODOT --path . --headless --fixed-fps 60 -- --pad`: every stick and button of a controller, pretended. Tried 26 December 2026 with a PDP Faceoff (Switch) pad plugged in: Godot knows it and its map is by position, but nobody has yet played with it
- `$GODOT --path . --disable-vsync -- --shot=FILE.png --hour=23 [--auto --after=600] [--cam=x,y,z,tx,ty,tz,fov]`: a picture. Also `--q=low|medium|high|ultra`, `--at=x,y,face` (where he stands), `--empty` (his parked car out of the way)
- `$GODOT --path . --disable-vsync --fullscreen -- --bench=300 [--cars=70 --people=87]`: the timing
- The browser game's half (its `export-godot` branch): `SIZE=1920,1080 LONG=340 bash tools/test/t.sh dr "q=high" "return await W.DRIVE(W, 300, 13)"`

**With the PC's screen asleep, Godot stops at the first frame unless it's given `--disable-vsync`** (an empty project does too). On battery, NVIDIA holds it to 30 frames a second: time it plugged in.

## Walls, and people finding their way
- What's bumped into is cut to what's drawn. `data/walls.gz` says which of the browser game's boxes to drop (986 had nothing drawn in them) and which to cut up (1,707). It is written by `--headless -- --walls=make`: **run that again after any new map data**. `--walls` measures it both ways round, and `--oldwalls` plays with the old boxes. Trees are as thick as their trunks. Cars bump at their drawn width.
- `Way()` in `src/Walk.cs` takes somebody on foot round buildings. Use it for anybody new who has to get somewhere. It looks about 60 m; `Foot.Lost` means it found no way.

Measured: straight lines over open ground stopped by something that isn't there, on foot 156 in 13,442 before and 2 now; in a car 344 in 10,692 before and 21 now. Walkers getting nowhere: 19 in 100 before, under 1 in five towns now.

Tests: `--walls`; `--folk --people=60 --cars=40 --mute` (or `--folk=derry`), with `--headless --fixed-fps 60`.

Known: field walls, garden walls and hedges still aren't solid. People walk well out on the road in Derry (11 to 15 in 100 of the time). A car catches on a tight corner now and then.

## The Garda
`src/Garda.cs` (heat, stars, being lifted), `GardaCar.cs`, `GardaFoot.cs`, `GardaTest.cs`; `shaders/beacon`, `beaconhalo`, and the livery in `car.gdshader`.
- `Crime(x, y, bad)` adds heat: more if a guard sees it, less if nobody is near. Five stars, at 2.2, 5.5, 10, 17 and 27; no more than two from one act.
- For 5 s after losing sight of him they know which way he went. Then the search runs down, quicker outside the circle and slower inside it. All the stars go at once. Cars sent out by then go to where he was last seen, not to where he is.
- 6 cars and 10 guards, made once and used over. They come by road from where he can't see, then go straight at him, ram him and box him in. Road blocks from 3 stars, guns from 4.
- Lifted after about 2 s in their hands, or 2.4 s in a car that has all but stopped; out at the nearest of six stations. Beaten to the ground with no guard near, they leave him lying and the stars go.
- Guards can be hurt and killed, and a Garda car can be taken. A quiet patrol goes about when he has no stars.
- They are off in the other tests unless `--stars=N` or `--chase` is given.

Tests: `--chase --hour=13 --mute` with `--headless --fixed-fps 60` (about two minutes; try `--town=derry` and others too). For pictures, `--auto --flee --stars=4`, `--garage=TURN,UP,FAR`, `--blockade=TURN,UP,FAR`.

Known: their cars wedge now and then in tight streets (up to 2 in 100 of the time they are trying to go). Not checked: nobody has listened to the siren.

## The display and the maps
A Donegal roadside: the yellow warning diamond for what's in his hands, the white town sign, the red round of a speed limit for his speed, and a walker's paper map. The lettering is Bahnschrift, which comes with Windows 10 and 11 (Segoe UI or Arial if it's missing).
- `src/Hud.cs` is what's shown and when, drawn again only when it changes. `Say("...")` is a line at the bottom, `Banner("LIFTED", "small words")` big ones with the colour drained out of the picture. The ring on the map is the Garda's own `seekX`, `seekY`, `seekR`.
- `src/MapView.cs` makes the map once, on another thread. The small and big maps draw the same sheets (`shaders/mapink.gdshader`, `mappaper.gdshader`). `src/MapBig.cs` is the big map, the pin, and the way to it by road. `src/Stamp.cs` has the little pictures and the lettering.
- The picture widens on wide screens instead of getting black bars.

Tests: `--hudkeys` (with `--headless --fixed-fps 60`); `--pad` has the map in it too. For pictures: `--hud --shot=... --hudstars=3` and `--hudshow=pause|map|far|way|banner|keys|gun|hurt|caption|load|loading`. `--nohud` hides it.

Known: north's arrow goes behind the clock when he faces south. Look at the first second after touching `MapView`: its paper once covered the screen. Not checked: a 4K screen, a PC without Bahnschrift.

## How far he can see
The browser game's haze hid everything past 560 m, because its country stopped there. Ours doesn't, so the haze is pushed back (`src/Far.cs`) and what stands in it is drawn out to there.

| | Low | Medium | High | Ultra |
|---|---|---|---|---|
| Short grass | none | 115 m | 200 m | 285 m |
| Tall plants | 38 m | 115 m | 200 m | 285 m |
| Round trees, then flat ones for the whole map | 140 m | 200 m | 360 m | 440 m |
| Hedges and stone walls | 0.7 km | 1.2 km | 1.7 km | 2.4 km |
| Haze at its thickest, by day | 0.7 km | 1.1 km | 1.6 km | 2.0 km |
| Sun's shadows | 90 m | 150 m | 320 m | 540 m |

- `src/Grass.cs`: two rings of patches, the outer with fewer, broader tufts. `shaders/meadow.gdshaderinc` gives plants the same light and dark as the field under them: change it and `fields.gdshader` together.
- `src/Valley.cs`: past the squares built in full, "lite" squares hold only their hedges and stone walls. `Quality(q)` has the distances; shaders read them as `g_far`.
- `src/Views.cs`: `--views=FOLDER --shot=no --after=99999999 --q=high,ultra` takes the same ten pictures every time and times the card at each.

**Timed** 26 December 2026 with the walls, Garda, display and far view all in, GTX 1650, plugged in, 1920x1080, alone, `--bench=14 --hour=13` (short: a guide only). None had a frame over 50 ms:

| | Low | High | High, 5 stars | High, Derry | Ultra | Ultra, Derry |
|---|---|---|---|---|---|---|
| Whole frame | 5.3 ms | 8.1 ms | 7.9 ms | 9.8 ms | 14.3 ms | 18.5 ms |
| Worst 1 in 100 | 9.0 ms | 12.3 ms | 11.1 ms | 12.9 ms | 16.9 ms | 25.2 ms |
| Memory | 1.4 GB | 1.4 GB | 1.5 GB | 1.5 GB | 1.5 GB | 1.6 GB |

Known: **Ultra in Derry is under 60 frames a second** on this card. Flat trees throw no shadow; ploughed and stubble fields are plain past the plants. Not checked: how it looks in motion.

**After the join**, two more Claudes read the code and found nine faults, all put right.

**Not checked for all four of the parts above: nobody has played them by hand, nor with a real controller.**

## First person
`src/First.cs`. On foot he sees his own body with the head left off it (`headless` in `person.gdshader`; his shadow keeps it). In a car: a dash, a clock that works, a wheel with his hands on it (class `Cabin`), and `car.gdshader` lines the shell and leaves out the driver moulded into some of the models. Where his eyes are in each car is a table in `Cabin`. The mouse or right stick looks about; at speed his head comes back to the road by itself. It costs no more than the view from behind.

Tests: `--first=TURN,DOWN` (radians) starts him in it, and works with `--play`, `--drive`, `--shot`. `--mine=van` (micra, subaru, tractor) changes the car he has.

Known: the mirrors are plain glass with nothing in them; window edges are ragged close up (the car's picture is too small); his hands are simple shapes. Not checked: a controller.

## Derry
The middle of the city, joined to the valley by the roads from Killea, Carrigans and Newbuildings: the walled city, the quays, both sides of the river, Craigavon Bridge. Names of shops and people are made up. 7549 roads and 26,202 pieces of building in the whole map now, `data/valley` 554 MB.
- `src/City.cs` builds what the map can't say, from the outlines in `data/city.json`: the city walls (1335 m round) and seven gates, the Peace Bridge, the Guildhall's clock tower. Streets are wider here than the real ones, so the walls stop short of them, and a gate on a footpath slides along to where no house blocks it.
- The map itself comes from the browser game's map-maker, its branch `export-derry` (never to be merged there): `tools/bake-map.js`, then `tools/export/valley.sh`, then `--pack=THE .test/out FOLDER` here. The raw downloads (OpenStreetMap, Copernicus) aren't in either repo.

Tests: `--check` also says whether every gate, every street by the walls and the Peace Bridge can be got through. `--drive=derry,57200:-43700`, `--drive=killea,derry`. **`--clicks` needs a window**: with `--headless` there's no mouse to take hold of, and it says 4 WRONG anywhere.

**Timed** 26 December 2026, GTX 1650, 1920x1080, High, alone, gliding: Killea to Derry 8.1 ms a frame, worst 1 in 100 12.6, longest 23.0 (before the walls and bridge were built); through the walled city with them 9.7 ms, worst 1 in 100 12.4, longest 25.5. None over 50 in either. 1.5 GB of memory and 1.3 to 1.4 GB on the card.

Known: he can't get up on top of the walls; the Guildhall is a plain block behind its tower, and the cathedral has no spire; houses on steep hills stand on tall black plinths; grass strips at some road edges; one car in one drive got stuck after hitting somebody and was put back on the road (not seen again in two more). Not checked: walking over the Peace Bridge by the keys (only by the sums), the tops of the walls close up, night away from the Guildhall, low and ultra settings.

Next: the outer estates (Creggan, Shantallow, the rest of the Waterside), if the owner wants them.

## The .exe
`bash export.sh` makes `build/Gtsj` (530 MB, not committed): the whole folder is the game, and it runs with neither Godot nor .NET on the PC. It wants, in `../godot-tools`:
- `templates/windows_release_x86_64.exe` and the debug one, out of Godot's own `Godot_v4.8-stable_mono_export_templates.tpz` (1.2 GB, from the godotengine/godot-builds releases on GitHub).
- `dotnet/packs/Microsoft.NETCore.App.Runtime.win-x64/10.0.16`, the .NET that goes inside. Here it was laid out from `dotnet/shared` so as to download nothing; elsewhere, take `EnableRuntimePackDownload` out of `Gtsj.csproj` and the build fetches it.

**A release build throws lists away early.** Anything made for the engine to read (a Godot `Array`, `Dictionary`, `RD...` thing) must be held till the call is over: use `Give`, `Hold.Texture` and `Hold.Set` in `World.cs`, or `GC.KeepAlive`. Without that the .exe crashed on 4 starts in 24, and the game run from Godot never did. After: none in 60 starts, and 15 whole test runs without an error. **So try the .exe itself, many times over, before giving it to anybody.** It takes the same tests, as `Gtsj.exe --headless -- --play`, with `--log-file FILE` before the `--` to see what it says.

**Tried again** 26 December 2026 with the Garda and the rest in: 74 starts of the .exe, 28 of them drawing, none crashed. If `export.sh` hangs with nothing written, look for a faulty USB drive: Godot asks every drive its name first.

Not checked: another PC. It isn't signed, so Windows may warn about it.

## Sound
The browser game's own recordings (engines, horns, animals, crashes, screams: `SOUND-CREDITS.md`, which must go with the game) in `data/sound.gz`, and noises made up as they're wanted (steps, punches, the shotgun, breath).
- `src/Sound.cs` is the mixer, `sound/sound.js` of the browser game with the browser's half written out as well. It has a thread of its own and works about 55 ms ahead, so slow frames can't be heard. It starts when the loading is over: before that .NET stops everything for a third of a second at a time.
- `src/Noise.cs` is what makes which noise and how loud from where he is: his engine and the five nearest, gears, tyres, wind, water, birds by day, steps, blows, drivers kept waiting. `CarSim.Knock` tells it of crashes.
- H or the left button sounds the horn in a car; M or down on the cross turns it all off and on.

Tests: `--ears` (with `--headless`) tries every recording, the pitch of every engine and forty crashes at once. `--wav=FILE.wav` with any other test, `--headless --fixed-fps 60`, writes down what would have been heard, says how loud it was, and draws it in `FILE.wav.png`. `--mute` keeps it quiet. Any run in a window says at the end how often the sound ran dry: it should be 0.

**Measured** 26 December 2026: 3 to 4 parts in a hundred of one core; never ran dry in four runs in a window, with 37 ms in hand at worst. The frame times weren't measured again: the PC was on battery.

Known: nobody speaks; no rain or thunder, as there's no weather. **Not checked: nobody has listened to it.** It was judged by numbers and pictures, so how loud one thing is against another wants a pair of ears.

**The crash on closing (fixed 26 December 2026).** The .exe could crash as it closed, sound or no sound. The threads that make squares need the main thread to answer what they ask of the graphics side, and it was only waiting for them. `Valley._ExitTree` now goes on answering (`ForceSync`) until they stop, and prints how long that took (6 to 214 ms so far). After the fix: 49 runs of the .exe, 41 without a window and 8 drawing off the screen, and none crashed. "Handle is not initialized" is still logged now and then, and nothing seems to come of it.

Not checked since that fix: `--clicks` and `--play` in a window (they take the mouse, and the PC was in use). Give `--clicks` `--fixed-fps 60`, as it counts frames. Even so it once said "let go, and he lowers it: NO", with the PC in use; not explained.

`export.sh build/Test` makes a second copy, for trying things without touching the one that's played.

## Fighting
Fists and a two-barrelled shotgun. People run, or (four in ten) hit back; they go down, get up again, or don't. A close shot takes off a head, an arm or a lower leg. A car at speed knocks people down, kills them, and carries them along. He has life too: beaten, he lies there and gets up five seconds later on the nearest road. The dead go when nobody is looking, after 45 seconds at the soonest.
- `src/Rag.cs` is the falling (the browser game's `gore-rag.js`: 13 points and 16 sticks). A body starts from the exact pose he was in. It also has the arms: `Reach`, `Fist`.
- `src/Blood.cs` is drops, stains, pools, footprints and lumps (`gore-blood.js`), with `shaders/stain.gdshader` and `meat.gdshader`.
- `src/Fight.cs` is who hits whom, and the tests. Anybody moved by hand gets one of 48 rows in a second small picture of bones (`by_hand` in `person.gdshader`); with none left, he keeps his ordinary pose.
- `person.gdshader` is at the limit of 32 values passed between its two halves. Pack anything new into `v_few` or `k_few`.
- What a body is measured from has to follow it (`Ax`, `Ah`, `Ay`), or the engine takes him to be off the screen.

Tests: `--gore`, `--brawl` and `--clicks` say how they went and quit; add `--fixed-fps 60` before the `--`, and `--town=lifford --empty --hour=13` after. `--pile` times thirty bodies at once (without `--fixed-fps`). `--gore --near=2 --shot=FILE.png --after=420` is a picture of one of them from close by. **Look for `Exception` in what they print**: an error every frame shows up as a slow game.

**Timed** 26 December 2026, as below: Low 3.4 ms, Medium 4.5, High 6.3, Ultra 12.8, so it costs nothing until there is a fight. Thirty bodies in a heap, all kept moving: 9.5 ms on High, longest 29.

Known: a limb can stretch by half for a frame when a car hits; the gun is simple shapes; people driving take no notice. Not checked: a controller; blood on walls by picture.

## Closer to real
Done in the shaders, with nothing downloaded. None of it is in the browser game, so the two no longer match close up, on purpose.
- Short grass is real blades (`Sward` in `src/Grass.cs`, `shaders/sward.gdshader`), on Medium and up. The taller plants are still the browser game's.
- `light.gdshaderinc`: `worn` puts grain, bumps and dirt on plain painted things (kerbs, posts, benches) and on roads and paths; `moss` takes the neon out of greens; `SHINE` is the low-angle shine on hard ground. Shade is less blue by day. `grain` 0 on a material turns the wear off (the inside of the car).
- Trees have light and dark sprays of leaves; fields have patches of colour.
- Headlights are eased on people as they already were on everything else.

**Timed** 26 December 2026, GTX 1650, 1920x1080, alone, `--bench=14` (short: a guide only):

| | Low | Medium | High | Ultra |
|---|---|---|---|---|
| Whole frame | 4.3 ms | 4.5 ms | 6.3 ms | 13.5 ms |
| Graphics card | 3.2 ms | 3.9 ms | 5.8 ms | 12.9 ms |

No frame over 50 ms in any. Low, Medium and Ultra are slower than in the older table further down, which was timed on the stage 1 street. How much of that is the looks and how much the bigger map was not measured.

Known: a tuft or two still comes up at the edge of a path where a lane meets a road; bales and lamp posts still have few sides. Not checked: a person close up in headlights, by picture.

## Stage 2: the whole valley
All of it is there and loads as he goes: 2109 squares of 341 m, Killea to Lifford and Strabane. It starts in about 4 seconds.

- [x] Every road, building, field, hedge, tree, wall and river, and the baked light, near him; hills, far houses and 97,000 far trees beyond, always up
- [x] Grass and flowers underfoot, the same plants in the same places as the browser game
- [x] The Foyle: waves, reflections, foam at the edge. Into it, and he's fished out onto the nearest road
- [x] Traffic and walkers go with him, a town's name comes up as he enters it
- [x] The drive, Killea to Lifford by the roads, in traffic, in six legs one after another (19 km, 12 minutes): arrived every time, never put back on the road, never a frame with nothing under him. Two games ran at once, so its timings (8 frames over 50 ms, 84 at worst) are not a fair test. Those long frames were mostly .NET tidying memory, since cut: on one stretch, alone, the longest went from 55 ms to 25

**Timed** 26 December 2026, GTX 1650, 1920x1080, High, nothing else running, along the road from Killea to Lifford at about 860 km/h, which is far harder on the loading than any car (`--fly=1800`):

| | |
|---|---|
| Whole frame | 6.0 ms, worst 1 in 100 7.8 ms, longest 26 ms, none over 50 |
| Processor | 2.0 ms (loading included) |
| Graphics card | 5.3 ms |
| Memory | 1.75 GB, and 0.78 GB on the card |
| Ground missing under him | never; the nearest unloaded square was 515 m off |

Tests: `--drive=killea,lifford` drives it for real (any two towns, or `x:y` for a place; `--fly=1800` glides instead; it says if there was ever nothing under him, and how often he had to be put back on the road). `--town=strabane` starts him in a town. `--above` makes the heights in `--cam` count from the ground.

How it works: `src/Packer.cs` squeezes what the browser game's `tools/export/valley.sh` wrote (750 MB) into `data/valley` (554 MB with Derry, a file for each column of squares), `data/mats.gz` and `data/base.gz`. `src/Valley.cs` reads squares back on two threads, handing the graphics card so much a frame and no more. `src/Feel.cs` has the browser game's exact sums for ground, roads, walls and water. `src/Grass.cs` is `growth.js`.

Known: the van still parts from the browser game's recorded drive after a few walls (5 m at worst; the polo 0.6 m). No weather.

Not checked: a controller, `valley.sh` run from start to finish (its parts were), a PC other than this one.

## Stage 1, step by step
- [x] **1. Set up.** Opens and runs, and there is an .exe (above).
- [x] **2. Export the map.** 3958 roads and 10242 buildings, the same as the browser game.
- [x] **3. Export the models.** Five cars, him, nine other people, everything standing within 600 m. Not as .glb: see below.
- [x] **4. The street.** Compared by eye from the same spot, noon and eleven at night.
- [x] **5. Him on foot.** Walks at 58 and runs at 122, as the browser game; no frame inside a wall in the `--play` test. **The controller has not been tried with a real one.**
- [ ] **6. The car.** Same keys for ten seconds from a standstill, through several walls: **the polo ends 4 cm from the browser game's** (1.8 m at the worst moment on the way). **The van ends 2.3 m off**: it's exact for three seconds, then parts at a wall. Not run down; the likely cause is that the road's edge here is a grid and not the exact sum.
- [x] **7. Life.** 30 people and 15 cars. With 70 cars they jam.
- [x] **8. Day and night.** Lamps, lit windows with rooms behind them, headlights.
- [x] **9. The test.** Below.

## The test
GTX 1650 laptop, plugged in, 25 December 2026. Five-minute drive about Carrigans at noon, first minute left out (browser 5.8 km, Godot 6.2 km, on High, timed again after the looks were put right).

| | Browser game, High | Godot | Wanted |
|---|---|---|---|
| Processor, a frame | 10.6 ms | **2.1 ms** | half or less |
| The same with the browser game's crowd (70 cars, 87 people), 45 s | 10.6 ms | 3.6 ms (before the new looks) | |
| Processor as Windows counts it, all threads, a frame | about 23.5 ms | 4.0 ms (before the new looks) | |
| Graphics card, a frame | 7.6 ms (had dropped to 1609x838) | 5.0 ms, at 1920x1080 | |
| Longest frame | 398 ms, two over 50 | 38 ms, none over 50 | none over 50 |
| Memory | 2.0 GB | 1.1 GB | under 2 GB |
| Car feels the same with a controller | | | **the owner says** |
| Looks at least as good | | | **the owner says** |

Not quite like for like: the browser game was also running its shops, jobs, guards, animals and sound, and loading the valley as it drove, and it ran in a hidden window. The Godot street has none of those and is all loaded at the start. So expect the gap to narrow as things are added.

## How it looks
The owner said the first go did not look as good, and it did not. Put right on 25 December 2026 by standing both games at the same five spots:
- The browser game finishes its picture in ways that had not come across: contrast and colour, a tint for the hour, haze and low mist, dark corners, glow. Now in `src/Look.cs` with `shaders/look.glsl` and `look_half.glsl`.
- Its baked light (shade at the foot of walls, pools under lamps, light from windows, cloud shade) comes from `data/air.gz`, used by `shaders/light.gdshaderinc`.
- The layers of ground cut through each other; now the top layer wins, by stencil (`Laid` in `World.cs`). Shade under houses was drawn as black slabs. Car glass was speckled. The far hills were cut off.
- He and the cars sank into the bridge: its deck is now in `feel.gz`.

Settings (`Tier` in `Main.cs`), 1920x1080, 22 seconds each:

| | Low | Medium | High | Ultra |
|---|---|---|---|---|
| Whole frame | 3.6 ms | 3.9 ms | 5.8 ms | 11.2 ms |
| Graphics card | 1.8 ms | 3.0 ms | 5.2 ms | 10.6 ms |

Still different from the browser game: the white lines are not worn, the low wall by the phone box comes out lighter, there is no wear in the slates and road up close as on its Ultra, and walkers can go through doorsteps.

## How it's made
- `data/air.gz`, `cars.gz`, `feel.gz`, `map.gz` and `people.gz` come from the browser game's `tools/export/` (branch `export-godot`, `bash tools/export/export.sh`, about two minutes). Our own packed format, read by `src/Pack.cs`, and not .glb as first planned: .glb can't say which layer of ground lies on which, or which windows are lit.
- The world is in the browser game's units under one node scaled to metres, so numbers can be copied over as they are.
- `src/World.cs` makes the materials, `Feel.cs` is ground, road edge and walls, `CarSim.cs` is `updateCar`, `Traffic.cs` how traffic drives, `People.cs` the walkers (the graphics card moves their bones), `Main.cs` the loop, cameras and keys, `Watch.cs` says where it's stuck if a frame takes over two seconds.
- `shaders/` are the browser game's own, turned into Godot's.

## Missing, on purpose, or known
- No weather, nobody talks.

## Done
- 25 December 2026: the plan, then stage 1, then the looks and the settings.
- 26 December 2026: stage 2, the whole valley; the first-person view; grass, wear, shade and trees; fighting and gore; the .exe; the middle of Derry; the controller; the sound.
- 26 December 2026, later: the walls, the Garda, the display and maps, and seeing further. Four Claudes on four branches, then joined.
