using Godot;
using System;
using System.Collections.Generic;

/// The jobs: how one goes from start to finish. JobList.cs has what they are and every word said in them, JobFolk.cs the people and cars made for them, JobHud.cs what's shown, JobSave.cs what's kept, JobTest.cs plays them all through (--jobs).
/// A job is a list of steps. A step says what's to be done (Do), where, in what, and how long there is; what happens as it starts (On) and once it's done (End). A step marked Check is a place to try again from
public partial class Main
{
    /// Go: get there. Ride: get into a car. Use: press the key at a place. Beat: everybody in Run.Foes beaten. Tail: keep behind a car without being seen. Race: the gates in order before the others. Stop: put a car off the road. Lose: no stars. Catch: a man on foot. Fetch: somebody gets in. Stay: be there so long. Wait: whatever Tick says
    enum Do { Go, Ride, Use, Beat, Tail, Race, Stop, Lose, Catch, Fetch, Stay, Wait }
    class Step
    {
        public Do Kind; public string Text; public Func<string> Words; public Func<(double x, double y)> To; public double R = 95; /// the car he has to be in for it: one of the job's own by name, "any", "foot" (none), or null (it doesn't matter)
        public string Ride; public bool Slow = true, Check; /// seconds: starts the clock. Less than 0 stops it
        public double Time; public string Late; public (string who, string words)[] Say; public Action On, End; public Func<double, bool> Tick; /// the room it's in, if there is one there to go into; the words by the key; how long to stay; who gets in
        public string In, Ask, Who; /* which of the room's places to stand (Room.Marks) */ public int Mark; public double Secs; public bool Armed; /// how fast the robot in the tests may go (it isn't told off by what he's carryin')
        public double Top = 620;
    }
    class Job { public string Id, Name, Who; public string[] After = Array.Empty<string>(); public int Pay; public bool Side; public (string who, string words)[] Intro, Outro; public Func<JobRun, List<Step>> Make; }
    /// a job being done
    class JobRun
    {
        public Job J; public List<Step> S; public int K, From; public double Clock, Since, Bar = -1, V, Lost; public string BarName = "", Count = ""; public bool Again, Off, BarGood = true; public int N, Pay; public readonly Dictionary<string, JobCar> Cars = new(); public readonly Dictionary<string, Walker> Men = new(); public readonly List<Walker> Foes = new(); public readonly List<string> Aboard = new(); /// what mustn't be bumped
        public JobCar Frail; public Car Lift; public (double x, double y)[] Gates; public string Rode; public Step Now => K >= 0 && K < S.Count ? S[K] : null; public Snap At;
    }
    /// how things stood when he came to a place to try again from
    record Snap(double X, double Y, double Face, string Car, double Clock, int Pay);

    JobRun run; (Job j, int k, Snap at, string why)? again; double againT; readonly Dictionary<string, int> done = new(); bool jobsOff, hush; double veilT; ColorRect veil; string failWhy = "";
    bool Did(string id) => done.ContainsKey(id); bool OpenJob(Job j) { if (!j.Side && Did(j.Id)) return false; foreach (var a in j.After) if (!Did(a)) return false; return true; }
    Job JobOf(string id) => jobs.Find(j => j.Id == id);
    /// what somebody has for him: the story first, and whatever can be done over and over after that
    Job Has(string who) { Job side = null; foreach (var j in jobs) if (j.Who == who && OpenJob(j)) { if (!j.Side) return j; side = j; } return side; }

    void JobsMake()
    {
        foreach (string s in new[] { "gore", "brawl", "pile", "fall", "spin", "glass", "showroom", "purse", "smuggle", "trade", "jack", "over", "rise", "boke", "clicks", "pad", "play", "drive", "ears", "folk", "hudkeys", "chase", "border", "bordersign", "nature", "nojobs" }) jobsOff |= args.ContainsKey(s);
        keeps["jobs"] = (() => { var l = new List<string>(); foreach (var (k, n) in done) l.Add($"{k}:{n}"); return string.Join(",", l); }, s => { done.Clear(); foreach (var q in s.Split(',', StringSplitOptions.RemoveEmptyEntries)) { var f = q.Split(':'); done[f[0]] = f.Length > 1 && int.TryParse(f[1], out int n) ? n : 1; } });
        // (a car the job needs, gone up in smoke: that's the end of it. One that he was only to stop is stopped)
        CarBlown += c => { if (run is not { } r || JobOf(c) is not { Loose: false } q) return; q.Hp = 0; q.Mode = Drive.Parked; foreach (var (k, v) in r.Cars) if (v == q && k != "run" && k != "chaser" && !k.StartsWith("rival") && !k.StartsWith("goon")) { Fail($"That's {q.Name} blown to bits"); return; } };
        JobList(); JobPlaces(); KeepMake(); JobHudMake(); if (!jobsOff) CastMake(); if (!jobsOff || args.ContainsKey("nature")) RaMake(); TreeExiting += () => KeepNow(true); Slept += () => { if (run == null) KeepNow(); };
        var l = new CanvasLayer { Layer = 2 }; AddChild(l); veil = new ColorRect { Color = Colors.Black, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }; veil.SetAnchorsPreset(Control.LayoutPreset.FullRect); l.AddChild(veil);
    }

    // ---------------------------------------------------------------- beginning, going on, ending
    void Begin(Job j)
    {
        if (run != null) return; again = null; HoldPin(); run = new JobRun { J = j, K = -1, Pay = j.Pay }; run.S = j.Make(run); Title(j.Name, j.Side ? "A wee job on the side" : "", false); talk.Clear(); Speaks(j.Intro); StepNext();
    }
    void StepNext()
    {
        var r = run; r.Now?.End?.Invoke(); if (run != r) return; r.K++; if (r.Now == null) { Win(); return; } if (r.K > 0) At("tick", Him().x, Him().y, .8f, 1.3f); StepStart(false);
    }
    void StepStart(bool over)
    {
        var r = run; var s = r.Now; if (!over && (s.Check || r.K == 0)) { r.From = r.K; r.At = Stood(); } r.Since = r.V = r.Lost = 0; r.Bar = -1; r.Count = ""; r.N = 0; r.Off = false; r.Rode = null; hush = s.Kind is Do.Beat or Do.Race or Do.Stop or Do.Catch; if (s.Time > 0) r.Clock = s.Time; if (s.Time < 0) r.Clock = 0; s.On?.Invoke(); if (run != r) return; if (!over) Speaks(s.Say); wordsT = 0;
    }
    Snap Stood() { var h = Him(); if (indoors != null && SpotOf(indoors) is { } sp) { h.x = sp.X; h.y = sp.Y; } string c = null; if (car != null) { c = car == mine ? "mine" : "any"; foreach (var (k, q) in run.Cars) if (q.C == car) c = k; } return new Snap(h.x, h.y, car?.Sim.Angle ?? pface, c, run.Clock, run.Pay); }
    void Win()
    {
        var r = run; var j = r.J; bool first = !Did(j.Id); done[j.Id] = done.GetValueOrDefault(j.Id) + 1; Tidy(); int pay = r.Pay; if (pay > 0) Earn(pay); Title(first && j.Id == "finale" ? "THE END. OR IS IT?" : "JOB DONE", pay > 0 ? $"€{pay} for ye. Don't spend it all in the one chipper" : "Not a penny in it. But they think well of ye", true); Speaks(j.Outro); foreach (float f in new[] { 523f, 659, 784, 1047 }) Synth(Sound.Wave.Sine, f, f, .22f, .22f, Him().x, Him().y, (f - 523) / 1500); KeepNow();
    }
    /// it has gone wrong. why: what he's told. He can go again from the last place marked for it
    void Fail(string why)
    {
        if (run == null) return; if (life <= 0) dyingInJob = true; var r = run; Tidy(); talk.Clear(); failWhy = why; again = (r.J, r.From, r.At, why); againT = 0; At("bump", Him().x, Him().y, .6f, .7f); if (liftT < 0 && !(meRag != null && life <= 0)) Banner("BOTCHED IT", why); failCard.QueueRedraw();
    }
    void Tidy() { foreach (var q in cars) if (q.Hold is { Job: true }) Unload(q); if (run is { Lift: { } l } r) foreach (var w in r.Aboard) TakeOut(l, KindOf(w)); LooseAll(); run = null; hush = false; FreePin(); title = null; }
    /// again from there: put back where he was, in what he was in, with everything the step needs made new
    void Retry()
    {
        if (again is not { } a || meRag != null || liftT >= 0 || run != null) return; again = null; JackStop(); UpOff(); if (car != null) { car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; InOut(); } CullLoose(true); Gone(); Outdoors(); AllForgiven(); life = 100; wind = 1; bannerAt = -99; HoldPin();
        var at = a.at with { Clock = a.at.Clock > 0 ? a.at.Clock + 20 : 0 };   // (a bit longer each time: he may have come there with next to nothing left on the clock)
        var r = run = new JobRun { J = a.j, K = a.k, From = a.k, At = at, Again = true, Clock = at.Clock, Pay = a.at.Pay }; r.S = a.j.Make(r); px = a.at.X; py = a.at.Y; pvx = pvy = 0; pface = yaw = a.at.Face; cinit = chase = false; veilT = 1.2; StepStart(true); if (run != r) return;
        Mend(mine); Car c = a.at.Car == null ? null : a.at.Car != "mine" && r.Cars.TryGetValue(a.at.Car, out var q) ? q.C : mine; if (c != null) { SetCar(c, a.at.X, a.at.Y, a.at.Face); Shift(c); GetIn(c); cinit = chase = false; foreach (var w in r.Aboard) PutIn(c, KindOf(w)); r.Lift = c; } else { Push(ref px, ref py, 7, true); if (Far(mine.Sim.X, mine.Sim.Y, px, py) > 330 && car == null) { var k = KerbCar(px, py, 160); SetCar(mine, k.x, k.y, k.a); } } if (r.Now is { Kind: Do.Beat, In: { } place } && SpotOf(place)?.Inside == true && car == null) GoIn(place, true); Title(a.j.Name, "Take two", false);
    }
    /// whoever was left over from the last go is away before the picture comes back: no walking about among the new ones
    void Gone() { for (int i = leaving.Count - 1; i >= 0; i--) Leave(leaving[i], true); }
    /// back out in the street, if he's in a room. AT THE JOIN: GoOut(true) here, which shuts the room and calls Inside(null) itself
    void Outdoors() { if (indoors != null) GoOut(true); }
    /// whoever he's carrying comes with him if he changes cars
    void Carried() { if (run is not { } r || car == null || car == r.Lift || r.Aboard.Count == 0) return; foreach (var w in r.Aboard) { if (r.Lift != null) TakeOut(r.Lift, KindOf(w)); PutIn(car, KindOf(w)); } r.Lift = car; }
    void SetCar(Car c, double x, double y, double a) { var s = c.Sim; s.X = x; s.Y = y; s.Angle = a; s.Speed = s.Vx = s.Vy = s.Steer = 0; foreach (var q in jcars) if (q.C == c) { q.Vx = q.Vy = 0; q.Skip = 3; } }

    // ---------------------------------------------------------------- every frame
    double openT; bool wasLifted;
    long jobTicks, jobTicksMost; int jobFrames; void JobsOn(double dt) { long a = System.Diagnostics.Stopwatch.GetTimestamp(); JobsOn2(dt); a = System.Diagnostics.Stopwatch.GetTimestamp() - a; if (run != null) { jobTicks += a; jobFrames++; if (a > jobTicksMost) jobTicksMost = a; if (args.ContainsKey("slow") && a > System.Diagnostics.Stopwatch.Frequency / 125) GD.Print($"    {a * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0} ms in step {run.K} of {run.J.Id}, {run.Since:0.0} s into it"); } }
    void JobsOn2(double dt)
    {
        if (!ready) return; KeepOn(dt); if (jobsOff) return; if (args.ContainsKey("jobs")) JobsTest(dt); if (args.ContainsKey("job")) JobLook(); if (veilT > 0) { veilT -= dt; if (veilT < .4 && !valley.Has(Him().x, Him().y) && veilT > -9) veilT = .4; veil.Visible = veilT > 0; veil.Color = new Color(0, 0, 0, (float)Math.Clamp(veilT / .4, 0, 1)); }
        CastOn(dt); JobCarsOn(dt); FoesOn(dt); Carried(); if (again != null) { againT += dt; if (meRag == null && liftT < 0 && againT > .8) Offer("Try it again", -1, Retry); if (againT > 45) again = null; } if (run == null) { Marking(); return; }
        var r = run; var s = r.Now; var h = Him(); if (liftT >= 0) { Fail(up ? "Lifted by the peelers, in the middle of it all" : "Lifted by the guards, in the middle of it all"); return; } if (meRag != null && life <= 0) { Fail("Ye got the tar bate out o' ye"); return; }
        if (!(veilT > .4)) { r.Since += dt; if (r.Clock > 0) { double was = r.Clock; r.Clock -= dt; if (r.Clock < 10 && Math.Ceiling(r.Clock) != Math.Ceiling(was)) At("tick", h.x, h.y, .8f); if (r.Clock <= 0) { Fail(s.Late ?? "Too slow. Ye'll be late for yer own funeral"); return; } } }
        bool ok = s.Tick != null && s.Tick(dt); if (run != r || r.Now != s) return; if (ok || StepOn(s, h, dt)) { if (run == r && r.Now == s) StepNext(); } Marking();
    }
    (double x, double y)? goal; bool goalCar; string bid = "";   // (where he's to go now, whether that's a car, and anything he should be told)
    bool InIt(string ride) => ride == null || (ride == "any" ? (car ?? this.ride) != null : ride == "foot" ? (car ?? this.ride) == null : run.Cars.TryGetValue(ride, out var q) && (car ?? this.ride) == q.C);
    /// is he there: at the spot, or in the room if there's one to go into
    bool There(Step s, (double x, double y) q, (double x, double y, double vx, double vy, double v) h, double r) => s.In != null && SpotOf(s.In)?.Inside == true ? indoors == s.In : Far(q.x, q.y, h.x, h.y) < r;
    bool StepOn(Step s, (double x, double y, double vx, double vy, double v) h, double dt)
    {
        var r = run; goal = null; goalCar = false; bid = ""; if (!InIt(s.Ride) && s.Kind != Do.Ride)
        {
            if (s.Ride == "foot") { goal = s.To?.Invoke(); if (goal is { } to && Far(to.x, to.y, h.x, h.y) > 420) return false; bid = h.v > 60 ? "Pull up, and get out" : "Get out"; return false; }
            if (r.Cars.TryGetValue(s.Ride, out var q)) { goal = (q.C.Sim.X, q.C.Sim.Y); goalCar = true; bid = "Get back into " + q.Name; if (Far(h.x, h.y, q.C.Sim.X, q.C.Sim.Y) > 2600) { Fail($"Ye left {q.Name} behind ye"); } return false; } bid = "Get into a car"; NearCar(h); return false;
        }
        switch (s.Kind)
        {
            case Do.Go: { var q = s.To(); goal = q; bool near = There(s, q, h, s.R + (car != null ? 25 : 0)); if (near && s.Slow && h.v > 75) { bid = "Pull up"; return false; } return near; }
            case Do.Ride: { if (InIt(s.Ride) && (car ?? ride) != null) return true; if (r.Cars.TryGetValue(s.Ride, out var q)) { goal = (q.C.Sim.X, q.C.Sim.Y); goalCar = true; } else NearCar(h); return false; }
            case Do.Use: { var q = s.In != null && indoors == s.In ? RoomSpot(s.In, s.Mark) : s.To(); goal = indoors == null ? q : null; if (car != null) { if (Far(q.x, q.y, h.x, h.y) < 260) bid = "Get out"; return false; } double d = Far(q.x, q.y, px, py); if (d < (s.Mark > 0 ? 20 : 42) && (s.In == null || SpotOf(s.In)?.Inside != true || indoors == s.In)) Offer(s.Ask, d * .5, () => { if (run == r && r.Now == s) StepNext(); }); return false; }
            case Do.Beat: { int left = 0; Walker near = null; double bd = 1e18; foreach (var w in r.Foes) if (!w.Foe.Out) { left++; double d = Far(w.X, w.Y, h.x, h.y); if (d < bd) { bd = d; near = w; } } if (near?.In != null) goal = indoors == near.In ? null : s.To(); else if (near != null && bd > 260) goal = (near.X, near.Y); if (r.Count == "" || !r.Count.Contains("wave")) r.Count = left > 0 ? $"{left} left" : ""; if (s.To != null && Far(s.To().x, s.To().y, h.x, h.y) > 1500) { r.Lost += dt; bid = "Get back there!"; goal = s.To(); if (r.Lost > 12) { Fail("Ye ran away on them"); return false; } } else r.Lost = 0; return left == 0 && s.Tick == null; }
            case Do.Wait: goal = s.In != null && indoors != s.In ? s.To?.Invoke() : null; return false;
            case Do.Lose: { if (stars == 0) return true; bid = ""; return false; }
            case Do.Fetch: return Fetching(s, h, dt);
            case Do.Stay: { var q = s.To(); goal = q; bool near = There(s, q, h, s.R); if (near && s.Armed && !Pulled()) { bid = byPad ? $"Get the gun out: {rb}" : "Get the gun out: Q"; near = false; } if (near) r.V += dt; r.Bar = Math.Clamp(r.V / s.Secs, 0, 1); return r.V >= s.Secs; }
            case Do.Tail: return Tailing(h, dt);
            case Do.Race: return Racing(s, h, dt);
            case Do.Stop: return Stopping(s, h, dt);
            case Do.Catch: return Catching(s, h, dt);
        }
        return false;
    }
    /// what the job wants done at a spot, player 2 can do as well
    void UseSays()
    {
        SmSays(); if (run is not { } r || r.Now is not { Kind: Do.Use } s || car != null || ride != null || veilT > 0) return; var q = s.In != null && indoors == s.In ? RoomSpot(s.In, s.Mark) : s.To(); double d = Far(q.x, q.y, px, py); if (d < (s.Mark > 0 ? 20 : 42) && (s.In == null || SpotOf(s.In)?.Inside != true || indoors == s.In)) Offer(s.Ask, d * .5, () => AsFirst(() => { if (run == r && r.Now == s) StepNext(); }));
    }
    /// has he a gun in his hands. (When Guns.cs has more of them than the shotgun: any of them, and not his fists)
    bool Pulled() => GunOut;
    void NearCar((double x, double y, double vx, double vy, double v) h) { Car b = null; double bd = 1e18; foreach (var c in cars) { if (Burnt(c) || Alight(c) || CopOf(c) != null || JobDriven(c) || JobOf(c) is { Mode: not Drive.Parked }) continue; double d = Far(c.Sim.X, c.Sim.Y, h.x, h.y) * (c == mine ? .3 : 1); if (d < bd && !Sunk(c)) { bd = d; b = c; } } if (b != null) { goal = (b.Sim.X, b.Sim.Y); goalCar = true; } }

    // ---- somebody waiting on a lift: pull up, and over they come
    bool Fetching(Step s, (double x, double y, double vx, double vy, double v) h, double dt)
    {
        var r = run; if (!r.Men.TryGetValue(s.Who, out var w)) return true; goal = (w.X, w.Y); if (w.Mood == Mood.Dead) { Fail($"{Called(s.Who)} won't be needin' the lift now"); return false; } if (w.Mood != Mood.Calm) { r.Lost += dt; return false; }
        double d = Far(w.X, w.Y, h.x, h.y); if (car == null) return false; if (car.Kind.Name == "tractor") { bid = "There's no room for two on a tractor"; w.Tv = 0; return false; } if (d > 210) { w.Tv = 0; return false; } if (h.v > 60) { bid = "Pull up"; w.Tv = 0; return false; }
        r.V += dt; var c = car.Sim; double sn = Math.Sin(c.Angle), k = Math.Cos(c.Angle), b = -(w.X - c.X) * sn + (w.Y - c.Y) * k > 0 ? 1 : -1; w.Go(c.X - sn * b * (c.Wid / 2 + 8), c.Y + k * b * (c.Wid / 2 + 8), 100); bid = "Hold on till they're in"; if (d > 36 && r.V < 9) return false; Aboard(s.Who); At("bump", c.X, c.Y, .35f, 1.3f); return true;
    }
    /// who's in with him by now (when it's gone back to, they have to be put there)
    void Riding(params string[] l) { foreach (var w in l) if (!run.Aboard.Contains(w)) { if (run.Men.Remove(w, out var q)) Leave(q, true); run.Aboard.Add(w); } }
    /// into the car he's in, or to be taken as being in it (when it's gone back to)
    void Aboard(string who) { var r = run; if (r.Men.Remove(who, out var w)) Leave(w); if (car != null) { if (r.Lift != car) Carried(); PutIn(car, KindOf(who)); r.Lift = car; } r.Aboard.Add(who); }
    /// and out again, off to somewhere
    Walker Ashore(string who, (double x, double y) to) { var r = run; r.Aboard.Remove(who); var h = Him(); if (r.Lift != null) TakeOut(r.Lift, KindOf(who)); double a = car?.Sim.Angle ?? pface; var w = Actor(who, h.x + Math.Sin(a) * 30, h.y - Math.Cos(a) * 30, a); w.Go(to.x, to.y, 60); return w; }

    // ---- behind somebody, not too near and not too far
    bool Tailing((double x, double y, double vx, double vy, double v) h, double dt)
    {
        var r = run; var q = r.Cars["tail"]; var c = q.C.Sim; double d = Far(c.X, c.Y, h.x, h.y); goal = null; if (q.There) return true; if (q.Hp < 92) { Fail("Ye ran into the very man ye were followin'"); return false; }
        // in his mirror: right up behind him, or near and in plain sight. The horn and the gun are no help
        double ahead = (h.x - c.X) * Math.Cos(c.Angle) + (h.y - c.Y) * Math.Sin(c.Angle), up = d < 190 ? .34 : d < 330 ? .10 : ahead > 60 && d < 700 ? .12 : -.075; if ((t - hornAtT < .3 || t - fireT < .3) && d < 700) up += 1.4; r.V = Math.Clamp(r.V + up * dt, 0, 1); r.Bar = r.V; r.BarName = "HE SMELLS A RAT"; r.BarGood = false; bid = d < 330 ? "Ye're too close! Drop back" : d > 1150 ? "Ye're losin' him" : ""; if (r.V >= 1) { Fail("He's copped ye. He gave ye a wave and all"); return false; }
        r.Lost = d > 1600 ? r.Lost + dt : Math.Max(0, r.Lost - dt); if (r.Lost > 9 || d > 4200) { Fail("Ye lost him. A man doin' thirty"); return false; } return false;
    }
    double hornAtT = -9;

    // ---- the gates in order. The others are in Run.Cars under any name with "rival" in it
    bool Racing(Step s, (double x, double y, double vx, double vy, double v) h, double dt)
    {
        var r = run; if (r.Since < 3.2) { int n = (int)Math.Ceiling(3.2 - r.Since); if (n != (int)Math.Ceiling(3.2 - r.Since + dt) && n <= 3) { At("tick", h.x, h.y, 1, .8f); Title(n.ToString(), "", false); } if (h.v > 120 && r.Since < 2.4) { r.Since = 3.2; title = null; Speak("Everybody", "FALSE START! ...Ach, go on then!"); } } else if (!r.Off) { r.Off = true; Title("GO!", "", true); foreach (var (k, q) in r.Cars) if (k.StartsWith("rival")) q.Mode = Drive.Dash; At("horn_polo", h.x, h.y, .8f, 1.4f); }
        var g = r.Gates[r.N]; goal = g; double left = Left(r, r.N, h.x, h.y); int place = 1; foreach (var (k, q) in r.Cars) if (k.StartsWith("rival"))
            {
                double his = Left(r, q.Gate, q.C.Sim.X, q.C.Sim.Y), gap = his - left; if (his < left) place++; if (q.Gate < r.Gates.Length - 1 && Far(q.C.Sim.X, q.C.Sim.Y, r.Gates[q.Gate].x, r.Gates[q.Gate].y) < 260) q.Gate++; q.V = Math.Clamp(q.Quick + gap * .055, q.Quick * .74, q.Quick * 1.18);   // (well in front he eases off, and well behind he finds something)
                if (q.There) { Fail($"{Called(q.Who)} got there first. There'll be no livin' with that"); return false; }
            }
        r.Count = $"{Nth(place)} of {1 + Rivals(r)}"; if (Far(g.x, g.y, h.x, h.y) < 190) { r.N++; At("tick", h.x, h.y, 1, 1.5f); if (r.N >= r.Gates.Length) { r.V = place; r.N--; return true; } } return false;
    }
    static int Rivals(JobRun r) { int n = 0; foreach (var k in r.Cars.Keys) if (k.StartsWith("rival")) n++; return n; } static double Left(JobRun r, int gate, double x, double y) { double l = 0; for (int i = gate; i < r.Gates.Length; i++) { l += Far(x, y, r.Gates[i].x, r.Gates[i].y); x = r.Gates[i].x; y = r.Gates[i].y; } return l; } static string Nth(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => n + "th" };

    // ---- a car that has to be stopped: battered till it gives up, or boxed in
    bool Stopping(Step s, (double x, double y, double vx, double vy, double v) h, double dt)
    {
        var r = run; var q = r.Cars["run"]; var c = q.C.Sim; double d = Far(c.X, c.Y, h.x, h.y); goal = (c.X, c.Y); goalCar = true; r.Bar = Math.Max(0, q.Hp / 100); r.BarName = q.Label; r.BarGood = false; if (q.There) { Fail($"{Called(q.Who)} got clean away"); return false; }
        r.V = Math.Abs(c.Speed) < 30 && d < 150 && r.Since > 6 ? r.V + dt : Math.Max(0, r.V - dt); r.Lost = d > 2400 ? r.Lost + dt : 0; bid = d > 1700 ? "He's gettin' away on ye!" : ""; if (r.Lost > 10 || d > 5200) { Fail($"{Called(q.Who)} got clean away"); return false; }
        // (a wee bit slower the longer it goes on: nobody should be chasing one man all night)
        q.V = q.Quick * (d < 260 ? .92 : d > 1200 ? .72 : .86) * Math.Max(.7, 1 - r.Since / 400) * (.8 + .2 * q.Hp / 100); if (q.Hp > 0 && r.V < 3) return false; q.Mode = Drive.Parked; q.Hp = Math.Max(q.Hp, 1); return true;
    }
    // ---- a man on foot. He's quick, but he hasn't the puff
    bool Catching(Step s, (double x, double y, double vx, double vy, double v) h, double dt)
    {
        var r = run; var w = r.Men["keeper"]; double d = Far(w.X, w.Y, h.x, h.y); goal = (w.X, w.Y); if (w.Mood == Mood.Dead) { Fail("He'll tell ye nothin' now"); return false; } if (w.Rag != null || w.Mood == Mood.Down) return d < 60; if (w.Mood != Mood.Calm) w.Mood = Mood.Calm;
        r.V += dt; double phase = r.V % 9; bool puffed = phase > 5.6; bid = puffed ? "He's out o' puff! NOW!" : d > 550 ? "He's gettin' away on ye!" : ""; if (r.Gates != null && r.N < r.Gates.Length) { var g = r.Gates[r.N]; if (Far(g.x, g.y, w.X, w.Y) < 30) r.N++; else w.Go(g.x, g.y, puffed ? 38 : d > 500 ? 70 : 106); } else { Fail("He's away down an entry, and ye've lost him"); return false; }
        r.Lost = d > 1100 ? r.Lost + dt : 0; if (r.Lost > 6) { Fail("He's away, and ye're standin' there with a stitch"); return false; } if (d < 30 && car == null) Offer("Grab him by the collar", 0, () => { if (run == r && r.Now == s) { w.Tv = 0; Fell(w, new Vector3((float)Math.Cos(pface), .3f, (float)Math.Sin(pface)) * 90, .6f, .3f); w.Mood = Mood.Down; w.T = 4; StepNext(); } }); return false;
    }

    bool JobsKey(Key k)
    {
        if (again != null && k == Key.Backspace) { again = null; return true; } if (k is Key.Enter or Key.KpEnter or Key.E && Hush()) return true; return false;
    }
    bool JobsPad(JoyButton b)
    {
        if (again != null && b == JoyButton.Back) { again = null; return true; } if (again != null && b == JoyButton.LeftStick) { Retry(); return true; } if ((b == JoyButton.LeftStick || b == JoyButton.DpadRight && car == null) && Hush()) return true; return false;
    }
}
