# Where things are

## Being worked on
The owner's Claude: stage 1, from step 1. Started 25 December 2026. The owner has given the go-ahead for stage 1.

## Stage 1, step by step
Tick them off here. Each one is worth a commit, and each says how you know it's done.

- [ ] **1. Set up.** Godot 4.8 (.NET version) and the .NET 10 SDK, asking first. An empty C# project in this repo. *Done when it opens, runs, and exports a Windows .exe.*
- [ ] **2. Export the map.** A page in the browser game's `tools/` that turns `maps/foyle.js` into a data file here: roads, buildings, water, land, hills. The comments in that file say what each list holds. *Done when a script here reads it and the number of buildings and roads matches.*
- [ ] **3. Export the models.** From the running browser game to .glb: one car, Dezzie, six other people, and the houses near Carrigans post office. *Done when they stand in an empty scene at the right size and colour.*
- [ ] **4. The street.** Ground, road, houses and hills for 400 m round the post office. *Done when a picture from the same spot as the browser game's matches it.*
- [ ] **5. Him on foot.** Walk, run, look about, keyboard and controller, not through walls.
- [ ] **6. The car.** `updateCar` from the browser game's `index.html`, in C#. *Done when both versions, given the same keys for ten seconds from a standstill, end up within a metre of each other.*
- [ ] **7. Life.** 30 people walking and 15 cars following the road.
- [ ] **8. Day and night**, with the street lamps lit.
- [ ] **9. The test in PLAN.md**, with the numbers written here. Then stop, and ask the owner.

Steps 2 and 3 can be done at the same time by two people. So can 5 and 6, once 4 is in.

## Done
- 25 December 2026: the plan. The browser game's timings to beat are in it.
