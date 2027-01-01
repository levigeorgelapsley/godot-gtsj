# Where things are

## Being worked on
**Levi's Claude, 1 January 2027: v0.7.2 is built but NOT out yet.** Everything Levi asked for is in `main`: parked cars, calling the car, the south side of Letterkenny, Sergeant Blitman, and Loucifer, Veil and A KINDNESS. Two reviews of it found 13 things, all mended. The .exe was exported from 9fe0444 into `build/Gtsj` on Levi's PC (only READ-ME.txt has changed since). **Left to do:** (1) 43 test runs on the .exe are done (`build/t72/a.sum`, `b.sum`): 40 pass. **Three to look into before it goes out:** `--border` (LISMONAGHAN "on the right side": NO, maybe only the test's own list of towns, not proved), `--chase` ("a Garda car got to him": NO; it passed on the branches) and `--jack` ("he's off again": NO, and holding on costs 2.55 s, not half a second; not run since v0.7.1 till now); (2) `build/draw72.sh`, 30 starts that draw; (3) zip `build/Gtsj`, unpack it somewhere else and start it with an older save; (4) tag `v0.7.2` and make the Release with `Gtsj.zip` and `build/notes-v0.7.2.md`, and compare the sha256; (5) put `config/version` up to 0.7.3, and write here what was tried; (6) take away the worktrees wt-lou, wt-veil and wt-sergeant. **Before another `export.sh`:** `export UseSharedCompilation=false`, or it hangs at the end on VBCSCompiler.exe. Nobody has played any of it by hand, or heard the new sounds.

**Levi's Claude, on the PC that can build, 31 December 2026:** all six branches in BRANCHES.md are built, mended, tested and in `main`: sinking cars, Eugene's taxi, the chavs, Dermie's and the jailbreak, playing online, and split screen (`split-one`; `split-screen` isn't used). Now v0.7.0. **Nobody has played any of it by hand yet**, only the tests and pictures.

Levi's Claude, from 30 December 2026, one at a time in this order: (1) ~~why he can't get away from the bailiffs~~ (done, in `main`); (2) ~~Derry's road widths and the buildings they shoved out~~ (done, in `main`); (3) ~~who is about in each town~~ (done, in `main`); (4) ~~the brothel in Letterkenny~~ (done, in `main`); (5) ~~lighting more like GTA's~~ (done, in `main`). Then the roundabouts, and v0.6.0. **Nothing on now.** v0.6.0 is out, with all of that in it, and: he comes back on dry land after he's lifted or killed on a boat, guns from the boat and the jet ski, and the Craigavon Bridge made like the real one, with its bottom deck a road he, the traffic and the police can use (see Derry). Levi picked those five; where better map data could come from is in IDEAS.md. Traffic going round and round, cars through hedges, people further off through the scope and four jobs in Letterkenny are in `main`. (Solid walls and hedges, car doors, hold to aim, and Shun's Polo, boats and eight pints are in `main`.) Salmon poaching is in `main`. Smuggling by river is in too (see Smuggling). Levi's list before that is done and is out as v0.4.0. (28 December 2026). (27 December 2026: guns, rooms, jobs, people in cars, Letterkenny, sounds, vehicles, money, smuggling, businesses, the border, taking a car, street talk and tempers all went into `main` as v0.2.0. `IDEAS.md` has what is wanted next.)

The owner asked for these next (26 December 2026), **one at a time, each finished, merged and pushed before the next is begun**:

1. ~~Finish stage 2~~ (done)
2. ~~A first-person view~~ (done)
3. ~~Better textures, more realism~~ (done)
4. ~~More gruesome violence~~ (done, with the fighting it needed)
5. ~~Derry, the middle of the city~~ (done. The outer estates are not begun)
6. ~~No invisible walls, nobody stuck on a house, Garda and stars, a map on the screen, a better display, plants seen from further off~~ (done, 26 December 2026)
7. Guns, people in the cars, buildings to walk into, jobs, Letterkenny: done, all of it in `main`

What's wanted after that is in [IDEAS.md](IDEAS.md).

## Levi's list, 28 December 2026
**One at a time: each on its own branch, tested, looked at, merged to `main` and pushed before the next is begun.** Levi's own numbers. Ticked here when it's in `main`.

- [x] 1. First person: shooting, reloading, all the hand animations, with no clipping (done)
- [x] 2. St Johnston's tagline: "A land worth fighting for - King James II" (done)
- [x] 3. Dezzie says "it creeps up on ye" when he has alcohol (done)
- [x] 4. Dezzie always insists on two teabags in his tea (done)
- [x] 5. Newtowncunningham mended and in (the friend's Claude, merged before this list was begun)
- [x] 6. Whatever else is asked for in MESSAGES.md and nobody else is on (done)
- [x] 7. Not so busy at night, and no hearses at night (done)
- [x] 8. Far more kinds of people, and people queueing, smoking and so on (done)
- [x] 9. The guards not too hard to get away from (done)
- [x] 10. The dual carriageway to Letterkenny a real dual carriageway (done)
- [x] 11. Day and night changing less suddenly (done)
- [x] 12. The lighting a bit more fitting (done)
- [x] 13. The use button shown as the right of the D-pad, not the word "Right" (done)
- [x] 14. More than one save file, picked at the start (done)
- [x] 15. Seeing further, or simpler plants far off: on Ultra they still pop up while driving (done)
- [x] 16. Swimming in the Foyle, and a few jet skis and boats left about (done)
- [x] 17. Only when all the rest are in: build the .exe and publish it (done: v0.4.0)

## To run it
Double-click `play.bat`. It wants Godot 4.8 (.NET) in `../godot-tools/godot/` and the .NET 10 SDK in `../godot-tools/dotnet/` (unzipped there, nothing installed). `env.sh` in that folder sets the same up for a Git Bash window: `export DOTNET_ROOT=(that dotnet folder)`, put it on PATH, `GODOT=(the _console.exe)`.

Keys: W A S D, shift to run or boost, space for the handbrake, F in and out of a car, V his own eyes or behind him, left click to hit or fire, right click held to aim, Q the next gun, R to load, N day or night, G graphics (low, medium, high, ultra), F11 window, Tab the big map, F1 the keys, Esc stops the game and lets the mouse go (Esc again quits, a click carries on). E talks, buys and goes through doors; Q held is the wheel of guns, and 1 to 9 or the mouse wheel pick one; J with the game stopped is the jobs done. Controller (`src/Pad.cs`): whichever was touched last; the help on screen changes to its names. Top button in and out, bottom to run or handbrake, RT or left button to hit or fire, LT to aim, right button to boost or load, RB the next gun (held, the wheel), LB the big map, right stick pressed for the view, Back for day or night, up on the cross for graphics, right on the cross is E, Start stops the game and shows all this (Back then quits).

Tests, after `dotnet build`:
- `$GODOT --path . --headless -- --check`: the map's counts, and the car against the browser game's recorded drive
- `$GODOT --path . --disable-vsync -- --play`: presses the keys itself: walks at a wall, gets in, drives, gets out
- `$GODOT --path . --headless --fixed-fps 60 -- --pad`: every stick and button of a controller, pretended. Tried 26 December 2026 with a PDP Faceoff (Switch) pad plugged in: Godot knows it and its map is by position, but nobody has yet played with it In a car the left stick steers about 15% sharper since 30 December 2026 (`StickSharp` in `src/Main.cs`: how far the wheel goes round, and how fast); the keys are as they were.
- `$GODOT --path . --disable-vsync -- --shot=FILE.png --hour=23 [--auto --after=600] [--cam=x,y,z,tx,ty,tz,fov]`: a picture. Also `--q=low|medium|high|ultra`, `--at=x,y,face` (where he stands), `--empty` (his parked car out of the way)
- `$GODOT --path . --disable-vsync --fullscreen -- --bench=300 [--cars=70 --people=87]`: the timing
- The browser game's half (its `export-godot` branch): `SIZE=1920,1080 LONG=340 bash tools/test/t.sh dr "q=high" "return await W.DRIVE(W, 300, 13)"`

**With the PC's screen asleep, Godot stops at the first frame unless it's given `--disable-vsync`** (an empty project does too). On battery, NVIDIA holds it to 30 frames a second: time it plugged in.

## Walls, and people finding their way
- What's bumped into is cut to what's drawn. `data/walls.gz` says which of the browser game's boxes to drop (986 had nothing drawn in them) and which to cut up (1,707). It is written by `--headless -- --walls=make`: **run that again after any new map data**. `--walls` measures it both ways round, and `--oldwalls` plays with the old boxes. Trees are as thick as their trunks. Cars bump at their drawn width.
- `Way()` in `src/Walk.cs` takes somebody on foot round buildings. Use it for anybody new who has to get somewhere. It looks about 60 m; `Foot.Lost` means it found no way.

Measured: straight lines over open ground stopped by something that isn't there, on foot 156 in 13,442 before and 2 now; in a car 344 in 10,692 before and 21 now. Walkers getting nowhere: 19 in 100 before, under 1 in five towns now.

Tests: `--walls`; `--folk --people=60 --cars=40 --mute` (or `--folk=derry`), with `--headless --fixed-fps 60`.

**Field walls, garden walls, hedges, fences and gates are solid** (`src/Lows.cs`, 28 December 2026). `data/lows.gz` holds all 494,944 lengths of them, read back out of the drawn shapes by `--headless -- --walls=lows` (22 s). **Run that again after any new map data**; the game says so if it doesn't match.
- Cars stop at all of them but hedges. **A car goes through a hedge** (30 December 2026): it takes up to about a quarter off his speed, by how far he goes in it, and leaves and twigs fly. No gap is left in it. Traffic still keeps clear of them; guards and the cars after him in jobs don't.
- Dezzie climbs over by pushing on into one (0.1 s running, 0.2 s walking, not while aiming). Anybody fighting, chasing or running for their life climbs too; somebody out for a walk goes round, and climbs only if there's no way round.
- Walls and garden walls stop shots below their height. Hedges, fences and gates don't.
- For anything new: `feel.LowNear(x, y)` is how far to the nearest, `LowBetween` whether one's in the road, `w.Legs.Kerb = false` for somebody who'd go over sooner than round.
- **Tests:** `--walls=stop`, `--over`. **Pictures:** `--overpic=FILE.png` (him going over a wall, a hedge and a gate), `--lowpic` with `--shot` (draws them in red as they're felt; `--lowsort=0` to `4` goes to one of that sort with his car run at it), `--nored` without the red, `--lowfar` from the other side. `--nolows` plays without them.
- **Not checked:** nothing driven or walked by hand, and frame time not measured. Guards getting out at a wall, the side he gets out on beside a wall, sheds behind a wall, and bodies on a slope have no test of their own. `--jobs=1/2` still fails now and then on the turnip van, the same with `--nolows`.

**Traffic doesn't go round and round** (`src/Traffic.cs`, 30 December 2026). A car can't turn in less than about 7 m, and drivers were missing corners tighter than that, or going into dead ends and wee closed-off loops, and circling what they'd missed. Now they turn in the road (`Turning`), take the next bit of road once they're past a corner (`Nearer`), and keep out of bits that go nowhere (`Stub`). **Test:** `--spin`, about 30 s: 30 hours of driving round all 15 towns, half of it with cars shoved off the road. 402 went round and round before, between none and 5 after, so it isn't quite gone and the test still says WRONG. It also drives a guard's car on the scraps of lane at the border: one of them stopped the game for good for an hour or two on 30 December (mended). **Not checked:** watched by hand.

Known: the camera goes through hedges; guards see and shoot over them; the drawn gates stay shut. In 2 places of 541,605 a car keeping to its side would touch one (near -139994,-14471). People walk well out on the road in Derry (about 21 in 100 of the time, the same with `--nolows`). A car catches on a tight corner now and then.

## Playing online
`src/Online.cs`, first go, 31 December 2026, in `main`. **Built and run:** `--online` passes, and two real copies on the one PC (`--host`, `--join=127.0.0.1`) saw each other, with the name overhead and the host's hour. **Not tried: two PCs, or over the internet.**

**How it works.** One player is the host, up to seven join. Stop the game (Esc): **O** to be the host, **I** to type in the join code off the host's screen, or an address. The code is the host's address in eight letters, with a check in it, and nothing more: no server is asked, so over the internet it does only what the address would. It's made from the addresses the PC has itself (home network, Tailscale), not the public one: that has a code of its own, once the router has let them in. On a controller: the top button (Y) to be the host, the bottom one (A) to join, and the address is picked off a board of letters with the cross or the left stick (A puts one in, X rubs one out, Start joins, B gives up). Or `--host`, `--join=ADDRESS`, `--name=NAME`. UDP, port 24680. Everybody has to have the same version.

- **The host's people and traffic are everybody's.** His game runs them and says where they are 15 times a second. A joiner within 270 m or so of the host sees those, and his own are put by. More than 370 m from him he gets his own back, as the game only fills the streets round one man, and that man is the host. So two joiners off together, away from the host, see each other but not the same people.
- **Everybody's own:** jobs, money, stars, police, the saved game. The hour is the host's.
- **Players** see each other walk, swim, drive, fall and hold a gun, with a name overhead and a green dot on the maps. They can hurt each other, each other's cars, and the host's people. A joiner can take one of the host's cars, and it's gone off the host's road.
- **The game doesn't stop for the map, a menu or Esc** while anybody's in it with ye. The keys are just let go of.

**Not in it yet:** boats (somebody on one is seen standing on the water), what the host's people are at (they stand or walk, nobody's seen sitting, smoking or boxing), passengers, lifts from each other, a joiner's own police as others see them, doors opening, shooting the driver out of one of the host's cars, jobs together, a list of games to pick from.

**To try, in this order:**
1. `dotnet build`. Send back whatever it says.
2. `$GODOT --path . --headless --fixed-fps 60 -- --online`: a pretend player joins him, then he joins a pretend host.
3. The tests for what was touched, for the game by yerself must be as it was: `--quiet --jack --seats --guns --aim --pad --hudkeys --slots --jobs --folk`.
4. Two of them on the one PC, windowed: `-- --host --name=One` and `-- --join=127.0.0.1 --name=Two`. These use the real saved games, so pick a different one in each.
5. Two PCs in the one house. Windows will ask about the firewall the first time: private networks is enough.
6. Over the internet: the host presses **I** (A on a controller) once he's the host. His router is asked to open UDP 24680 (UPnP, Godot's own `Upnp`), and another join code comes up, for his public address. **Try it from another house, or a phone's hotspot:** from inside the same house the internet code may not work, and that's the router, not the game. It's asked for an hour at a time and again every 25 minutes, and shut when he stops or quits. Some routers will only open it for good, and with those a crash leaves it open till he hosts and stops again, or takes it out on the router's own page. It can't be done if his router has UPnP off or his internet company shares one address out between houses (it says which): then it's Tailscale, or letting the port in by hand. `--online` never asks a router anything, so this has to be tried for real.

`LinkWords` in `Online.cs` goes up by one whenever what's sent changes. Open `src/Online.cs` and `src/OnlineTest.cs` once in Godot and commit the `.uid` files it makes.

## Split screen
`src/Halves.cs` and `src/HalvesHis.cs`, 1 January 2027. **Built and run:** `--halves` passes, without a window and in one; `--halves=NAME` in a window saves pictures and times it: 6.9 ms a frame whole and 10.6 split (1280x720, High, GTX 1650). **Not tried: two people with two real controllers.** It's the one copy of the game; the branch `split-screen` is another way of doing it, and isn't used.

**How to play it.** Stop the game: **K** (or the right button of player 1's controller), then player 2 presses the bottom button on another controller. K again ends it. Player 1 keeps the keyboard, so one controller is enough.

**How it works.** Everything in `Main` that belongs to whoever's playing (`px`, `car`, `cam`, `yaw`, `pad`...) is one man's. Player 2's are kept in `Pal`, and in a second `Main` it holds that never runs and is only a place to keep them. `PalSwap` puts them in place of player 1's while the same code runs for him (`PalTurn`), and takes them out again. **If you add something to `Main` that's one player's own, put its name in `HisOwn` in HalvesHis.cs.** If it's a thing somebody offers him to do, give it a `...Says()` of its own and call that from `HisParts` too. Each view is a `SubViewport` on the one world; the main one draws no 3D while it's split. A `Piece` of the display made while he's changed over is his, and is drawn with him changed over.

- **Player 2 has all that player 1 has:** he opens the door of a car and climbs in, steals one, drives, fires out of the window; fists, every gun, the scope; he's hurt, put down and gets up, burnt and blown up; the guards go for whichever of them did the last thing; he's lifted; he swims and takes boats; his own eyes, map, prompts, lists and banners. His jumper is the colour of wine.
- **Either can ride with the other:** the get-in button at a car the other one's driving. A passenger can fire out of his own window.
- **Shared:** money, stars, the time, the jobs, the flask, and the pin in the map. Either of them can take a job on or do the thing at a spot, but it's player 1 who has to get to places, and it fails if he's lifted or put down. A car either of them drives counts if player 1 is in it.
- **They go indoors together.** When one goes in or out, so does the other, for there's one light and one crowd in a room. Player 2 can only go in if player 1's near, and on foot. Nobody can be pulled out while he has a list up or is at the darts.
- **A list or a map only stops the one who opened it.** Start stops them both.
- **He has to stay about player 1.** At 200 m he's warned, at 280 m he's put back beside him.
- **His guns aren't kept:** he starts with a copy of player 1's, and they're gone when it ends. The save is player 1's.

**What's left out of one man's own eyes is still there for the other** (after v0.7.1). In first person his head and arms, the near shell of the car, himself in the seat, and down a scope all of him, used to go for both of them. Now it goes by whose camera it is: player 1's sees layer 10 and not 11, player 2's the other way about, and `person.gdshader` and `car.gdshader` ask `CAMERA_VISIBLE_LAYERS`. `Eyed` (HalvesHis.cs) moves the gun and the man. Test: `--halves --others`, and `--halves=NAME --others --disable-vsync` in a window for pictures (with vsync it crawls if the window's covered).

**Gore, again** (1 January 2027, `src/Gore.cs`, `src/Squelch.cs`). Wounds are holes now: `Body.Shot` puts one in the skin nearest where it went in, and where it came out; the whole part of `wound_*.w` in `person.gdshader` is how wide (4 mm each), what's over is how far it has soaked. Cloth darkens before it's covered. `Blood.Stump` has skin, fat, bundles of muscle and a snapped bone, and at a neck a spine and a windpipe. A shotgun up close to the belly, if it kills him, opens it (`Spill`). What's cut off pumps in beats and runs down (`Bleeding`), he leaves a smear where he slides, and some of them gurgle. Lumps are muscle, fat, bone or clot.
The wet sounds (squelch, splat, rip, gurgle, spurt, squish) are made when the game starts, not recorded. **Nobody has heard them**: `--gore --look --headless --fixed-fps 60 --wav=FILE.wav` writes them down.
Tests: `--gore --look` headless says how it went; `--gore --look=NAME --fixed-fps 60 --disable-vsync` in a window takes eight pictures. 39 bodies at once: 9.1 to 9.3 ms a frame with it and 9.1 without. Not changed: children can't be hurt at all. Not checked: online, and Low and Medium.

**Known, and left alone:**
- Grass is laid round player 1, so it stops short in player 2's half when he's far off.
- The sound is what player 1 hears. People in the street, and the bouncer in Svetlanas, pass remarks to player 1 only. Somebody player 2 drives into doesn't get out to shout at him.
- Only player 1 rings Eugene's taxi, and changes the graphics, the sound and the hour.
- Online and split screen can't both be on.

**Found on the way, 1 January 2027:** a guard's car that had parked and looked once never let its men out again till they saw him, so the second time he was out on the Peace Bridge nobody came. Mended, and `--cutoff` passes at all four places. `--clicks` wants a window.

Tests: `--halves`, and for the game by yerself: `--pad --hudkeys --jack --seats --quiet --folk --guns --aim --clicks --foyle --jobs=1/2 --jobs=2/2 --online --club --rooms --chase --cutoff --travel --river --poach --chavs`.

**Left to do, if it's wanted:** going as far apart as they like, which means the map, grass, crowd and traffic round two places.

## The Garda
`src/Garda.cs` (heat, stars, being lifted), `GardaCar.cs`, `GardaFoot.cs`, `GardaTest.cs`; `shaders/beacon`, `beaconhalo`, and the livery in `car.gdshader`.
- `Crime(x, y, bad)` adds heat: more if a guard sees it, less if nobody is near. Five stars, at 2.2, 5.5, 10, 17 and 27; no more than two from one act.
- For 5 s after losing sight of him they know which way he went. Then the search runs down, quicker outside the circle and slower inside it. All the stars go at once. Cars sent out by then go to where he was last seen, not to where he is.
- 6 cars and 10 guards, made once and used over. They come by road from where he can't see, then go straight at him, ram him and box him in. Road blocks from 3 stars, guns from 4.
- Lifted after about 2 s in their hands, or 2.4 s in a car that has all but stopped; out at the nearest of six stations. Beaten to the ground with no guard near, they leave him lying and the stars go.
- **Where no car can get to him** (the Peace Bridge, a pier; since 1 January 2027, `src/GardaReach.cs`): the ground is walked outwards from him, a bit each frame, till it comes to roads that join up with the rest. They drive to those, both ends of a bridge, park, get out, and walk in the way it was worked out. A car that can't get to its end in 9 s puts them out where it is, or tries the other end. Test: `--cutoff --hour=13 --mute` with `--headless --fixed-fps 60` (four places; `--cutoff=0` to `3` for one, `--tellall` to follow it, `--noreach` for how it was). They had him in 15 to 45 s.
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
**Derry's roads are as wide as their lanes** (30 December 2026). The map-maker (`tools/bake-map.js`, the browser game's branch `derry-widths`, pushed) went by the sort of road alone, so main roads came out about three times too wide, lay on top of each other and shoved the buildings off their spots or off the map. In the city it now goes by how many lanes a road really has (26 units a lane, never under 40 to 52, one-way 34 to 38; still twice life size like the cars). Road lying inside another road went from 6.1 km to 2.1; buildings that couldn't be fitted from 922 to 439; the middle building is 0.3 m off its real spot, where it was 2, and nine in ten within 6.4 m. Foyleside, the Diamond's store and All Saints are back. Craigavon Bridge was left as it was. No slower: 10.4 ms on the card on High, the same as before.
To do it again: export the eight strips of Derry, `--pack=OUT --old=data --derry --to=NEW` (`src/PackDerry.cs`: it swaps the city's 273 squares and everything in them, and leaves the rest of the valley byte for byte where it can), copy NEW over `data/`, then `--oldwalls --walls=make`, `--walls=lows`, and `--fronts` for the three doors in `RoomFound.cs`. `mats.gz` keeps the old city's field pictures, 18 MB of them, which nothing uses. Checked: `--check --craigavon --decks --border --rooms --ra --jobs --chase --foyle --river --poach --over --walls=stop`, drives in from Killea and out to Newtowncunningham and Strabane. `--seats --town=derry` fails two things about guards getting out, and did before. Not checked: driven by hand.

The middle of the city, joined to the valley by the roads from Killea, Carrigans and Newbuildings: the walled city, the quays, both sides of the river, Craigavon Bridge. Names of shops and people are made up. 7549 roads and 26,202 pieces of building in the whole map now, `data/valley` 554 MB.
- `src/City.cs` builds what the map can't say, from the outlines in `data/city.json`: the city walls (1335 m round) and seven gates, the Peace Bridge, the Guildhall's clock tower. Streets are wider here than the real ones, so the walls stop short of them, and a gate on a footpath slides along to where no house blocks it.
- The map itself comes from the browser game's map-maker, its branch `export-derry` (never to be merged there): `tools/bake-map.js`, then `tools/export/valley.sh`, then `--pack=THE .test/out FOLDER` here. The raw downloads (OpenStreetMap, Copernicus) aren't in either repo.

Tests: `--check` also says whether every gate, every street by the walls and the Peace Bridge can be got through. `--drive=derry,57200:-43700`, `--drive=killea,derry`. **`--clicks` needs a window**: with `--headless` there's no mouse to take hold of, and it says 4 WRONG anywhere.

**Timed** 26 December 2026, GTX 1650, 1920x1080, High, alone, gliding: Killea to Derry 8.1 ms a frame, worst 1 in 100 12.6, longest 23.0 (before the walls and bridge were built); through the walled city with them 9.7 ms, worst 1 in 100 12.4, longest 25.5. None over 50 in either. 1.5 GB of memory and 1.3 to 1.4 GB on the card.

Known: he can't get up on top of the walls; the Guildhall is a plain block behind its tower, and the cathedral has no spire; houses on steep hills stand on tall black plinths; grass strips at some road edges; one car in one drive got stuck after hitting somebody and was put back on the road (not seen again in two more). Not checked: walking over the Peace Bridge by the keys (only by the sums), the tops of the walls close up, night away from the Guildhall, low and ultra settings.

Next: the outer estates (Creggan, Shantallow, the rest of the Waterside), if the owner wants them.

Known: `--jack` passes where it starts (Carrigans road), but started in some other towns (`--town=lifford`, `carrigans`, `letterkenny`) a check or two in it fails, as it did before 30 December: mostly his hands an inch or two off the collar.

**Getting away from the launch** (30 December 2026; the bailiffs and the customs are the same boat, `Patrol.cs`). It could go exactly as fast as his own boat does once his boost is spent, so a chase that wasn't won in 8 seconds might never end. Now it does 290 in a chase and 250 after 25 seconds, to his 324 (408 on boost). It also no longer turns for home with an eye on somebody, which is why the customs sometimes went by him. **Test:** `--poach=flee --goes=8 --skip=0` (and `--skip=8`), 45 s side by side: he got away 11 times in 16 before with one chase never ending, 12 in 16 now with none, nearly all inside 20 s. Two of the other four had the launch alongside him already. **Not checked:** by hand.

**The Craigavon Bridge** (`Craigavon.cs`, 30 December 2026) is built after photographs: two decks, five spans of blue trusses on pairs of round stone piers, plain girders in to the banks, cream lattice railings, footpaths he can walk on, lanterns that light at night. The road and its height are still the map's. The stone arches the map has there are left out as the squares are made (`City.Spare`, called in `Valley.Shape`). It costs about half a millisecond a frame (before the bottom deck; Derry as a whole was 10.6 ms after it, 14-second bench), looked straight at, at 1920x1080 on a GTX 1650.

- `--craigavon` takes the boat under each span and into a pier, and walks him along both footpaths and off the ends. `--craigavon=FOLDER` in a window takes pictures; `--roads` with it lists the roads at both ends, with their heights.
- **The bottom deck is a road** (30 December 2026). In from Foyle Road (the road from Carrigans) or the slip off the quays, out at Duke Street or up the slip to Victoria Road. `src/Levels.cs` has how one road goes over another: `Feel.Ground` gives the height for whoever is asking, and `using var _ = Feel.From(z)` says how high they are. **Anything new that asks about the ground for somebody other than Dezzie should do that**, and carry the height from frame to frame in a `Feel.Hold` (cars and people have one, `Lev`). `Feel.Apart` says two things are on different decks. A `Box` has `On` (everybody, bottom only, top only, river only). The traffic's bottom road is put in by `City.Lower`; the ramps are `Ramps` in `Craigavon.cs`. Only this bridge has it.
- `--decks` tests it: a car over each deck both ways and in off the quays, two cars at one spot on different decks, shots, him on foot, the traffic left to itself, and the police coming to him along the bottom. `--decks=FOLDER` in a window takes pictures. **Not checked:** played by hand, a controller, Low and Medium.
- At each end a stretch of the road's edge has no railing, where other roads come in beside it. It was so before.
- The stairs at the Waterside aren't made.

## Parked cars, and calling his own
`src/Kerbs.cs`, 1 January 2027 (Levi's ask).
- **Parked cars.** Eight at most within reach of him (`ParkMost`), in at the kerb beside houses, never put down or taken away in sight. F lifts one; three in ten have an alarm, which the guards may hear. One he has lifted and left goes back to being parked somewhere else once he's well away.
- **Calling the car.** C, or the left stick pressed in. A cousin of Eugene's drives it round by the road from out of sight, pulls in, gets out and walks off: 14 to 30 seconds. He won't with the guards after Dezzie, on a job, indoors, in the water, or with drums in it. If he gets stuck he starts again from nearer, and failing that it's left at the kerb round the corner. Either player can send for it.
- There are no parked cars in the tests but `--parked`, or with `--parked=on` beside another. Somebody who has joined a game online doesn't see them.

**Tests:** `--parked`, and `--parked --send` (sent for in six towns). `--jobs=1/2 2/2 --chase --halves --purse --travel --brawl --jack` were run with `--parked=on` too. No dearer that could be measured (Letterkenny 11.4 ms with, 11.3 without). **Not checked:** played by hand, online.

## Letterkenny

**Four jobs** (30 December 2026, `src/JobList.cs`), by themselves: the bigger story is Levi's to say. TWELFTH TIME LUCKY (Goretti, after LAST ORDERS: he sits her grown son's driving test, under 60 and no bumps), THE CARRY-OUT (Caolan), THE GOOD OIL (Sadie), THE LATE JOE (Malachy, after the oil). The three lads in THE CARRY-OUT are teenagers: Levi said there can be, in that one, and the rule is as it was everywhere else. Nothing can hurt them (`Young`, `src/JobFolk.cs`; `--jobs=save` checks it). **Tests:** `--jobs=drivingtest,carryout,goodoil,latejoe`, and with `--real`. **Not checked:** played by hand; whether the driving test is too hard or too easy for a person.
The town, Manorcunningham, and the roads out to them from Lifford and St Johnston, on the end of the valley. The map now goes about 12 km further west.
- `src/PackWest.cs` joins the west map on to the valley (`--headless -- --pack=FOLDER --old=FOLDER`); 58 of the 64 old data files are the same inside as they were. `src/Letterkenny.cs` is what the map can't say: the cathedral with its spire, and the ring of poles at the roundabout.
- The houses stand level with the street in front of them, and run back into the hill.
- Past the end of the map he is put back on the road (`OffTheMap`, in `Wet`). The rooms are past the end of it too, and are let off.
- Two pubs, a chipper, a shop, a bookies and a Garda station there have doors. They are where `--fronts` found a wall that would take one, 100 to 240 m from the main street.

Tests: `--drive=letterkenny,stjohnston`, `--drive=letterkenny,lifford`, `--folk=letterkenny`, `--chase --town=letterkenny`.

**The south side of the town** (1 January 2027, Levi's ask): the estates at Lismonaghan, out past Old Town and The Spires, and the roads round them, down to 2,050 m south of the old middle of the map.
- It's baked by the browser game's map-maker, on its branch `letterkenny-south` (pushed there, never to be merged), and joined on by `src/PackSouth.cs`: `--headless -- --pack=FOLDER --old=data --south --to=NEW`, copy NEW over `data/`, then `--oldwalls --walls=make` and `--walls=lows`. The ground meets the old ground exactly, and nothing more than 80 m north of the old edge has changed. Pictures nothing used any more (110 MB) were left out.
- LISMONAGHAN is a place by itself, with its name on the screen when he comes into it.
- People out walking no longer stop for a rest where a car is waiting on them (`HoldsUp`, `src/Walk.cs`): one stood on the Old Town bridge and held up the road.

Tests: `--check`, `--rooms`, `--chase --town=letterkenny`, `--folk=lismonaghan`, `--drive=` from Lismonaghan to Manorcunningham and to Lifford and from Letterkenny to it, `--nature --talk --brawl --chase --chavs --travel --jobs=1/2 --jobs=2/2`. **Not checked:** timed there, or played by hand.

**Sergeant Blitman** (`src/Blitman.cs`, 1 January 2027, Levi's ask): over the guards in the area, behind the counter in the barracks in Letterkenny. He's Jewish, and it's ordinary things that show it: the kippah, the mezuzah on his door, the menorah on his desk, the challah, home afore sundown on a Friday. The jokes are about the job and never about that; keep it so. He's on the radio, and at five stars he comes out himself, unarmed. St Johnston and Lifford keep Sergeant Biscuit. Test: `--blitman`.

**Loucifer, Veil and A KINDNESS** (1 January 2027, Levi's ask). Nobody in it is anybody real.
- **Loucifer** (`src/Loucifer.cs`) stands across the road from the cathedral. He's as good as Satan, and never played for a laugh. He doesn't breathe; nobody sees him turn; the street goes quiet near him; his shadow has horns and he hasn't; his eyes are lit after dark; nothing hurts him, and if he's driven at he isn't there. Once the job's done he's seen some nights a good way down the road, anywhere, and gone when he's gone to. Test: `--lou`, and `--lou=face`, `full`, `shadow` with `--shot`.
- **Veil** (`src/Veil.cs`, `VeilBody.cs`, `VeilRoom.cs`) lies on a mattress in his house at Lismonaghan (`veils`), in the dark, among every can he ever emptied. Once he's dead he's dead for good, and it's saved. Test: `--veil`.
- **The job** (`kindness` in `src/JobList.cs`, open after THE PENSION RUN): the pillow is held down for 13 seconds (`Smothers`), by either player, and let go of, it goes back. Test: `--jobs=kindness`.

**The roundabouts** (`src/Rounds.cs`, 30 December 2026; Levi's ask). `data/rounds.json` has every one on the map with its ring and its one-way slips, out of the raw OpenStreetMap downloads (`tools/rounds.pl` writes it). Traffic used to go both ways round all of them; now it goes clockwise, and in and out by the right slip (`Roundabouts.Turn`, on top of `Two.Wrong` in `Dual.cs`), and so does the way to his pin. The Polestar, the Dry Arch and the Manor one (OpenStreetMap calls it Pluck) are laid out as well: a kerbed, mown middle that a car can mount (`Feel.Mound`), low islands between in and out, lanes, yield lines and signs, chevrons. The middles of the last two were ploughed fields. At the Dry Arch are the two steel railway workers on their stone arch, made from what's written about them and not from a photograph. What stands on the Manor one couldn't be found out, so it's shrubs and flowers. People don't walk round the middles. **Test:** `--rounds` (`--headless --fixed-fps 60`). **Not checked:** driven by hand. Drivers don't yield to who's on it already, only to who's in front of them. The other 35 aren't laid out, only made one way.

**Timed with all five parts joined**, 27 December 2026, GTX 1650, 1920x1080, High, `--bench=14 --hour=13`, no other copy of the game running (short: a guide only). None had a frame over 50 ms:

| | Whole frame | Worst 1 in 100 | Longest | Graphics card |
|---|---|---|---|---|
| Carrigans | 9.9 ms | 14.2 | 20 | 7.8 |
| Derry | 10.2 ms | 14.3 | 39 | 9.3 |
| Letterkenny | 10.6 ms | 14.9 | 25 | 9.6 |

About 1.9 GB of memory and 2.1 GB on the card. The longest frames are .NET tidying memory.

**The join**: every test there is was run on it and passes: `--jobs=1/2`, `--jobs=2/2`, `--rooms`, `--guns`, `--seats` (and in Derry with 40 cars), `--pad`, `--hudkeys`, `--brawl`, `--gore`, `--chase` (and in Letterkenny), `--folk`, `--check`, `--walls`, and three long drives. Not checked: anybody playing it by hand, a real controller, how it sounds, Low, Medium and Ultra.

## Guns

Eleven things to carry besides his fists: the good hurl, the slash hook, the wee pistol, Granda's revolver, the sawn-off, the auld shotgun, the pump-action, the rattler (SMG), the assault rifle, the deer rifle with a scope, and petrol bombs. He starts with his fists and the auld shotgun.

**Using them.** Q or RB for the next one; hold it for the wheel, and the world slows down. The mouse wheel and 1 to 9 pick too. R loads (B on the controller). In a car, what fits goes out the window: Q changes it and the right stick looks round. The sign at the bottom right shows what's in his hand, what's in it and what's in his pocket.

**Aim help and every gun at once** (27 December 2026, `src/Aim.cs`; `--aim` tries it all).
- **Aim help is for the controller only.** Pulling the left trigger swings the aim onto the nearest person he can see, within about 20 degrees of the middle; anybody fighting him, or the guards when they're after him, comes before a passer-by. After that it goes along with them, and the stick goes at about half speed over them. A hard push of the stick breaks it. Not through the scope, indoors, or from a car (which has the wee bit of help it always had). Houses, walls, trees and cars hide people from it.
- **Turning it off:** right on the cross while the game's stopped. It's on the card, and it's saved. Off, it also stops the old help that bent shots towards people on foot.
- Not checked: how it feels with a real controller in somebody's hands. The numbers to change are at the top of `HelpAim`: .34 how wide it looks, 12 how fast it swings, .55 how much slower the stick goes.

**How it works.** `Armoury.cs` has the numbers and makes every model in code. `Guns.cs` is carrying, picking, firing, loading, the poses, the scope and the car window. `Burn.cs` is where a shot lands, cars (smoke, then fire, then up she goes, then a burnt-out car nobody can drive), petrol and explosions. `GunWheel.cs` is the wheel, sign, cross and scope. `Lying.cs` is what lies about (105 things, all 12 towns, back after three minutes) and what guards drop. `Reek.cs` draws smoke, sparks, flames, marks and bits, each kind in one go. Guards fire the same SMG through `TheirShot`. What he carries is saved as `keeps["guns"]`.

Smoke is drawn twice: the second pass (`smokehaze`) writes how much shows through into the picture's alpha, and `look.glsl` thins the haze by that. Without it smoke in front of a far hill gets the hill's haze.

**Down the scope he sees people further off** (`src/Glass.cs`, 30 December 2026). By eye the crowd is kept within 280 m and people in cars within 118 m. With the scope up, up to 34 others are put out where it's pointed, 200 to 680 m off, on streets he has a clear line to; far cars have somebody at the wheel (to 640 m); and the plainer shapes come in as many times further off as the scope makes things nearer. Nobody comes or goes in the glass. They're gone 8 s after he puts it down. The streets are looked over a few at a time from when he has the rifle in his hands, so there's no hitch. Costs about 0.4 ms a frame. **Test:** `--glass`. Picture: `--glasspic=X,Y,TURN,UP`; `--noglass` is without it, `--glasstime` times it. **Not checked:** by hand.

**Tests.** `--guns` (headless, fixed fps, about a minute): all as it should be. Pictures: `--gunpic=ID,TURN,UP,FAR,HOW` (add `--first=0,0` for his own eyes), `--gunscene=fire|cars|boom|lying|wheel|scope|window|marks`, `--gunsheet=FILE,HOW,TURN,UP,FAR,WIDE`.

**Known.** `--chase` now and then says "lifted when he stops: NO". Run at 11 different frame rates, the game with the guns and the game before them each failed 2, so it isn't the guns. One picture run crashed once (exit 139) and never again in 15 tries. Aiming the assault rifle in first person, his sleeve covers a lot of the lower left.

**Not checked.** Played by hand, a real controller, how it sounds, frame time in a window while things burn, start-up time, a release build.

## People in the cars
Everybody driving is really there: hands on a wheel that turns, a look about now and then, and somebody with them in about four cars in ten. Guards in the Garda cars, a farmer in the tractor, him in his own. Parked cars are empty.
- `src/Seats.cs`: who is in what (`Car.In`), and the bodies. A pool of 26, more made if wanted, is shared by the cars within 118 m; the car carries them. Where they sit and how big they are under each roof is the table `Seating`.
- `src/SeatPose.cs`: 15 ways of sitting, worked out once at load and put on the end of the bones picture. Somebody sat costs what a walker does and uses none of the 48 hand-moved rows.
- `src/SeatsOut.cs`: out of the car, and why. F drags the driver out and the rest run. A shot can kill whoever is behind the glass; with the driver dead the car rolls to a stop. Shooting makes them speed off, or get out and run, and they walk back if the car is untouched. Crashes stun them or put them through the windscreen. After a bump he may get out and look for EUR 20 (the use key; with a controller, get out of the car to him first). An abandoned car goes back into the traffic once it is out of sight (`Orphans`).
- For the rest of the game: `PutIn(car, kind)`, `TakeOut`, `HitRider(car, from, way, hurt, his)`, `OnFire(car)`, `Blown(car)`, `Evict`, `Bail`, `Empty(car)`. In a car that is neither his nor anybody's, the first one put in drives it. `Car.Kept` keeps a job's car from being tidied away.
- To see them from behind, the polo and micra have a tinted sunroof over the front seats (`sunroof` in `car.gdshader`, set in `CarModel.cs`). It was nearly the whole roof, and so clear that it looked as if the roof was off (made smaller and darker 27 December 2026). And and seat backs in the polo, micra and subaru are let down (`LowSeats`). Car glass is clearer from the front and more of a mirror from the side.
- `Offer()` only works from inside `PartsOn`. Made any earlier in the frame (from `Folk`, say) it is wiped before anybody sees it.

Tests: `--seats` with `--headless --fixed-fps 60`, about a minute; try it with `--town=derry --cars=40` too. `--seatpic=SORT,TURN,UP,FAR` with `--shot` is a picture of one from close by; put `;` between several for one sheet (sorts: polo, micra, subaru, van, tractor, garda, his). `--noseats` leaves them all out, to time it without.

Timed 26 December 2026 in Derry with 40 cars, other copies running: no difference to be seen with and without. Not timed again since the roof glass was changed.

Known: nobody can be seen from behind in the van; only its front two seats are drawn; guards from behind are mostly dark backs; people blown up in a car look unburnt. Not checked: the .exe with this in, a clean timing, a real controller, Low, Medium and Ultra by picture.

## Buildings he can walk into
Twenty-three: seven pubs, three chippers, three shops, three bookies, three Garda stations, the post office, the bingo, the gun shop and his own house. E or right on the cross at the door, in and out.
- The insides stand by themselves far north of the map and high above it (`Feel.RoomY`, `RoomZ`), with a floor and walls of their own, so walking, fighting, blood and shooting go in there as they do in the street. `Street()` is where he is as far as the town is concerned: before the door. The town stays loaded round that.
- `src/RoomSets.cs` has the table of places (`Places`: id, kind, name, town, near where, style, colours) and what's in each. **To add one, add a line.** The game finds a wall for it, or `--headless -- --fronts` prints the best walls to paste into `RoomFound.cs`, having looked at what's really drawn.
- `Rooms.cs` is the door, the light and the camera in there. `RoomFit.cs` furniture, `RoomKit.cs` shapes, `RoomStuff.cs` wood, tiles and carpet, `RoomArt.cs` every sign and picture (one sheet, drawn once), `RoomFront.cs` the fronts in the street, `RoomFolk.cs` who's in and what they say, `RoomLaw.cs` the guards, `RoomPlay.cs` prices, drink, tills, darts, race, bingo, bed, `RoomMenu.cs` the list. `shaders/room`, `roomglass`.
- For other parts: `Menu(title, list)` (the picking does the `Spend`), `StandIn(id, kind, place)` and `Unstand`, `RoomSpot(id, place)`, `IsIndoors`, `RoomFloor`, `GoIn`, `GoOut`, `Chat(who, words, seconds)`, the event `Slept`.
- Guards: one star, they wait at the door. Two or more, and if they saw him go in or he does more in there, up to four come in, and when those are dead another lot, till there's nobody left to send. He isn't let off while they know which door it is. If nobody saw, it blows over. A till is empty for five hours of the game after.

**The Wee Cannon is made of photographs** (`Photo` in `src/RoomPhoto.cs`; `textures/SOURCES.md` says whose, all CC0): `K.Photo = G.Photo = true` in a room is all that asks for them. 15 units to the metre in there (people are twice life size): bricks 7.5 cm a course, boards 16.7, floor tiles 22.2, 8.2 dots a cm on everything. The shapes are untouched. The other rooms are still worked out in `RoomStuff.cs`. Its taps are made in Blender by a script (`tools/pub-taps.py` writes `data/pub-taps.gz`; nobody needs Blender unless they change them), its badges and beer mats by `tools/pub-prints.mjs`. So are the lamps, the frames, the clock and the telly (`tools/pub-walls.py`, `data/pub-walls.gz`); what's in the frames is four views of Donegal (`tools/pub-wall-art.mjs`), and the match is 64 pictures out of Blender (`tools/pub-telly.py`). Its windows, fireplace and ashtrays are `tools/pub-hearth.py` (`data/pub-hearth.gz`); the street through the glass is a picture 10 metres off that moves as you do (`tools/pub-street.py`, `tools/pub-panes.mjs`), and the flames were burnt in Blender (`tools/pub-fire.py`, `shaders/pubfire.gdshader`). `--rooms` measures what's on the walls in there: nothing may be over a lamp, or over anything else. Its bottles and glasses are turned from real measurements in cm (`src/RoomBar.cs`), and drawn in four goes: `pubglass` bends what is behind, `pubdrink` is what is in them, `pubtint` the colour of the glass, `pubshine` the light on it.

Tests: `--rooms` with `--headless --fixed-fps 60` (a minute or two). Pictures: `--in=pub_derry --shot=... [--act=bar|darts|arrows|race|book|bandit|rob|raid|panic] [--eye=x,h,z,tx,th,tz,fov]`, `--front=pub_derry` (add `--walk` for his own camera), and all of it in one go: `--roomtour=FOLDER --shot=no --after=99999999 [--only=home,guns] [--hours=13,23] [--what=in,front]`.

**Timed** 26 December 2026, GTX 1650, 1920x1080, High, in the Strabane pub of an evening, others perhaps running: 9.6 ms a frame, worst 1 in 100 13.0, longest 16.3. It adds about 0.2 s to the loading.

Known: the lamps' shadows of a full pub are the dear part; every front is a shop front, his own house too; a lamp post before the gun shop; whoever serves is alive again if he goes out and back in; the pool table is only to look at. Not checked: nobody has played it by hand or listened to it; a real controller; the .exe; Low, Medium and Ultra; armed guards shooting indoors.

**Svetlanas** in Letterkenny (`src/Club.cs`; it was the Velvet Turnip till 1 January 2027, when Levi asked for a plain brothel, drab and Serbian, and no strip club): a strip light that's nearly done, lino, plastic chairs in a row and the number being seen to, a stove, a wireless with a slow accordion air (`ClubTune`, made in the code), a saint, a kilim, a calendar off a butcher in Niš, damp, a bucket. Svetlana has the counter (coffee, rakija, ajvar), Ruža does the floors, Vesna minds the three numbered rooms, Dragan's inside and Bogdan's on the door outside. What goes on in the rooms is only ever a black screen, an hour gone and a sad line after it: nothing is shown, and it stays that way. Everybody in it is a grown man or woman, and near enough nine in ten of them are Serbs, whatever the town outside is (Levi, 1 January 2027): the men in the chairs are the seven made for it at the end of `HouseLooks`, with now and then a local (`Grown`). It's to be bleak and nothing else: no jokes in it, nobody glamorous, and an hour in a room does him no good at all. In the code and the saves it's still `club`, so old saves work. Bogdan won't let him in with a gun out, with the guards after him, blind drunk or barred. Hitting somebody or standing about with a gun out brings Dragan, who puts him out, and he's barred till the next day (kept in the saved game as `club`). Now and then a customer takes a set against him, and Dragan ends it after a bit. The wireless is hardly heard from the street. Signs for it filled the sheet all the signs are painted on, so that's 4608 high now, not 4096: look for "no room on the sheet" after adding signs. `--club` tests the lot.

**Dermie's, in St Johnston** (`src/Dermie.cs`, `DermieRoom.cs`, 31 December 2026; Levi's ask): the green house with the board fence, over the middle one of a terrace of three, to go into. His job, `jailbreak`, comes up after "pension": lift the keys, open the second cell, pick Noah up outside, lose the guards, bring him home, 200 euro. Tests: `--jobs=jailbreak`, `--rooms`. Picture: `--front=dermies`. Windows of a home show a front room (`Glimpse`), where they had a pub in them.

**Eugene's taxi** (`src/Taxi.cs`, 31 December 2026; Levi's ask): F, or the right shoulder, on the big map, to a town he has been in already. 4 euro and 1.20 a kilometre, and the clock moves on. Not with stars, in a job, on the water, in a car that's sinking, or with drums or salmon. His own car comes if it's by him. Test: `--travel`.

**The chavs on Letterkenny's Main Street** (`src/Chavs.cs`, 31 December 2026; Levi's ask). **Built and run:** `--chavs` passes, and they were looked at on the street. Skitter, Spudgun, Dolly Two-Phones and Big Sovereign, all grown and all made up, stand on the footpath in the gap near the south end of the street, by (-139975, -9071). E buys a bag for 50 euro, on foot only, and not with guards after him, nor after he has hurt one of them.
- **What it does:** he runs and punches twice as fast for 52 s (`FootK`, `FistK`), then goes at three quarters for 14 s. Guns are as they were. `Strides` moves him in short steps, so he can't run through a wall. It goes when he's killed or lifted, and is never saved.
- **What's seen:** `Pound`, after `Sway`: the picture draws in on each beat, the edges redden and it thuds, 90 beats a minute. There's no setting for less of it; `poundK` is how much.
- **Where they stand** is found by `ChavFind` as he comes near: the first place along `MainStreet` with room for all four. They go when he's 350 m off, and one who's killed is back after a minute and a half.

## Jobs
Fourteen jobs that tell a story, from the cut pension to the fight on the Derry quays, and three on the side that can be done over and over (taxi, dinners, a race). Whoever has work stands in the street with a light over them and a yellow mark on both maps (blue: a job on the side). E, or right on the cross, to talk. One to four are open at a time.

`src/Jobs.cs` is how a job goes: a list of steps, each a kind of thing to do (go, ride, use, beat, tail, race, stop, lose, catch, fetch, stay). `JobList.cs` has every job, person, place and word; `JobFolk.cs` the people, foes and cars made for them; `JobHud.cs` what's shown; `JobSave.cs` the save; `JobTest.cs` the test. A new job is one `Add(...)` in `JobList.cs`.

- Said things come one after another at the foot of the screen; Enter, or the left stick pushed in, skips on. What's to be done is a green road sign, top left, with a clock, a count or a bar under it.
- The way there is by road, with the map's own pin. His own pin is put by while a job's on, and put back.
- Botched: a card says why, and E (right on the cross, or the left stick pushed in) goes again from the last step marked `Check`, with 20 seconds more if the clock was already running there. Backspace, or Back on a controller, leaves it.
- Foes are ordinary folk with a `Foe` on them, so fists, shots and cars work. They have fists, hurl, pistol or shotgun, and give up when they've had enough. Fighting them brings no stars while the step has `hush` on.
- A job's cars are in `jcars`; the traffic and the guards leave them alone, and he can't get into one with its driver in it (`JobDriven`). They and its people go when nobody's looking, or at once when it's tried again.
- J (left button) with the game stopped: what ye've done so far. Delete (top button) there starts it all over, and asks twice.
- The save is everything in `keeps`, in `user://gtsj.json`, with the one before it as `.old`. Written after each job, every minute between jobs if anything changed, and on closing. With any test or picture switch nothing is read or written, but for `--save=NAME`.

Tests: `--jobs` with `--headless --fixed-fps 60` plays every job, makes a hames of it once at every place to go again from, and tries the save. `--jobs=1/2` and `--jobs=2/2` can go side by side (two to four minutes each); `--jobs=race,tail` only those; `--jobs=save` the save and the story. `--real` drives every yard of it, `--say` tells where he is, `--slow` tells of slow frames. To look at one: `--job=ID,STEP --shot=... --hud`, or `--job=who:nuala`, `--job=book`, `--job=ID,STEP,fail` or `won`.

Known: 10 to 40 ms in one frame as some steps start; losing the guards after the hold-up can take a few goes; a botched taxi run or round of dinners starts again from the first; no van beside Oonagh; `--chase` missed its patrol car once in three runs. Not checked: a person playing it, a real controller, the .exe, the frame rate in a window with a job going.

**v0.2.0** (27 December 2026), everything joined: 1920x1080, High, GTX 1650, nothing else running: Carrigans 8.3 ms a frame, Derry 10.0, Letterkenny 9.4; the worst 1 in 100 is 13.2. All the tests pass but one, now and then: in `--jobs=1/2` the robot drives the dinner van into walls in Lifford till it spills, usually comes good on the second go, and now and then doesn't. `--jobs=meals` by itself passes. **Nobody has played it by hand.**

## Taking a car, and getting up
**Taking a car** (`src/Jack.cs`, `src/Haul.cs`). F, or Y on the pad: he walks to the door, a hand on the handle, and in over the seat. The same again, or the stick pulled away, and he thinks better of it, up till he's getting in. Whoever's driving stands on the brake, gets hauled out by the collar, kicking (he's a body pinned to Dezzie's hands: `Rag.Pin`), and is thrown down by the back wheel. Some of the hard ones hold on for half a second; F again breaks it. Over 90 units a second he won't try it. Floored in the middle of it, he lets go, and the driver gets back in and away. `InOut()` and `GetIn()` are still instant for everything else that calls them.

**Doors** (`src/Doors.cs`). The front doors of everything but the tractor open and shut, window, mirror and all. They're cut out of the car's own sides as it's loaded, on another thread, by the table `Where` at the top (from where to where along it, half its width, how low, where the window starts); a new vehicle needs a line there or it has none. A shut car is exactly as it was: it only gets its cut body and its two doors when one opens, and gets the old body back when the last one shuts.
- Dezzie opens it by the handle, steps back out of its way and gets in, and it shuts after him; the same coming out, and it's open while he hauls somebody out. Drivers, front passengers and guards open theirs getting out and in. For anybody else: `Opens(car, side, seconds)`, 1 for the driver's side and -1 for the other. It opens only as far as the wall beside it lets it, and shuts if the car's driven off.
- **Test:** `--jack` opens and shuts every sort and checks nothing's left behind. **Pictures:** `--open` with `--seatpic=`.
- **Known:** back doors, van doors and boots don't open; whoever's in the back still just appears beside it. A door can't be hit, knocked off or hidden behind. Nobody reaches out to pull it shut. The army lorry and the big Garda jeep have hardly anything inside them to see. Getting in was looked at in the Polo, inside and out, and hauling out in the Subaru; the rest only standing with their doors open.

**Getting up** (`src/Rise.cs`). Off his face: hands under him, all fours, a knee, up. Off his back: sat up, a knee, up. Everybody does it, Dezzie quicker, and quicker again with the stick pushed. The half-way poses are worked out once for each sort of person from how he stands. `MeDown` is true till Dezzie's on his feet: ask that, not `meRag != null`. `src/Limbs.cs` has the bending and blending of bones that both use.

**Tests:** `--jack` and `--rise` (with `--headless --fixed-fps 60`; `--rise --each` tells about each body). **Pictures:** `--jack=empty|out|haul|dead|sides` with `--sort= --who= --round= --up= --far= --side= --on=`, and `--strip=.5,.7,.9` for several moments on one sheet; `--rise=face|back` with `--who= --round= --far=`.

**Known faults:** Garda cars with guards in them are still taken in an instant. A car hit hard by another in the middle of it is knocked out of his hands. A bag in the driver's hand swings about wildly. Nobody has looked at it in first person, or at Dezzie himself getting up.

## How busy it is, by the hour
`src/Quiet.cs`. All the cars and people are out from 8 or 9 till 6; at half eight in the evening about half; by 11 a quarter; from 1 to 5 one car in seven and one person in ten. The table is `Abroad`. Whoever isn't out is off the map, and goes and comes where he can't see. No hearse or ice cream van from half six in the evening till eight.

**Test:** `--quiet` with `--headless --fixed-fps 60` (half a minute; `--town=derry --cars=40 --people=60` as well).

## Day into night
`src/Dusk.cs`, `shaders/dusk.gdshaderinc`. The sun goes over from east to west and down; three hours of the clock (three minutes) at each end of the day for the light to go or come, with a red sky, lamps, windows and headlights coming on a few at a time, and the moon after it. It was three seconds. What's drawn goes by `shown`, which runs after the clock at two hours a second when N or Back turns it on (about 5 seconds), and at once after a sleep. `nightTo` is still plain day or night, for whoever asks. The sun's place at 1.30 is where it always was.

**Tests:** `--dusk` (headless) steps through a day looking for jumps. `--hourpics=FOLDER,6,13,20.5 --shot=no --after=99999999` takes the same picture at each of those hours. **Timed** on High, 1920x1080, St Johnston, GTX 1650: the card takes 8.9 ms at noon, 10.2 at sunset, 9.7 at night.

**Night, made more like night** (28 December 2026): the moon no longer shines on the roads as if they were ice (`v_shine` in `light.gdshaderinc`), the lamps light the ground near them and not the whole street, the moon isn't so blue, and it's a bit darker all over (exposure 1.75, was 1.9). Day is as it was.

**More like GTA's light** (30 December 2026; Levi's ask). The gold of the evening starts about half five now, not half six: the sun goes amber earlier and stays strong (`Dusk.cs`), and the shade goes cool and blue against it. The grade is warm in the light, cool in the dark and a bit richer (`A[32]` to `A[39]`). Glow round lamps, headlights, neon and shop windows is on for High as well as Ultra (`look.Glow`), a wee bit by day and more at night and indoors (`Look.Hour.Bloom`). Lamps are more orange, with tighter pools; lit walls don't burn white; lights show through haze at night; cars' paint and windows reflect the red sky. A road into a low sun used to burn out white: it's gold now (`light.gdshaderinc`, the `g_sun.y` line). How dark the night is wasn't touched, nor how far the lamps reach.

## Getting away from the guards
Made easier on 28 December 2026 (Levi: they shouldn't be too hard to escape). Their cars were quicker than his, pulled away harder and turned tighter. Now they're a bit slower than the polo till five stars, ease off now and then, box him in only from four stars, see less far (100 to 150 m, it was 173), and forget him in about two thirds of the time. Nobody having seen him yet, they're told where he is for 20 seconds (`Told_`); after that it's 3 seconds from losing sight of him. It takes a guard a bit longer to lift him.

| Stars | Lost them before | Now |
|---|---|---|
| 1 | 4 in 6 | 5 in 6, in about 22 s |
| 2 | 5 in 6, 64 s | 5 in 6, 42 s |
| 3 | 0 in 6 | 4 in 6 (9 in 12 on a longer go), about 1 minute |
| 4 | 0 in 6 | 4 in 6, 53 s |
| 5 | not measured | 1 in 6 |

**Test:** `--escape=STARS --goes=6 --mute` with `--headless --fixed-fps 60`: a plain getaway driver, no boost, short cuts or hiding. **Not checked:** a person trying it.

## Three saved games
`src/Slots.cs`. The loading card asks which of three to play (A and D and Enter, the mouse, or the cross and the bottom button), saying the money, jobs and when it was last played; it can be picked while the valley is still loading. The first is `gtsj.json`, the file there always was, so an older save is game 1 as it stands; the others are `gtsj-2.json` and `gtsj-3.json`. Delete (or the top button) twice throws one out: the file is only renamed, with `.thrown` on the end. With any test or picture switch nothing is asked, and nothing read or written, as before.

**Test:** `--slots` (headless), with files of its own; `--slots=FILE.png [--aspad] [--sure]` is a picture. **Not checked:** by hand, with a real mouse or controller.

## His hands and guns, through his own eyes
Done afresh, 28 December 2026 (branch `viewmodel`; `first-hands` and `friend-hands` are not used). As other first-person games do it: **each gun and the hands on it are one piece that never changes shape**, shown only to him. `src/InHand.cs` moves the piece about (held, walking, running, aiming, kicking, swinging, throwing). It's drawn as if right at his eye (`Z_CLIP_SCALE` in `shaders/inhand.gdshader`), with a width of view of its own, so it goes through no wall. His body's own arms and gun aren't seen while it's up; his shadow keeps them, and the view from behind is as it was.
- **Reloads:** it all goes down out of the picture, is heard being loaded, and comes back up.
- **The hands** are made by `src/HandMaker.cs` into `data/inhand.gz` (4 MB): `--headless -- --grips=make [--only=shotgun,pistol]`, about 8 seconds a hand. The palm is laid where the table `InHands` says, every finger is closed a joint at a time till it touches the gun's real surface, and one skin is made over the lot. **Change a gun's shape in `Armoury.cs` and its hands have to be made again.** To shift a grip, change its line in the table and make that one again.
- **Aiming is for as long as the button is held, and no longer** (Levi, 28 December 2026). The button always was a hold, but any shot from the hip brought the sights up by itself and kept them there for a second after the last one, so they seemed to come and go as they liked. `sightK` is the sights at his eye, and only the button moves it; `aimK` is his arms up, which a shot from the hip still does for whoever sees him from behind. Letting go lowers it at once, even straight after a shot, and brings the gun in from a car window. Tried with real mouse messages from Windows, and in `--clicks` (in a window) and `--inhand`.
- **At the wheel** he has hands made the same way (class `Cabin` in `First.cs`): the wheel slides through them. Out of the car window it's the same piece with one hand.

**Tests and pictures.** `--inhand` (headless) plays every weapon through and measures every frame: no cut end of a sleeve in the picture, nothing cut open before his eye, no jumps, sights in the middle, no second pair of arms. It can't say how it looks. For that: `--griplook=FOLDER --firstonly=shotgun,pump` (from six sides), `--film=FOLDER/x- --firstonly=shotgun [--few]` (every moment), `--carlook=FOLDER`. `--oldhands` is the way it was.

**Looked at:** about 50 moments of every weapon by day, four of them at night, in small and the holding, running and aiming of each big; and another Claude, not told what was fixed, went over them hunting for clipping and found none (it found bent thumbs, hidden sights and a stray flame, since mended). **Not looked at:** in motion, by anybody; indoors; Levi hasn't seen it. **Known:** looking straight down with nothing in his hands shows his body's own arms, with the old loose cuffs. The deer rifle's bolt works itself. When he's sick, getting up or taking a car it's still his body's arms.

## The dual carriageway to Letterkenny
`src/Dual.cs`. The map always had its two sides, 4.2 km of them from the roundabout at the edge of Letterkenny nearly to Manorcunningham, but traffic went both ways on each and there was nothing between. The two are found by their shape when the game starts (`Dual`), and each is one way, keeping left. Drivers have a slow lane and a fast one, go half as fast again on it, and pull out to pass. Between the two, where their tar meets, there's a kerb, grass and a steel barrier, with a gap at every junction and one to turn in now and then; where they're further apart the hedge that was there stays. Lane lines, arrows, and no-entry signs at the ends. His pin's way goes by the right side. The guards may still go up the wrong side after him.

**Tests:** `--dual=drive --cars=24 --people=0 --town=manorcunningham --nojobs` with `--headless --fixed-fps 60`; `--dual` says what was found. `--drive=letterkenny,manorcunningham` and back both arrive, never put back on the road. **Not checked:** driven by hand, at night, timed.

## Plants that don't spring up in front of him
(Levi, 28 December 2026: even on Ultra they popped up near him while driving.) Tall plants were thick only within 77 m, and grew out of the ground between 40 and 77 m while the thinner far ones shrank away. Now (`Quality` in `src/Grass.cs`) there's a third ring of tall plants only, a plant that's up stays up, and each comes in dot by dot over a long stretch (`seen` in `grass.gdshader`), hardly growing at all.

| Tall plants reach | Low | Medium | High | Ultra |
|---|---|---|---|---|
| Thickly, before / now | 38 / 51 m | 38 / 102 m | 64 / 179 m | 77 / 282 m |
| Thinly, before / now | none | 115 / 158 m | 200 / 243 m | 286 / 329 m |

**Timed** along the same road at up to 860 km/h, GTX 1650, 1920x1080: High 8.7 ms a frame (was 8.3), Ultra 16.7 (was 15.8), about the same memory. Round trees still give way to flat ones at 360 m on High and 440 on Ultra. **Not checked:** by a person driving; Low and Medium by picture.

## The river
`src/Foyle.cs`. He wades in, slower as it gets deeper, and past his chest he swims: front crawl, faster on shift or the bottom button till his wind goes, and treading water when he stops. He can't drown, and has nothing in his hands.
- **A car in the river sinks** (`Sinking` in `src/Foyle.cs`; 31 December 2026, Levi's ask: it used to be put back on the road at once). In the shallows the water only drags at her. Past his chest the engine dies, she answers to nothing, and 1.2 seconds later he's out and swimming. Nobody can get into a car that's under (`Sunk`). His own is outside the house again once he's away from it for 8 seconds; a stolen one is gone. Drums in it are lost. If a job needs that car, the job is botched and can be gone back to. Off the edge of the map he's still put back (`Wet` in `Main.cs`), and so is a Garda car in the water.
  **Built and run, in `main`** since 31 December 2026: `--foyle` step 7, and the rest of the tests. Off every jetty the river is 26 to 42 deep in the middle, and a car sinks past 17.5, so there is nowhere by them he can drive across. **To look at by hand:** whether the camera goes under before he is out of it, and whether 1.2 seconds is right.
- **Fifteen jetties** along the Foyle, the Mourne and the Swilly, each with a boat and a jet ski that anybody could take (Carrigans, St Johnston, Porthall, Bready, Lifford, Strabane, Newbuildings, Derry, Letterkenny). They're found by the shape of the river when the game starts (`FoyleMake`), and have a blue sail on both maps. F (or the top button) or E gets on and off; driven like a car, with boost. Off it away from land, he's in the water. One left out goes home when he's well away.
- **The rowing boat** (in `main` since 28 December 2026): one racing single, yellow, under a made-up name, at a low stage of its own beside the jetty nearest St Johnston (`ShellStage`). Real sizes beside him: 8.3 m, 1.6 between the pins, sculls 2.88. `tools/shell-parts.py` builds it in Blender (a few seconds) into `data/shell.gz` and `textures/shell_words.png`; `src/Shell.cs` is the rest. He sits with his back to where he's going. `Rowed` is the boat: a shove while the blades are in, and it runs on between. `Rower` is him: legs, back, arms, and the other way about; the sculls are turned to wherever his hands get to. Forward rows, boost rows harder, steering by itself turns it where it is, back backs it. About 22 km/h. Getting in off the stage he shoves off first (`KickOff`, 2.5 seconds, and he can't row till it's done): one foot in the boat, the other on the boards till that leg's straight. The sculls lie square out with the handles before him from the start, the blades on the water past the stage, and `--foyle` measures that they keep off the boards. The jetties and the stage are solid to all the boats now (`OffDocks` in `src/Foyle.cs`; they went straight through before), and `--foyle` drives each sort at every one of them. Out of the water, or away from any boards, he's just in it. `puddle.gdshader` is what the blades leave. **Checked:** `--foyle` (it has a part for this now, and his hands stay on the sculls), `--jack --purse --rooms` as they should be, `--seats --check` exit 0, pictures by day and by night, under .5 ms a frame while rowing (1920x1080, laptop, two runs). **Not checked:** by hand, under bridges, Low or Medium, a controller.
- **The boat up close** (in `main` since 28 December 2026): a clinker boat, planked and varnished, with a console, an outboard under a made-up name, oars, petrol, a rope and a lifebuoy, in the same four colours. `tools/boat-parts.py` builds it in Blender (about 10 seconds, with the start of `ski-parts.py`) into `data/boat.gz` and `textures/boat_words.png`; `Ski.Boat` reads it; `boat.gdshader` paints it. Past 620 units it's the old plain one. It goes and turns as it did, and is tied up 1.6 units further off. **Checked:** `--foyle --jack --purse` as they should be, `--seats --check` exit 0, pictures by day and by night (the red one only), about .7 ms a frame while driving it (1920x1080, laptop, two runs). **Not checked:** by hand, the other three colours, Low or Medium, a controller.
- **The jet ski up close** (in `main` since 28 December 2026): one of the first stand-up sort, after a photo of a 1980s one, under a made-up name, and the size a real one (2.14 m by .62) would be beside him, but the hull a tenth broader. `tools/ski-parts.py` builds it in Blender (about 10 seconds) into `data/ski.gz` and `textures/ski_words.png`; `src/Ski.cs` reads it; `ski.gdshader` paints the stripes, the words and the drops of water on it. The pole lies down till somebody gets on, and is lifted (`SkiHinge`, `SkiLift` in `Foyle.cs`).
- **What it does to the water** (`Wake` in `Ski.cs`, `wake.gdshader`, `spray.gdshader`): froth round the hull, a trail that spreads and goes out in about 4 seconds, and spray off the sides and the jet. The boat has the same, in its own size. It goes as fast and turns as it did; it sits a little higher, and is tied up a wee bit further off the jetty, as it stood in the planks.
- **Checked:** `--foyle --jack --purse` as they should be, `--seats --check` exit 0; pictures by day, and by night of the shape before this one. About 2 ms a frame while riding (1920x1080, laptop, two runs each way, also the shape before). **Not checked:** by hand, on Low or Medium, with a controller. In a window `--foyle=FOLDER` didn't get on the boat or the ski on our laptop (its F didn't take), on `main` as well; with no window it passes.
- The guards don't come out after him. Nobody else is ever in a boat.
- `Afloat` is asked every frame by Main, before walking: true while he's in the water or on it.

**Joined with the poaching** (28 December 2026): `Craft.Nets` says which boats a net can be worked from (not the jet ski, nor the rowing boat). The salmon lie behind him, he hauls from beside the outboard, and the bailiffs' launch goes round the jetties now that they're solid (`ToDock`). **After pulling this, run Godot once with `--headless --import`,** or the Polo and the boats have no pictures on them.

**Tests:** `--foyle` with `--headless --fixed-fps 60` (add `--jetty=stjohnston`); `--foyle=FOLDER` in a window takes pictures of it all. **Not checked:** by hand, with a controller, what the engine sounds like, night, other settings, timed. **Known:** the spray is only puffs, there's no wake on the water, and a boat can be driven under a bridge but the camera isn't kept out of the piers.

**Guns on the water** (`BoatGun` in `Foyle.cs`, 30 December 2026): any gun from the boat, one-handed ones from the jet ski, none from the rowing boat (he's an oar in each hand). Click or RB fires, right click aims, and he can drive at the same time. `--boatguns` tests it. A pad has no button to aim with out there: LT is the brake. **The bailiffs on the launch can't be shot,** from the water or the land: they aren't `Walker`s.

**Lifted, killed or knocked down on a boat,** he's off it (`Overboard`, `Footing`): he used to come back to the river, still in it. `--foyle` tests it.

## Salmon
`src/Poach.cs`, and `src/Patrol.cs` for the bailiffs. Asked for by Levi, 28 December 2026. The Gaffer stands by the jetty at St Johnston (a fish on both maps) and gives the first net for nothing. In any boat, not a jet ski: E shoots the net, and it runs out behind as he goes across the river; the corks go under as fish hit it; E at either end of it hauls it in over the back, and the fish lie in the boat till they're sold to the Gaffer.
- Two places off every jetty where they lie (`shoals`), and they're seen leaping there. A net near one does nearly twice as well, by night three times as well as by day, and water that's been fished hard has few for a while. A heap of net in the one spot catches nothing (`NetGood`).
- €2.10 a pound, less the more are sold at once; half price after a day of the game, next to nothing after two.
- **The bailiffs** come more often than not, more so the more he's been at it (`wary`, 0 to 100, one off every 45 s). A launch with two men and a lamp goes to about where the net is. They lift a net with nobody beside it, stop and look round with the lamp, and come for him if they see him: 310 off in the dark, 720 in the lamp, 950 by day. Pulled up beside him, there's a list: chance it, slip them something, give them the big one, or go. Caught, he loses net, fish and a fine. Boost is faster than they are. Ashore they don't follow, but if he ran with fish they ring the guards (one star).
- `Patrol` finds its way by squares of water (`Flood`) and knows nothing of salmon: `Launch_` is given who, where, what they'd want him for and what to do then.
- In the save under "poach". An older save has none, and starts without a net.

**Tests:** `--poach` with `--headless --fixed-fps 60` (`--half=1` the fishing, `--half=2` the bailiffs, 20 s each side by side; `--people=8 --cars=4` is quicker); `--poach=FOLDER` in a window for pictures. **Not checked:** by hand, a controller, how it sounds, timed. **Known:** the bailiffs being sent for takes one frame of about 20 ms; they can't be shot; the men are the PSNI officer's shape.

## The people in the street
**Who is about where** (`src/Mix.cs`, `src/CastMore.cs`, 30 December 2026; Levi's ask). `AfricanShare` says how many in a hundred are African in each town: Letterkenny 90 (it was 50 for a few hours; Levi then asked for 90), Derry 10, Strabane and Lifford 5, the other villages 2, the country about 1. Levi can turn those up or down there. Everybody who turns up anywhere is picked by `Local(x, y, ...)`: on foot, in cars, waiting outside places, seen through the scope, and sat in the pubs. Twenty-four new people were made for it, after the first 44: eight women, seven men, four lads, three older women and two older men, with hair, brows and eyes of their own; most in everyday clothes, and three in ten in a kaftan, an agbada, or a wrapper and headtie. Before, by a slip in `Seats.cs`, every woman driving in the whole game was one of the same two, both dark; now they're picked like anybody. The people with names (jobs, counters) are as they were. `--mix` checks the lot; `--cast=FILE.png --from=54` shows the new ones. Not checked: played by hand.


- **44 more sorts of people** (`src/Cast.cs`), so 52 to pick from where there were 8. They're made when the game starts (half a second) out of the ones there were: one's head, another's top, a third's trousers, in other colours, with other hair and skin, fatter and thinner, taller and shorter, and with hats, beards, scarves, backpacks, skirts, hoops and hi-vis of their own. Always the same 44. They count as men, women, lads, farmers and grannies, so all that's said and done by those is said and done by them. `--cast=FILE.png --from=N` draws them in rows. When somebody new comes out for a walk he's never the spit of anybody already about, if it can be helped.
- **They've things to do** (`src/Idle.cs`): a smoke outside the pubs and bookies, a queue at the chippers, the post office and the bingo that shuffles up as the first goes in (and he comes out again), a phone call, a back against the wall with a foot up, two stood talking. It goes by the hour. Those walking by stop for a call or a smoke too. A fright sends them off like anybody else. Whoever has a bag in his right hand smokes with the left.
- They're out of the same people as are walking (38 now, 30 before), 15 at most, and nobody's put there where Dezzie can see it. `--idlers` tests it, `--idlepic=FILE.png --place=pub_derry --hour=21` draws it.
- What it costs: from St Johnston to Carrigans 8.2 ms a frame on the card with 38 people or with 1; half a millisecond on the processor.
- New lines in `src/TalkLines.cs`: `any.smoke` (5) and `any.queue` (6). None of the old ones touched.
- Not looked at: it moving, by a person. The faces are still the same seven underneath.


## His eyes when he runs

`Eyes` in `src/First.cs`: they go with his neck now, as the friend's Claude worked out on `friend-hands`. Before, looking down at a run, he saw into his own collar. `--film=... --firstonly=fists --rungaze=1.2` draws it.

## Drink, and fewer guards
**Drink** (`src/Boke.cs`). Three pints and he falls over now and then when he walks, sooner if he runs; eight (it was four) and he stops, bends over and is sick, twice, which leaves a puddle and sobers him up some. Not in a car, a list, a job's hands or a guard's. It wears off at about two thirds of the speed it did; tay still mends it. `mess` is a second `Blood` in another colour (`sick` in `stain.gdshader`). `Floor(way, false)` puts him down without a cut or "Yer bate".

**The stream** (`src/Gush.cs`, `shaders/gush.gdshader`). A real liquid, run in Blender by `tools/boke.py` (about five minutes; nobody needs it to build the game) and played back: `data/boke.gz` has the skin of it for each 60th of a second. It's read on another thread once he's had three pints. The second heave is the first one the other way round. There's no ground in it: it falls on through, and the game's ground hides the rest, so on a steep slope down it would run out in the air 23 units under his mouth. The bits of dinner, drops, mist, splashes and marks are still the game's own, thrown the same way. `--boke=look` lights it with a flash: `--hour=23 --after=56` and `70` show it best.

**Guards.** One car at one star and two, then 2, 3, 4 (PSNI 2, 2, 3): `Wants` in `Forces.cs`. The first is sent after 9 seconds at one star, down to 3 at five (`Slow` in `Garda.cs`), further off than before, with 5 to 12 seconds between one and the next (`Gaps`).

**Tests.** `--boke` with `--headless --fixed-fps 60`; `--boke=look --shot=FILE --after=170` with `--fixed-fps 60` is a picture. The others were run on it too: `--chase` (Carrigans, Derry, Letterkenny), `--border`, `--border=law`, `--jobs`, `--rise`, `--jack`, `--guns`, `--purse`, `--brawl`, `--gore`, `--talk`, `--nature`, `--smuggle`.

**Known.** `--rooms` says NO to "47 things picked off the lists", and did before this: it hasn't the money to buy the pubs. The dinners job failed once in `--jobs=1/2` and passed the next time, as above.
**On an AMD laptop** (Ryzen 5800U, its own graphics, a 2021 driver) the game crashes as it loads with Vulkan, v0.2.0 as well: it runs out of separate pieces of graphics memory (VkResult -10). With `--rendering-driver d3d12` before the `--` it runs without an error.
**Not checked:** played by hand, how it sounds, first person, a controller.

## Newtowncunningham
The village and the roads round it: the N13 on from where it stopped, the Carrigans road (R237), the R265 and the back roads, so there's a way round from Derry and Carrigans to Letterkenny. 375 more roads (69 km), 1,567 more boxes.
- `src/PackNorth.cs` joins it along the top of the valley and the west: `--headless -- --pack=FOLDER --old=DATA --north --to=OUT`, then copy OUT over `data/`, then `--oldwalls --walls=make`. It takes the place of one block of squares, 29 by 10, and nothing outside it is touched. Its squares are in `data/valley/n42.bin` to `n70.bin`; every other file in `data/valley` but `index.bin` is as it was. The old roads, boxes and traffic points keep their numbers.
- DATA has to be `data/` from before the north was joined on.
- All 14 roads that stopped at the old edge meet the new ones within 0.6 m. The fields over the join are the old ones. The two maps don't agree how high the ground is there (by up to 45 units), so the new is lifted or let down to meet the old and eased over 1280 units, with all that stands on it (`Even` and `Lift`).
- The map-maker's side of it (`bake-map.html?north`, `index.html?map=north`, `VFLDN`) isn't in the browser game's repo yet: it's a patch on its branch `export-letterkenny`.

**Tests.** `--drive=newtowncunningham,carrigans`, `--drive=derry,newtowncunningham`, `--chase --town=newtowncunningham`, `--folk=newtowncunningham`.

**Known.** On `--drive=newtowncunningham,manorcunningham` the robot driver gets there, but stops for good behind somebody standing in the road and is put back on it three times: once on the new N13, twice on the old one by Manorcunningham. The other drives never are. No doors to go in at in the village. The roads stop dead at the block's north and east sides. (At its east edge there was a step of up to 3 m, in fields: that's eased too.) Not checked: played by hand, how long a frame takes there, night.

## The Ra
`src/Ra.cs`. Three knots of three on corners in Derry (`RaCorners`), in the dark and balaclavas, who have their own things to say ("ra" in `TalkLines.cs`) and turn to look at him. Lift a hand to one and all three fight, for 25 seconds after the last blow. Back at their corner once nobody's looking. They fight with their fists and give no jobs. Their `Kin` isn't in `Kins`, so nobody out for a walk is ever one. The look is `force` 2 in `person.gdshader` (`People.Masked`); 3 is the same with a green, white and orange balaclava, which one of them on the quay has. All made up: no real people, and nothing that happened.

**What they wear** (`tools/ra.py`, `data/ra.gz`, `Ras` in `src/People.cs`). Made in Blender round the bodies of the man, the farmer and the lad, with their bones: a ribbed jumper, a wax coat and a hoodie let hang as cloth till they creased, knitted balaclavas (one slot, three holes, one under a hood), gloves. They're `people.Ra`, `+ 1` and `+ 2`, kept after the ones picked at random, as the PSNI officer is. Cloth of this sort is kind 6 in `person.gdshader`; `force` is 2, 2.2 or 2.4 for which corner's colours, and one more for the balaclava in green, white and orange. The script takes under a minute, and nobody needs it to build the game. `--ra=2c` is a close-up. Not timed.

**Tests.** `--ra` with `--headless --fixed-fps 60`; `--ra=0`, `1` or `2` with `--town=derry --shot=FILE --after=150` is a picture of that corner.

**Known.** `--nature --people=44` once said one person hadn't forgotten a shot after half a minute, and passed the next four times. Not checked: played by hand, a crowd of them with the guards about.

## The border, and two lots of police

**The line.** It's in `data/border.json`, in metres, and `src/Border.cs` reads it. `North(x, y)` says which side a spot is on, `ToLine(x, y)` how far off the line it is, `up` whether he's in the North, and `Crossed` is told when he goes over. He has to be 60 units past it to count, so standing on it doesn't flicker. Seven roads go over it (`crossings`), two of them turf tracks. It's on both maps, with a sign each way at the five proper roads, and the round speed sign says mph in the North.

**Two forces.** `src/Forces.cs` has `garda` and `psni`: their stars, words, stations, speeds and how many come. `Here` is the force on his side and `Yon` the other. `stars`, `heat`, `hunted` and the rest always mean the side he's on; what the other lot have on him is put by in `Yon`.
- One or two stars: left behind at the line. Their cars stop at the crossing with the lights going (`Beat.Line`), then go home.
- Three or more: the other side is rung up and has him one star lower.
- Go back and they still want him. It starts to wear off after 90 seconds, then a star every 40. The small GARDA or PSNI row at the top right shows it.
- Done to somebody over the line from this side: kept over there, two stars at the most.
- `Whose(x, y)` says whose business a thing is. Ask it and not `North()` about anything that was done: the rooms are far off the map, so in one of them it goes by the door, and within 60 units of the line it's whoever has him already.
- Lifted, starting a job again or starting over clears both sides (`AllForgiven`). The desk's fine, or being knocked out with no guard near, clears only the side he's on.
- Six Garda cars and ten guards; five PSNI cars, two of them wagons, and eight officers. The PSNI bring guns at three stars, the Garda at four.
- Each keeps to its own roads. Anything new that sends a police car should go through `Ours()` and give `Seek` its force.

**The look.** `garda` in `car.gdshader` is 1 for the Garda, 2 for a PSNI car, 3 for their wagon. `force` in `person.gdshader` makes a guard's clothes green. The PSNI officer is `people.Psni`, kept after the ones picked at random: `people.Kinds` leaves it out, `people.All` has it in.

**Keys.** No new ones.

**Tests.** `--border` (the line, roads and signs), `--border=law` (over it with stars both ways, tills robbed on each side, and being lifted), `--border=kit` (whose cars and clothes), all with `--headless --fixed-fps 60`. For pictures: `--bordersign=NAME,0|1[,TURN,FAR]`, `--garage=TURN,UP,FAR --force=psni|wagon|both`, `--seatpic=psni,...` or `psnivan,...`, and `--hudkept=2` for the small row.

**Known.** `--chase --town=derry` once said "lifted when he stops: NO", the one already known. PSNI cars still have a Donegal number plate..

## The street talks, and people have tempers

**Talk** (src/Talk.cs; the lines are in TalkLines.cs). People out of doors say things in bubbles over their heads: hello, muttering, on the phone, in twos, and about whatever he has just done. Drivers stuck behind him do too. The street hushes while somebody is telling him about a job. A bubble lifted clear of another has a string down to whoever said it. Lines are kept as "sort.occasion", so a new one is just another string in the list (under 60 letters, and not in there already: --talk checks). For voices later: every line goes through Put(), which is the place to play a recording. To make somebody speak: Quip(who, "occasion", odds).

**Tempers** (src/Nature.cs). Everybody is one of twelve sorts, by the hour of the day; the table Kins at the top has each one's courage, temper, nosiness, walk and pocket money. Something happening goes through Startle(), and each decides for himself in Decide(): stare, come over for a look, back off, run, cower, or stand up to him. People indoors, job people and guards are left as they were. Somebody waiting on him for a job no longer runs off because he knocked a person down up the road.

**Keys.** T, or left on the cross (on foot or stopped): bubbles or subtitles, and it's kept. Hold a gun on somebody and the hands go up; stay close and E takes what they have.

**Tests.** --talk, --nature (--people=44 is quicker). --nonature leaves tempers out, to see whether they're to blame for something. --subtitles starts with subtitles. Pictures: --talkpic=crowd, pair, far or car; --naturepic=cower, hands, gawk, bless, bag, square or crowd.

**Known faults.** --folk runs without tempers, so nothing measures people getting stuck against walls while backing off or gawking. Derry's "well out on the road" in --folk swings from about 13 to 21 in 100 by chance, and did much the same with tempers' effect on walking taken out. People north of the border still say "guards"..

## Vehicles, and what colour they are
Nineteen kinds on the road. `src/Showroom.cs` has a line for each: what it's called, worth, load, seats, eye, engine, paints and speed; `Showroom.From` is the colour each model was made in, which is what the shader paints over. To add one, a model in `data/cars*.gz` and a line there.
- `src/Spares.cs` swaps traffic cars he can't see for ones standing by, so a few cars look like many. Long lorries are kept out of the traffic while a job's on: they shook the dinners to bits.
- A long lorry bumps in three parts (`CarSim.Along`), so its tail doesn't go through walls.
- Not painted: the hiace, ice cream van, hearse, ambulance, army lorry and Garda jeep.

**The Polo up close** (28 December 2026, in `main`). Made in Blender; nobody needs it to build the game.
- **Its own sheet,** `textures/polo_colour.png` and `polo_shape.png` (which way each spot leans, how shiny, how shut in), four times as fine as the shared one: `tools/polo-sheet.py`, about two minutes. Lamps, grilles and badge are modelled and lit; the gaps, glass and trim are drawn. It's laid on flat from the side, front and back, by the numbers at the top of that file; what goes round a corner (lamps, bumper lines, the black along the foot) is laid out along a line round the car itself (`ROUND_F`, `ROUND_B`), so it doesn't step where two pictures meet. The bonnet's shut line is drawn on the body by `car.gdshader`.
- **Where the body's own points nearly double up** (`Polo.Smooth`) they're made to face the same way as it loads: reflections broke there. What of the body runs on inside, under the glass, is dark and not paint.
- **Its wheels, dash, dials, steering wheel, front passenger's seat, doors and mirrors** are real shapes: `tools/polo-parts.py` writes `data/polo.gz` and `textures/polo_dials.png`; `src/Polo.cs` and `shaders/cabin.gdshader` show them. The wheels are only there within 260 units; past that it's the old ones. In first person the seats and dash moulded into the old model are left out, and so are its door mirrors everywhere but far away. The rev counter goes by his speed, not by an engine.
- **Every car's paint** shows the sky there really is, with one real place's hedges and road in front (`shaders/round.gdshaderinc`; `textures/car_round.png`, by `tools/car-round.mjs`), and has flakes in it and dirt along the bottom. The Polo's mirrors use it too: they show that place, not what's behind him.
- `--sprayed=2c5a40` starts him with his car that colour.
- **Timed** on a laptop's built-in AMD Radeon, 1920x1080, High, `--bench=14 --hour=13 --town=derry --cars=70`, average whole frame: 42.0 and 42.9 ms before; 43.6, 43.0 and 43.5 after, so about 1 ms dearer (a fourth, straight after a build, said 47.6). With the door mirrors, the joins mended and `main` in it: 42.1, one run, with no matching run of `main`. Not timed on the GTX 1650.
- `--seats --check` finish clean, and `--tune --purse --jack --showroom --guns --brawl --border --aim --inhand --quiet --rooms` are all as they should be. Looked at in pictures: day, night, sprayed green, from inside, and the Micra, Subaru and van.
- Known: the other cars have the old sheet, wheels and dash. Not checked: played by hand, Low and Medium.

Tests: `--showroom` (`--oneround` is the old way of bumping, to compare), `--paints`.

## Money
`src/Purse.cs`. Being lifted costs by the stars and takes a gun, which can be bought back at the station; being killed costs a tenth, but not in a job. A robbed till fills after a day of playing (`played`, seconds at the game), and nothing can be slept back.

**Wee Hughie's yard** (`src/Yards.cs` puts up the tin sheds): he buys cars, dearer if they're on his board that day, sells them, sprays them so the guards don't know them, and keeps the ones he owns. A car of his own that's burnt goes to Hughie, to be put right for a quarter of its price.

Test: `--purse`; `--purse=look` for a picture.

**The People's Garage** (`src/Tune.cs`; Levi asked for a garage that does cars up, where the real one is): the sheds at the bend in Carrigans, on the front of one that was there already (`TuneWall` in `src/RoomFront.cs`). He drives up in a car of his own and presses E. Engine, tyres, brakes, turbo and armour in steps, and paint, horns, lights underneath and a wing. A stolen car isn't touched: that's Hughie's trade. The sums are put on after the load's (`Weigh` calls `Tuned`). What's been done is in the save under "tuned", beside "cars", so an older game still reads its cars. It's PARTS on the big map. **Upgrades only: nothing on a car wears out or wants replacing, and it's to stay that way (Levi, 27 December 2026).**

Test: `--tune`. Pictures, with `--shot`: `--tune=look`, `--tune=car` (`--mods=3.3.3.2.3.2.4.1 --tunecam=TURN,UP,FAR`), `--tune=menu --hud`. `--tune=walls` lists the walls about there.

## Smuggling
`src/Smuggle.cs`. Kerosene is cheap at Near Enough Fuels in the North, green diesel is cheap in the South, and three yards buy. A car, van, lorry or tanker holds so many drums (`Holds`), goes slower and turns wider with them, and a bad knock leaves some in the sheugh. Selling a lot in one place brings the price down. Customs stop him now and then on the Republic's side: open up and pay, slip them something, or go through them for two stars. Back roads are quieter. The first run is a job, NEAR ENOUGH, from Big Packie.

Test: `--smuggle`; `--smuggle=fuels|pyard|lyard|lkoil|customs` for a picture.

**By river** (`src/RiverRun.cs`, 30 December 2026). The Ferryman, on a jetty by St Johnston on the northern bank, sells kerosene and wants green diesel; Packie's nephew, on one by Carrigans, is the other way about. They're about 750 m apart. Eight drums at the most, in the motor boat only: not the jet ski nor the rowing boat. She's slower with them in, and a hard dunt puts one over the side. They float for seven minutes and can be lifted back in. Sometimes the customs launch comes (`Patrol.cs`): say it's ballast, slip them something, run, or put the drums over before they get there. The boat isn't saved, so what he gave for the drums is handed back when he loads.

Test: `--river`; `--river=FOLDER` in a window takes pictures. **Not checked:** the whole crossing played by hand (the test sets the boat down at each end), whether it pays too well or too badly (eight drums made about 200 euro), a controller.

## Businesses
`src/Trade.cs`: eleven places to buy at their own counter (`Bizes`). The till fills by playing, never by sleeping, up to two days' worth, and a mark on the map says when it's worth lifting. Each gives something besides (free drink, cheaper drums, more for a car), and each can be done up once for half as much again.

Test: `--trade`; `--trade=look` for a picture. Not made: trouble at them (rent, thieves, inspectors).


## Is there a newer one out?
`src/Update.cs` (30 December 2026, Levi's ask; first in whatever comes after v0.6.0). As a real game starts, the .exe asks GitHub for the latest Release, once, on another thread. If that's newer, a yellow plate on the loading card and with the game stopped says so, and F2 (right stick in) opens the Releases page. It downloads nothing. With no internet, or an answer that makes no sense, it says nothing. F3 with the game stopped (left stick in) turns it off for all three saved games. Run from Godot it doesn't ask.

**The number is `config/version` in `project.godot`,** and it's what the next build will be called: 0.7.2 now. Once that's out, put it up. `export.sh` won't make one whose tag is out already, or everybody with it would be told for ever to get it again. **The Release's tag must be `v` and the same number,** with nothing after it.

**Test:** `--update` (a pretend GitHub on this PC, and every way it could answer; `--update=real` asks the real one too). `--newer=0.9.0` with `--hudshow=pause` or `--slots=FILE.png` for pictures. **Not checked:** the page really opening in a browser from full screen.
## The .exe
`bash export.sh` makes `build/Gtsj` (530 MB, not committed): the whole folder is the game, and it runs with neither Godot nor .NET on the PC. It wants, in `../godot-tools`:
- `templates/windows_release_x86_64.exe` and the debug one, out of Godot's own `Godot_v4.8-stable_mono_export_templates.tpz` (1.2 GB, from the godotengine/godot-builds releases on GitHub).
- `dotnet/packs/Microsoft.NETCore.App.Runtime.win-x64/10.0.16`, the .NET that goes inside. Here it was laid out from `dotnet/shared` so as to download nothing; elsewhere, take `EnableRuntimePackDownload` out of `Gtsj.csproj` and the build fetches it.

**A release build throws lists away early.** Anything made for the engine to read (a Godot `Array`, `Dictionary`, `RD...` thing) must be held till the call is over: use `Give`, `Hold.Texture` and `Hold.Set` in `World.cs`, or `GC.KeepAlive`. Without that the .exe crashed on 4 starts in 24, and the game run from Godot never did. After: none in 60 starts, and 15 whole test runs without an error. **So try the .exe itself, many times over, before giving it to anybody.** It takes the same tests, as `Gtsj.exe --headless -- --play`, with `--log-file FILE` before the `--` to see what it says.

**Tried again** 26 December 2026 with the Garda and the rest in: 74 starts of the .exe, 28 of them drawing, none crashed. If `export.sh` hangs with nothing written, look for a faulty USB drive: Godot asks every drive its name first.

**v0.3.0** (27 December 2026, from eb2b991: v0.2.0 with `better-boke`). Tried on the .exe itself, GTX 1650: 28 starts drawing, one more out of the zip, and about 50 without a window. None crashed. Two of the tests failed:
- `--jobs=1/2`: "and that's written down: NO", every time on the .exe, and on v0.2.0's too. The likely reason is the test: `StartOver` saves on another thread and the test reads it back at once. Once in three goes it also said "his car can be stopped: NO"; not looked into.
- `--rooms`: the 47 things, as on `main`.

"Handle is not initialized" is logged after the closing now and then: 1 run in 16 of `--hudkeys`, the same in v0.2.0. High, 1920x1080, `--bench=14`: 8.2 ms a frame in the country and 10.1 in Derry, as in v0.2.0.

**If `export.sh` seems to hang after `[ DONE ] savepack`,** it's waiting on the C# compiler it started (`VBCSCompiler`), which stays running. Stop that and it finishes. `UseSharedCompilation=false` in the environment ought to prevent it; not tried.

**v0.3.1** (27 December 2026, from 03cb376: the Wee Cannon and the liquid in it, `new-map` and the Ra's clothes not). On the .exe itself, GTX 1650: 62 starts, 30 of them drawing, and one more out of the zip. None crashed. Of the tests, `--jobs=1/2` ("written down") and `--rooms` (the 47 things) failed as in v0.3.0, and `--jobs=2/2` passed on its second go. "Handle is not initialized" in 5 runs of 62, always after the closing. **Inside the Wee Cannon,** High, 1920x1080: 8.5 to 10.3 ms a frame; it was 7.2 to 8.1 in v0.3.0.

`export UseSharedCompilation=false` before `export.sh` stops it hanging at the end: a minute and a half.

**v0.4.0** (28 December 2026, from `main` with all 16 of Levi's list in it). On the .exe itself, GTX 1650: 30 starts drawing (every setting, day, evening and night, five places) and about 45 test runs without a window. None crashed. On `main`, 26 of the 27 in `tools/check.sh` passed; the other is `--jobs=1/2`, where the test's own driver rams walls in Lifford till the dinners spill. `main` from before the list failed it 5 times in 8, for the same reason. `--nature` said "1 haven't" (forgotten a fright) in 2 of 5 runs of the .exe, somebody still running away.

**It hung for good on closing, the first time on any PC** (v0.3.1 as well: 3 first starts in 3, two of them v0.4.0 before it was mended). With nothing kept by the graphics driver yet, the engine stops inside its own closing if the game's shut within a few seconds: no window, but still running. `Watch.Close` ends it from outside after five seconds, by when the save is long written. After: 2 such starts gone in 5 to 6 s. After 1,500 frames it closed by itself. To try it, the .exe and .pck have to be given a name the driver hasn't seen.

**v0.5.0** (28 December 2026, from e4f2589: Shun's Polo and boats, salmon, hold to aim, car doors, solid walls and hedges). On the .exe itself, GTX 1650: 30 starts drawing, one more out of the zip, and 32 test runs without a window. None crashed. Two of those failed: `--jobs=1/2` (the turnip van, as before), and `--chase` once ("a Garda car got to him"; he'd outdriven them), which then passed 6 times in 6. "Handle is not initialized" twice, after the closing.

**The first go at it had no pictures on the Polo, the boats or the jet ski:** `exclude_filter` left out every .png, and those were the first the game ever used. `export.sh` now stops if anything in `textures/` is left out. Pictures of the game saved in the top folder are kept out by name, so don't save any there under longer names.

Not checked: another PC. It isn't signed, so Windows may warn about it.

**v0.5.1** (30 December 2026, from 51e6941: four Letterkenny jobs, cars through hedges, people further off through the scope, fewer cars going round in circles, sharper steering on a pad). On the .exe itself, GTX 1650: 30 starts drawing, one more out of the zip with a v0.5.0 save (its jobs and money came through), and 33 test runs without a window. None crashed. One failed, `--poach` ("he can get away from them"), every time it was run that way; from eight other starts he got away 7 times in 8, and 6 in 8 on v0.5.0, so it's where they happen to come from. "Handle is not initialized" in two of the logs, as before.

**v0.6.0** (30 December 2026, from 4108e6f: the Velvet Turnip, who's about in each town, smuggling by river, guns from boats, both decks of the Craigavon Bridge, Derry's roads, the roundabouts, the light). On the .exe itself, GTX 1650: 30 starts drawing, two more out of the zip with v0.5 saves (money, jobs and guns came through), and 51 test runs without a window, 12 of them `--foyle`. None crashed. One failed, `--jobs=1/2`: whenever the bookies in Strabane is the first dinner, the test's driver goes for it by the main street, and its door is on a lane round the back, so he hits walls till they spill. A player can drive to it. "Handle is not initialized" 13 times in those runs, mostly at the closing but at least once while loading; nothing seen to come of it.

**The first build of it crashed in `--foyle` 3 times in 4,** and only as an .exe: `Ski.cs` gave a boat's wake to the engine with `AddSurfaceFromArrays` and not `Give`. That was in v0.5.0 and v0.5.1 as well. So run `--foyle` several times on every .exe, and never call `AddSurfaceFromArrays` outside `World.cs`. (`--ears` wants no `--mute`.)

**v0.7.0** (31 December 2026, from 91bae4d: sinking cars, Eugene's taxi, the chavs, Dermie's and the jailbreak, playing online, split screen). On the .exe itself, GTX 1650: 30 starts drawing (three settings, day and night, five towns), one more out of the zip with a v0.6 save (its jobs, money and guns came through), and 43 test runs without a window: the 27, `--foyle` 7 times, `--travel --chavs --online --halves` twice each, `--jobs=jailbreak`. None crashed and none failed. "Handle is not initialized" 10 times in them; nothing seen to come of it.

**Found while merging:** (1) Godot crashed once on `main`'s way up (exit 139, in `new Look()`, making a C# engine class while `RoomsSoon` had threads going). `Look` is made before any thread is started now, and it hasn't come back, but it was one start in a great many, so that isn't proof. (2) The sheet of signs (`Art.T`) packs differently each start, and Dermie's house filled it: now and then two of the border's daubs came out blank. It's 4992 high now; every start prints `signs: N of 4992` (worst seen 4532). Keep 150 spare.

**v0.7.1** (1 January 2027, from c1b2dac: split screen in full, guards who get out and walk, Svetlanas). On the .exe itself, GTX 1650: 30 starts drawing (three settings, day and night, five towns), one more out of the zip with an older save (its jobs, money and guns came through), 48 test runs without a window, and `--halves` in one. None crashed and none failed. "Handle is not initialized" 5 times in them, as before. In a window at 1920x1080, High: 11.2 ms a frame whole and 15.4 split.

**Found by reading it all through before the build, and mended:** ten things. The worst: player 2 could swap the car at Hughie's that player 1 was sitting in; "Try it again" could put two at the one wheel; and the chavs had been given the bodies of the men in Svetlanas (`People.Chavs` has to go up when `HouseLooks` gets longer; `--chavs` catches it now).

**A real controller that's plugged in spoils `--halves` in a window:** if a stick's leaning on something it turns player 1 about, and three checks say NO. Hide it: `export SDL_JOYSTICK_HIDAPI=0 SDL_JOYSTICK_RAWINPUT=0 SDL_JOYSTICK_DIRECTINPUT=0 SDL_XINPUT_ENABLED=0 SDL_JOYSTICK_WGI=0`. The whole of it takes over two minutes in a window.

**Now and then:** `--decks` "the police come to him along the bottom" failed 1 time in 4. `--jobs`, "Meals on Wheels" (the turnip van), failed twice on `dermie` and passed since.

## Sound
The browser game's own recordings (engines, horns, animals, crashes, screams: `SOUND-CREDITS.md`, which must go with the game) in `data/sound.gz`, and noises made up as they're wanted (steps, punches, the shotgun, breath).
- `src/Sound.cs` is the mixer, `sound/sound.js` of the browser game with the browser's half written out as well. It has a thread of its own and works about 55 ms ahead, so slow frames can't be heard. It starts when the loading is over: before that .NET stops everything for a third of a second at a time.
- `src/Noise.cs` is what makes which noise and how loud from where he is: his engine and the five nearest, gears, tyres, wind, water, birds by day, steps, blows, drivers kept waiting. `CarSim.Knock` tells it of crashes.
- H or the left button sounds the horn in a car; M or down on the cross turns it all off and on.

Tests: `--ears` (with `--headless`) tries every recording, the pitch of every engine and forty crashes at once. `--wav=FILE.wav` with any other test, `--headless --fixed-fps 60`, writes down what would have been heard, says how loud it was, and draws it in `FILE.wav.png`. `--mute` keeps it quiet. Any run in a window says at the end how often the sound ran dry: it should be 0.

**Measured** 26 December 2026: 3 to 4 parts in a hundred of one core; never ran dry in four runs in a window, with 37 ms in hand at worst. The frame times weren't measured again: the PC was on battery.

**Voices and hits** (27 December 2026): 105 more recordings in `data/hits.gz`, all CC0. Dezzie and three sorts of men each have a voice of their own, women another; the old film scream is kept for one big fright in fourteen. Glass, car doors, punches, bones, bodies landing (harder or softer by how fast, and whether it's on tar or grass), and a recording under each gun. Nobody cries out oftener than every 1.2 s, and four at once at most. Standing on the brakes squeals.
- `tools/hits.txt` is the list of what goes in and how loud. `--hits=THE LIST,FOLDER OF DOWNLOADS` makes `hits.gz` again; `--hits=look:FOLDER` measures what is in a folder. `src/SoundPack.cs` does both.
- They were picked by their length, loudness and pitch: **nobody has heard them.** `--gore --wav=fight.wav`, `--guns --wav=guns.wav` and `--brawl --wav=brawl.wav` (without `--mute`) write down three to listen to.

Known: nobody speaks; no rain or thunder, as there's no weather. **Not checked: nobody has listened to it.** It was judged by numbers and pictures, so how loud one thing is against another wants a pair of ears.

**The crash on closing (fixed 26 December 2026).** The .exe could crash as it closed, sound or no sound. The threads that make squares need the main thread to answer what they ask of the graphics side, and it was only waiting for them. `Valley._ExitTree` now goes on answering (`ForceSync`) until they stop, and prints how long that took (6 to 214 ms so far). After the fix: 49 runs of the .exe, 41 without a window and 8 drawing off the screen, and none crashed. "Handle is not initialized" is still logged now and then, and nothing seems to come of it.

Not checked since that fix: `--clicks` and `--play` in a window (they take the mouse, and the PC was in use). Give `--clicks` `--fixed-fps 60`, as it counts frames. Even so it once said "let go, and he lowers it: NO", with the PC in use; not explained, but letting go is heard before anything else now (28 December 2026).

`export.sh build/Test` makes a second copy, for trying things without touching the one that's played.

## Fighting
Fists and a two-barrelled shotgun. People run, or (four in ten) hit back; they go down, get up again, or don't. A close shot takes off a head, an arm or a lower leg. A car at speed knocks people down, kills them, and carries them along. He has life too: beaten, he lies there and gets up five seconds later on the nearest road. The dead go when nobody is looking, after 45 seconds at the soonest.
- `src/Rag.cs` is the falling (the browser game's `gore-rag.js`: 14 points and 16 sticks). A body starts from the exact pose he was in. It also has the arms: `Reach`, `Fist`.
- **Falling, made better** (27 December 2026): bodies fall at about the speed they should (hips down in 0.6 to 0.8 s; it was 0.24), bend at the waist, and have some life in them (`Tone`): alive, he puts his hands out as he falls, flails in the air and curls up in a roll; dead, he does none of it. `--fall` measures all that in a few seconds; `--fall=trip`, `back`, `car`, `blast` or `dead` with `--shot` is a picture of one fall at eight moments.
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
- No weather, no voices.

## Done
- 25 December 2026: the plan, then stage 1, then the looks and the settings.
- 26 December 2026: stage 2, the whole valley; the first-person view; grass, wear, shade and trees; fighting and gore; the .exe; the middle of Derry; the controller; the sound.
- 26 December 2026, later: the walls, the Garda, the display and maps, and seeing further. Four Claudes on four branches, then joined.
