# What's wanted next

One at a time, each on its own branch. The aim over all of it: **a good loop to play, like GTA**. Do a job, get paid, buy something that opens up bigger jobs, draw more heat, lie low, go again.

What's already built isn't here: that's in [STATUS.md](STATUS.md). Take a thing out of this list when it goes into `main`.

## Wanted
1. **A bigger story in Letterkenny.** Four jobs are in; what the story is, is Levi's to say.
2. **Gunrunning for "the Boys"**, on top of the fuel smuggling there is. Price, load and heat go up together. (Smuggling by river is half written on the branch `river-run`, and put by till Levi wants it.)
3. **Trouble at the businesses he owns:** hit, raided, rent, thieves, inspectors.
4. **More vehicles:** horsebox, quad, motorbike, bus, combine.
5. **A brothel in Letterkenny** (Levi, 30 December 2026), done the way GTA does its strip club: somewhere he can walk into, with a bar, music, a doorman and bother. An eastern European crowd runs it. The sex is only ever implied, never shown. Everybody in it is plainly an adult, and the name, the place and the people are made up.
6. **Who is about in each town** (Levi, 30 December 2026: people from the African community have told him there are too many of them in the villages and too few in Letterkenny). A big, very visible African community in Letterkenny, well past the real figures, some of them in robes and the rest in everyday clothes, in all the same jobs, queues and cars as anybody. The villages and the country mostly white, with the odd exception. The crowd is one lot for the whole map now (`People.cs`, `Fill` in `Main.cs`), so it needs a mix for each place.
7. Other Donegal shenanigans in the same line.

## The map put right
Levi, 30 December 2026: "youve made quite a few inaccuracies with the map". It was checked against the raw OpenStreetMap data that day. Most of what's wrong is our own map-maker's doing, not the data's.
- **The Polestar, Manor and Dry Arch roundabouts look wrong** (Levi, 30 December 2026). Check each against its real layout, first in the raw map data and then in open photographs: how many roads meet there, how the lanes run, how big the middle is, what stands on it.
- **Big buildings missing in Derry.** Foyleside, the Diamond's department store and others: a building that couldn't be shoved clear of the widened roads was thrown away.
- **Main roads in Derry about three times too wide.** The width goes by the sort of road and never by its lanes, and it's what shoves the buildings about: 6 in 10 are off their real spot, by 4 m in the middle case and 29 at most.
- **Dual carriageways in Derry drawn on top of each other** (the Waterside Link, Duke Street, the Embankment).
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

## Being thought about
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
