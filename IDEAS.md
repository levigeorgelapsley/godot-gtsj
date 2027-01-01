# What's wanted next

One at a time, each on its own branch. The aim over all of it: **a good loop to play, like GTA**. Do a job, get paid, buy something that opens up bigger jobs, draw more heat, lie low, go again.

What's already built isn't here: that's in [STATUS.md](STATUS.md). Take a thing out of this list when it goes into `main`.

## Next, from Levi, 1 January 2027, in this order

1. ~~Parked cars~~ (done: `src/Kerbs.cs`)
2. ~~Call the car~~ (done: C, or the left stick pressed in)
3. **The south side of Letterkenny.** The estates at Lismonaghan, out past Old Town and The Spires, and the roads round them, on the map.
4. **Loucifer, and the pillow.** Loucifer is as good as Satan, in Letterkenny: calm, quiet and really sinister, and never played for a laugh. He gives Dezzie a job: put Veil out of his misery. Round to Veil's house in the estate (it can be gone into, and it's full of empty beer cans), and hold a pillow over his face. Veil is lying down, wallowing: "I loved her", "She's dead", "Need to geomax mann". He's fat, with longish greasy hair and a very lazy eye, and all of that is to be plain to see. **He is made up, and so is his house:** no real address on it, and nobody real to be known by him.
5. **Sergeant Blitman.** Head of the guards in the area. He's Jewish, and it shows in ordinary things: a kippah, a mezuzah on the station door, a menorah on his desk. The jokes are about him as a guard, never about that. Made up.
6. **Then v0.7.2.** Once all of that is in `main` and tested, build the .exe and publish it (Levi, 1 January 2027).

## Wanted
Fast travel, sinking cars, the chavs, Dermie's, playing online and split screen (stage 1) are in `main` since 31 December 2026.

1. **A bigger story in Letterkenny.** Four jobs are in; what the story is, is Levi's to say.
2. **Gunrunning for "the Boys"**, on top of the fuel smuggling there is. Price, load and heat go up together.
3. **Trouble at the businesses he owns:** hit, raided, rent, thieves, inspectors.
4. **More vehicles:** horsebox, quad, motorbike, bus, combine.
5. Other Donegal shenanigans in the same line.
6. ~~**Fast travel**~~ (Levi, 31 December 2026). Done: Eugene's taxi. Claude's suggestion: from the big map, to places he's been to already, for a fare to Eugene's taxi and with the clock moved on. Not with stars, in a job, on the water, or with drums or salmon on him, or it's a way round the guards and the customs.

## The map put right
Levi, 30 December 2026: "youve made quite a few inaccuracies with the map". It was checked against the raw OpenStreetMap data that day. Most of what's wrong is our own map-maker's doing, not the data's.
- **Some dual carriageways in Derry still touch** (2 km of them; it was 6 before the widths were put right), and 439 small buildings still have no room.
- **One road over another** is made a crossroads: the Lecky Road flyover, Spruce Road over the A5, the underpass in Letterkenny. The Craigavon Bridge has two levels now (`Levels.cs`), and the rest could go the same way.
- **Heights of buildings are guessed,** so hotels and shopping centres are one storey, and neither of Derry's cathedrals has a spire.
- **One-way streets in Derry** run both ways for the traffic.
- **The railway and its station, and nearly all the monuments,** are left out.
- **Two thirds of the city is past the edge we drew,** the Foyle Bridge and Altnagelvin with it. The raw data for it is on Levi's PC already.

Better places to get it from, all free to use with a credit line. **Nothing downloaded yet: ask Levi first.**
- Derry and the river down to St Johnston: OSNI River Basin LiDAR, 2009 (Londonderry) and 2004 (Strabane). The ground every metre, and the roofs too, so real slopes and real building heights. Now it's every 30 m. Nothing built since is in it.
- St Johnston, Carrigans, Lifford and Letterkenny: Tailte Eireann's building outlines and true road shapes (CC BY 4.0).
- Lifford, and the main roads by Letterkenny: Geological Survey Ireland's LiDAR, every 2 m. It has nothing for St Johnston or Carrigans.
- How places look: Geograph and Wikimedia Commons, never Street View.

### For whoever takes the map on: where to look
Checked 30 December 2026 against the raw data, and gone over a second time. Places are latitude, longitude, or the browser game's units. The map-maker is `tools/bake-map.js` on the browser game's branch `export-derry`; the raw downloads are only on Levi's PC (`gtsj-parts/derry-raw`).
- **The edge of the city** is the `LIMIT` line in `bake-map.js`: 15,987 of the 47,098 buildings are inside it. Outside: the Foyle Bridge, Altnagelvin, Culmore, the Buncrana and Culmore Roads, the Crescent Link.
- **Widths** are `GAME_HW` in `bake-map.js`, by class only: 22.7 m for every main road, 19.2, 16.0 and 12.3 for the lesser ones. By their lanes (3.25 m each) the real ones are about 6.5, 6.1, 4.9 and 6.3. The `lanes` and `width` tags are never read. "About twice as wide" was the rule meant. Do this before the buildings: it's what moves them.
- **Lost buildings:** `place()` in `bake-map.js` shoves one up to 26 m, then shrinks it to 80%, then drops it. Gone or nearly: Foyleside (54.99492, -7.31839), the block beside it (54.99470, -7.31690), the Diamond's store (54.99520, -7.32180), the church at 54.99534, -7.31045. 963 match nothing.
- **Flyovers:** `makeBridges` in the browser game's `game/stream.js` drops any bridge that isn't over water and has a road across it. Lost: the Lecky Road flyover (OSM way 42389482; units 55636, -44224) and Spruce Road over the A5 (units 793, 76705). `Levels.cs` here only knows the box round the Craigavon Bridge, so it has to be made to take more than one.
- **Carriageways on top of each other,** metres of middle line inside another road: Waterside Link 770, Duke Street 505, Lecky Road 569, Craigavon Bridge 298, Limavady Road 262, Foyle Embankment 175.
- **Heights of buildings:** 134 of 15,989 have `building:levels`, which is used; 12 have `height`, which isn't (the theatre by the walls, 18 m, comes out one storey). Neither cathedral is in `KNOWN` in `stonework.js`, so no spire. Letterkenny's is done by hand in `Letterkenny.cs`: do the same.
- **One-way:** 427 public one-way roads in Derry, 19.2 km, and all the traffic's links go both ways. `Two.Wrong` in `Dual.cs` already stops wrong-way driving on the Letterkenny dual carriageway.
- **The railway:** `LINE()` takes only disused ones. 3.4 km of live line and the station (54.99309, -7.31282) are in the raw data, with 16 artworks, 9 memorials and 5 monuments.
- **Not a mistake:** hills are twice as steep as life on purpose (`VEX = 2` in the browser game), to go with people and cars twice life size. Leave it be. New height data has to be doubled too.
- **The river bank** is up to 37 m out at the north end (55.00616, -7.31958).

Where the better data is, and what it lacks:
- **OSNI River Basin LiDAR:** https://admin.opendatani.gov.uk/dataset/abf2ea3d-0ba2-4235-869c-d2dbcfdfdf4f (Open Government Licence). Take "Londonderry" 2009, 151 squares of 1 km, bare ground and with roofs; and "Strabane" 2004. Irish Grid, heights above Belfast mean sea level. It lacks the city's western edge (E237-239, N415-423) and some corners, which need the 10 m model below or what we have, blended in, or there'll be a cliff. The Peace Bridge isn't in it.
- **OSNI 10 m ground model** for the rest of the North: https://www.nidirect.gov.uk/articles/10m-digital-terrain-model-height-data (sheets 26, 27, 36, 37 are Derry; 47, 48 the St Johnston side; 59, 60, 72, 73 Strabane).
- **Tailte Eireann,** CC BY 4.0: buildings https://www.arcgis.com/home/item.html?id=cd14d445bb6d4af586f4edcfa01da895 , road shapes https://www.arcgis.com/home/item.html?id=6ab31c8d79a04e0db34c5dc9028dac73 , land cover with hedges https://www.arcgis.com/home/item.html?id=3f3cec799db545a684f1361ab433ab5e . They stop at the border. Try a few against photographs first: nobody has laid them over our map.
- **Geological Survey Ireland LiDAR,** 2 m, CC BY 4.0: https://data.gov.ie/dataset/open-topographic-lidar-data . Good at Lifford; only the main road at Letterkenny; nothing for St Johnston or Carrigans. Its heights are from Malin Head and not Belfast, so look for a step at the border.
- **No use:** the 2021 coastal survey (stops at the Foyle Bridge), FABDEM (not for commercial use), Google's buildings (not Ireland).
- Every one needs its credit line in the game, and OpenStreetMap's share-alike terms looked at before its data is mixed with others'.

## Being thought about
- **Split screen** (Levi, 30 December 2026). **Begun 31 December 2026 in the one copy of the game: stage 1 of four, in `main` (STATUS.md, "Split screen").** Two on the one PC. The browser game had it; PLAN.md left it behind. The valley is drawn twice, so the optimising below comes first, and nearly everything asks where the one man is (`px`, `py`, `car`), so that has to become more than one.
- **Playing online** (Levi, 30 December 2026). **Begun 31 December 2026, one of the players being the server: in `main` (STATUS.md, "Playing online").** It gets round "one man everywhere": each player runs a game of his own and the others are shown in it. Either a server of its own, maybe on Levi's Raspberry Pi, or one of the players being it. Split screen needs the same thing first, more than one man in the game. Not looked into: whether a Pi could run the valley, and how somebody at home is reached by the others.
- **Optimising** (Levi, 30 December 2026). Measure first: STATUS.md has the times as they are.
- **What those would take** (looked into 30 December 2026, nothing built). *One man everywhere:* leaving the test files out, `px` is used about 450 times in 59 files and `car` about 690 in 64, and life, stars, the room he's in and the job are single things in `Main` too. Split screen and online both need that undone first. *Drawing it twice:* GTX 1650, 960x1055, on the card: High 5.4 to 6.2 ms, Medium 3.8 to 4.6 (High at 1920x1055: 9.0 to 10.7). So two halves come to about 11 to 12 on High, with 5 or so on the processor for the drawing. Eight shader files go by one eye for the whole game (`g_eye`), and the valley, grass and crowd load round one place. The card already holds 2.6 to 2.9 GB of its 4. *A server:* the .exe with no picture, 60 people and 40 cars, 30 a second, takes 19% of one core of an i5-10300H and 1.7 GB, 4.3 GB at its most while loading. Not tried on a Pi.
- **A guide** (Levi, 30 December 2026): a page on GitHub, or a PDF. First ten minutes, keys, a map, how the money and the law work, what to do if it won't start.
- Voices: being thought about.
- Faces that move, and better animation, from open source models. Licences to be read, and a yes got, before anything is downloaded.
- A campaign with cutscenes: only as notes, till the story and voices are agreed.

## Not now
- A car radio: there's no music for it.

## Suggested by Claude, not picked yet
Weather; a barman who stays dead; better fronts for the house and the barracks; pool.

## Holds for all of it
- He is just **Dezzie**: no surname anywhere, it was too like a real person's. Names of people, businesses and outfits stay made up.
- Free assets may be used if the licence allows it and Levi says yes. Write down where each came from.
- One piece at a time, finished before the next is begun. With nothing left to do: work out why it isn't like GTA yet, and do that.
