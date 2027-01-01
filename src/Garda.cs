using Godot;
using System;
using System.Collections.Generic;

/// The Garda: stars, and who comes for them. The rest of the game reads Stars, Hunted and Guards(), and calls Crime(); nobody else's file need know more.
/// GardaCar.cs is their cars and how they're driven, GardaFoot.cs the guards on foot, GardaTest.cs the tests. The ideas and most of the wording are the browser game's garda.js
public partial class Main
{
    /// 0 to 5; whether a guard can see him this minute; and how far through losing them he is (0 to 1), when none can
    int stars; bool hunted; double coolK;
    /// where they last knew him to be, and how far round it they're looking (0 with no stars): for the map, if it wants them
    double seekX, seekY, seekR;
    // how much trouble each star takes; how many cars come for it, and how long between one and the next; how fast they'll go; how many seconds out of sight it takes to be let alone
    static readonly double[] Lines = { 2.2, 5.5, 10, 17, 27 }, Gaps = { 10, 16, 15, 13, 10, 7 }, /* and how long before the first is sent at all */ Slow = { 0, 9, 7, 5, 4, 3 };   // (the last three are each force's own: Forces.cs)
    double heat, copT, unseen, blockT, patrolT = 25, crashT = -9, spotT = -9; bool met, gardaOff; Car knownCar; int sightI; readonly Random dice = new(41);   // (its own dice, so the older tests fall as they did)
    static readonly string[][] Radio = {
        null,
        new[] { "Lifford: \"Go out and have a word with him, would yez?\"", "Somebody's rung the guards on ye", "Lifford: \"There's a hallion actin' the maggot\"", "Sgt. Blitman: \"Dezzie? Ask him nicely. The once\"" },
        new[] { "Lifford: \"All cars. Aye, him AGAIN\"", "They've left their dinners for this", "Lifford: \"Bring the batons\"", "Sgt. Blitman: \"Him AGAIN? I'd just wet the tay\"" },
        new[] { "Lifford: \"Shut the road. Use the good cars\"", "Now ye've done it, hi", "Lifford: \"I want him, and I want him afore the news\"", "Sgt. Blitman: \"Shut the road. And somebody write it DOWN\"" },
        new[] { "Lifford: \"Give the lads the guns. The LOADED ones\"", "Armed Support's on the road", "They've stopped askin' nicely", "Sgt. Blitman: \"Guns, then. Sign for them. ALL of yez\"" },
        new[] { "Lifford: \"Every guard in Donegal. Wake them that's sleepin'\"", "The whole county's after ye", "Lifford: \"I don't care if he's yer cousin\"", "Sgt. Blitman: \"Right. I'll get him meself. Mind me tay\"" } };
    static readonly string[] LostSay = { "Ye lost them", "They're away home for their tea", "Lifford: \"Forget it. He'll turn up\"", "Sgt. Blitman: \"Leave him. He'll be in to report himself\"" };
    static readonly string[] LiftSay = { "They made ye a cup o' tea, and took it off ye", "Lifted, printed, and laughed at", "Sergeant Blitman knows yer mother", "Sergeant Blitman did the forms. All nine pages", "Ye got the cell wi' the smell" };
    static readonly string[] OutSay = { "Out ye go. They forgot to ask for the gun", "Let out the back door. Yer car's where ye left it", "Mind yerself now, says Sergeant Blitman, and gave ye a bun for the road" };
    string Pick(string[] l) => l[dice.Next(l.Length)];
    double Dice(double a, double b) => a + (b - a) * dice.NextDouble();

    /// where he is and how he's going, whichever way he's going
    (double x, double y, double vx, double vy, double v) Him() { if (inRoom != null) { var (sx, sy) = Street(); return (sx, sy, 0, 0, 0); } double vx = (car ?? ride)?.Sim.Vx ?? pvx, vy = (car ?? ride)?.Sim.Vy ?? pvy; return (car?.Sim.X ?? px, car?.Sim.Y ?? py, vx, vy, Math.Sqrt(vx * vx + vy * vy)); }
    static double Far(double ax, double ay, double bx, double by) => Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
    /// no house between the two (low: nor a wall)
    bool Open(double ax, double ay, double bx, double by, bool low = false, double pad = 0)
    {
        double d = Far(ax, ay, bx, by); int n = (int)Math.Ceiling(d / (low ? 26 : 40)); for (int k = 1; k < n; k++) { double x = ax + (bx - ax) * k / n, y = ay + (by - ay) * k / n; foreach (var b in feel.BoxesBy(x, y)) { if (b.Low && !low) continue; double ca = Math.Cos(b.A), sa = Math.Sin(b.A), X = x - b.X, Y = y - b.Y; if (Math.Abs(X * ca + Y * sa) < b.W / 2 + pad && Math.Abs(-X * sa + Y * ca) < b.H / 2 + pad) return false; } } return true;
    }

    /// something he shouldn't have done, there, and how bad (1: a dig in the gob, 5: a guard killed). It counts for half if nobody saw it, and for more if a guard did
    void Crime(double x, double y, double bad)
    {
        if (pal != null) palSus = noKeys;   // (it's whoever did the last thing they go for)
        if (gardaOff || hush || liftT >= 0) return; var f = Whose(x, y); bool guard = false; foreach (var q in cops) if (q.F == f && q.Do != Beat.Off && q.Do != Beat.Taken && Far(q.C.Sim.X, q.C.Sim.Y, x, y) < 700 && Open(q.C.Sim.X, q.C.Sim.Y, x, y)) { guard = true; break; } if (!guard) foreach (var w in law) if (w.Law.F == f && w.B.Root.Visible && w.Rag == null && Far(w.X, w.Y, x, y) < 600 && Open(w.X, w.Y, x, y)) { guard = true; break; }
        int near = 0; foreach (var w in folk) if (w.Law == null && w.Rag == null && w.B.Root.Visible && Math.Abs(w.X - x) < 500 && Math.Abs(w.Y - y) < 500) near++; double seen = guard ? 1.6 : near == 0 ? .5 : near > 3 ? 1.2 : 1; if (f != Here) { PutByCrime(f, bad, guard || bad >= 3, seen); return; } heat = Math.Min(40, heat + bad * seen);
        int n = 0; while (n < 5 && heat >= Lines[n]) n++; if (guard && bad >= 1.5) n = Math.Max(n, 1); n = Math.Min(n, stars + 2); if (stars > 0 && (guard || near > 0)) { seekX = x; seekY = y; unseen = Math.Min(unseen, 1); if (!hunted) coolK *= .3; } if (IsIndoors(seekX, seekY)) (seekX, seekY) = Street();
        if (n > stars) Wanted(n);
    }
    void Wanted(int n)
    {
        if (n > stars) { if (stars == 0) { met = false; copT = Slow[n]; blockT = 12; var h = Him(); seekX = h.x; seekY = h.y; knownCar = car; } stars = n; heat = Math.Max(heat, Lines[n - 1]); copT = Math.Min(copT, Slow[n]); coolK = unseen = 0; Say(Pick(Here.Radio[n])); }
    }
    // how long they still know which way he went. Before any of them has laid eyes on him people are ringing in about him, so it is longer
    double Told_ => met ? 3 : 20;
    /// let alone. say: what's said about it, if anything
    void Forgiven(string say) { if (stars > 0 && say != null) Say(say); stars = 0; heat = 0; hunted = false; coolK = unseen = holdT = 0; seekR = 0; met = false; patrolT = Dice(60, 130); foreach (var q in cops) if (q.Do is Beat.Chase or Beat.Block) Away(q); }
    /// somebody of his doing: a dig, a shot, or a car (was: he was dead before it)
    void Blame(Walker w, bool gun, bool was) { if (w.Foe != null) return; bool dead = w.Mood == Mood.Dead; Crime(w.X, w.Y, was ? .15 : w.Law != null ? dead ? 5 : gun ? 3 : 1.8 : dead ? 2.8 : gun ? 1.9 : .8); }
    /// where the guards are, for the map
    IEnumerable<(double x, double y, bool car)> Guards() { foreach (var q in cops) if (q.Do != Beat.Off && q.Do != Beat.Taken) yield return (q.C.Sim.X, q.C.Sim.Y, true); foreach (var w in law) if (w.B.Root.Visible && w.Mood != Mood.Dead) yield return (w.X, w.Y, false); }

    void GardaMake()
    {
        // (the older tests are about other things, and the guards would only be in the way)
        gardaOff = !args.ContainsKey("stars") && !args.ContainsKey("chase"); if (gardaOff) { gardaOff = false; foreach (string s in new[] { "gore", "brawl", "pile", "fall", "showroom", "purse", "smuggle", "trade", "jack", "over", "rise", "boke", "clicks", "pad", "play", "drive", "bench", "ears", "folk", "hudkeys", "gunpic", "gunscene", "bordersign" }) gardaOff |= args.ContainsKey(s); gardaOff |= args.TryGetValue("border", out var bo) && bo == ""; } CarsMake(); MenMake();
        var l = new CanvasLayer { Layer = -10 }; AddChild(l); black = new ColorRect { Color = new Color(0, 0, 0, 0), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }; black.SetAnchorsPreset(Control.LayoutPreset.FullRect); l.AddChild(black);   // (under anything the display writes)
    }
    void GardaOn(double dt)
    {
        if (!ready) return; GardaTests(dt); if (gardaOff) return; var h = Him(); Fade(dt);
        // caught sight of? One of them looked at each frame
        if (stars > 0 && liftT < 0)
        {
            Sight(h, dt); if (hunted) { if (!met) { met = true; Say(dice.Next(2) == 0 ? "\"Stop right there, you!\"" : "\"There he is! THERE he is!\""); } else if (unseen > 5) Say("They've seen ye"); unseen = coolK = 0; seekX = h.x; seekY = h.y; seekR = 0; knownCar = car; }
            else
            {
                // (for a few seconds they can guess which way he went.) Out of the circle, or in a car they haven't seen him in, it blows over the sooner. Before anybody has got there at all it takes longer
                seekR = 1500 + 150 * stars - 900 * coolK; double was = unseen; unseen += dt; if (unseen < Told_) { seekX = h.x; seekY = h.y; } else coolK += dt / Cools[stars] * (met ? 1 : .22) * (met && car != knownCar ? 1.4 : 1) * (Far(h.x, h.y, seekX, seekY) < seekR ? .75 : 1.3); if (was < 4 && unseen >= 4 && met && car != knownCar && car != null) Say("That's not the car they're lookin' for"); if (coolK >= 1) Forgiven(Pick(Here.Lost));
            }
        }
        else { hunted = false; heat = Math.Max(0, heat - dt * .05); }
        if (hunted || unseen < Told_) Reaching(h.x, h.y); else Reaching(seekX, seekY); Fleet(h, dt); Men(h, dt); Holding(h, dt);
    }
    void Sight((double x, double y, double vx, double vy, double v) h, double dt)
    {
        int n = cops.Count + law.Count; for (int k = 0; k < 4; k++)
        {
            int i = sightI++ % n; if (i < cops.Count) { var q = cops[i]; if (q.Do is not (Beat.Chase or Beat.Block) || q.In == 0 || q.F != Here) { q.Sees = false; continue; } double d = Far(q.C.Sim.X, q.C.Sim.Y, h.x, h.y); q.Sees = d < (met && car != knownCar && !hunted ? 450 : hunted ? 800 + 60 * stars : 700 + 40 * stars) && (d < 90 || Open(q.C.Sim.X, q.C.Sim.Y, h.x, h.y)); }
            else { var w = law[i - cops.Count]; double d = Far(w.X, w.Y, h.x, h.y); w.Law.Sees = w.Law.F == Here && w.B.Root.Visible && w.Mood == Mood.Duty && d < (met && car != null && car != knownCar && !hunted ? 200 : 600) && (d < 60 || Open(w.X, w.Y, h.x, h.y)); }
        }
        hunted = false; foreach (var q in cops) hunted |= q.Sees && q.Do != Beat.Off; foreach (var w in law) hunted |= w.Law.Sees && w.B.Root.Visible; if (inRoom != null) hunted = LawInside();   // (he is inside, and what they see is the door)
    }

    // ---------------------------------------------------------------- lifted
    double holdT, liftT = -1; bool liftMoved; int holders, timesLifted; ColorRect black; string liftedAt = "";
    void Holding((double x, double y, double vx, double vy, double v) h, double dt)
    {
        if (liftT >= 0) return; if (stars == 0) { holdT = 0; return; }
        // beaten, or shot: if there's a guard handy he's lifted, and if not they leave him lying
        if (meRag != null && life <= 0) { bool by = false; foreach (var w in law) by |= w.Law.F == Here && w.Mood == Mood.Duty && w.B.Root.Visible && Far(w.X, w.Y, px, py) < 350; if (!by) { Forgiven(null); return; } if (t - meDownT > 2) Lift(); return; }
        holders = 0; foreach (var w in law) if (w.B.Root.Visible && w.Mood == Mood.Duty && w.Hit <= 0 && w.Law.Reach && w.Law.F == Here && (w.In != null) == (inRoom != null)) holders++; if (car != null && h.v > 45) holders = 0;
        holdT = holders > 0 ? holdT + dt * (.75 + .25 * holders) : Math.Max(0, holdT - dt * 1.5); if (holders > 0 && car == null && holdT > .25) { double k = 1 - Math.Min(1, dt * 6); pvx *= k; pvy *= k; }   // (with a guard hanging out of him he can't run as he would)
        if (holdT > (car != null ? 3.2 : 2.6)) { if (chStage == 1) { grabs++; holdT = 0; } else Lift(); }
    }
    void Lift() { if (ride != null) RideOut(true); JackStop(); meUp = null; Fined(); if (car != null) { car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; InOut(); } me.Cut(false); cinit = false; liftT = 0; liftMoved = false; timesLifted++; Banner("LIFTED", Pick(Here.Lift)); hunted = false; pvx = pvy = 0; aiming = false; gun.Visible = dot.Visible = false; At("bump", px, py, .5f, 1.3f); }

    /// true while they have him: hands up, everything goes black, and he's out again at the nearest barracks
    bool Nicked(double dt)
    {
        if (liftT < 0) return false; liftT += dt; pvx = pvy = 0;
        if (!liftMoved)
        {
            if (meRag != null) { meRag.Update((float)dt, sims); var q = meRag.Mid; px = meRag.Ax + q.X; py = meRag.Ay + q.Z; me.Lay(meRag.M, meRag.Ax, meRag.Ah, meRag.Ay); }
            else { double g = Footing(px, py); if (boat != null) boat.V = boat.Vx = boat.Vy = 0; me.Show(px, py, g, pface, 0, dt); var m = me.Take(); var f = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); var r = new Vector3(-f.Z, 0, f.X); float up = (float)Math.Min(1, liftT * 3); foreach (int s in new[] { -1, 1 }) { var top = Rag.Joint(m, s > 0 ? Rag.ArR : Rag.ArL, s > 0 ? Rag.SR : Rag.SL); Rag.Reach(m, s > 0, top + Vector3.Up * (-8 + 16 * up) + r * (s * 3.4f) + f * (3 * (1 - up) + 1.2f), r * s); } me.Lay(m, px, g, py); }
            black.Visible = true; black.Color = new Color(0, 0, 0, (float)Math.Clamp((liftT - 1.6) / .8, 0, 1));
            if (liftT > 2.5)
            {
                liftMoved = true; boat = null; swims = false; meRag = null; me.Mend(); Feel.Town b = null; if (inRoom != null) (px, py) = Street(); double bd = 1e18; foreach (var q in feel.Towns) if (Array.IndexOf(Here.Stations, q.Name) >= 0) { double d = Far(q.X, q.Y, px, py); if (d < bd) { bd = d; b = q; } } if (noKeys) PalBeside(pal.Car?.Sim.X ?? pal.Px, pal.Car?.Sim.Y ?? pal.Py, pal.Pface, 60); else if (b != null) { StandBy(b.X, b.Y); liftedAt = b.Name; } Push(ref px, ref py, 7, true); life = 100; wind = 1; weapon = 0; loadT = 0; hurtT = -99; cinit = false; AllForgiven(); foreach (var q in cops) if (q.Do != Beat.Taken) Off(q); foreach (var w in law) Home(w); foreach (var w in folk) if (w.Mood == Mood.Fight) w.Mood = Mood.Calm;
            }
            return true;
        }
        me.Show(px, py, feel.Ground(px, py), pface, 0, dt); if (black.Color.A >= 1 && liftT < 14 && !(liftT > 4 && valley.Has(px, py))) return true; black.Color = new Color(0, 0, 0, Math.Max(0, black.Color.A - (float)dt * 1.4f * .999f)); if (black.Color.A > 0) return true; black.Visible = false; liftT = -1; me.Cut(first); cinit = false; Say(lostSay != "" ? lostSay : Pick(Here.Out)); return false;
    }

    // a car out of the traffic that he took and left: once it's well out of sight somebody has come for it
    int orphanI; void Orphans() { if (cars.Count == 0) return; var c = cars[orphanI++ % cars.Count]; if (AtWheel(c) || c == mine || parks.Contains(c) || c.Kept || c.In.Exists(r => r.Put) || CopOf(c) != null || JobOf(c) != null || drivers.Exists(d => d.C == c)) return; var h = Him(); if (Far(c.Sim.X, c.Sim.Y, h.x, h.y) < 2600 || Seen(c.Sim.X, c.Sim.Y)) return; int i = Ahead(h.x, h.y, 2000); if (i < 0) return; c.Sim.Player = false; Clear(c, true); var n = new Traffic.Driver { C = c, V0 = c.Kind.Name == "tractor" ? 110 : Dice(165, 245) }; traffic.Put(n, i); drivers.Add(n); }
    /// he's about to get into a car. Whose is it?
    void Nick(Car c)
    {
        Lift(c); if (gardaOff || c == mine) return; if (CopOf(c) is { } q) { if (q.Do == Beat.Taken) return; Out(q, 2, true); q.Do = Beat.Taken; q.In = 0; Say(q.F.Taken); Crime(c.Sim.X, c.Sim.Y, 4); return; }
        if (c.Held == null && !drivers.Exists(d => d.C == c)) return; c.Sim.Speed *= .3; Crime(c.Sim.X, c.Sim.Y, 2.3);   // (whoever was driving it has been put out on the road: Evict in SeatsOut.cs)
    }
}
