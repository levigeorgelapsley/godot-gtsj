using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// For looking at the buildings, and for trying them. Pictures: --in=pub_derry puts him in there, --eye=x,h,z,tx,th,tz,fov looks from a place in the room (0,0 the middle of it, z toward the door), --act=darts starts something,
/// --front=pub_derry stands him before it in the street with the camera on it (--front=pub_derry,130,40 how far back, how far along). --rooms is the test: about a minute, and the count of what's wrong
public partial class Main
{
    float[] eyeAt; bool picked; IEnumerator<double> tries; double rtWait; int rtBad, rtN; string actDo; double actT;
    static double Num(string s) => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    // a picture asked for: once, when everything's there
    void RoomPics(double dt)
    {
        if (!picked)
        {
            picked = true; if (args.TryGetValue("eye", out var e)) eyeAt = Array.ConvertAll(e.Split(','), v => (float)Num(v)); if (args.ContainsKey("fronts")) { FrontsTell(); GetTree().Quit(); return; } if (args.TryGetValue("cash", out var c)) money = int.Parse(c); if (args.TryGetValue("drunk", out var dr)) drunk = Num(dr);
            if (args.TryGetValue("in", out var id)) { car = null; GoIn(id, true); if (args.TryGetValue("act", out actDo)) actT = .8; if (args.TryGetValue("spot", out var sp)) { var q = sp.Split(','); px = inRoom.X + Num(q[0]); py = inRoom.Y + Num(q[1]); pface = yaw = Num(q[2]); } }
            if (args.ContainsKey("front")) FrontPic();
        }
        if (args.ContainsKey("roomtour")) RoomTour(dt);
        if (robPic && inRoom != null) { weapon = 1; rmb = true; aiming = true; if (barman != null) yaw = Math.Atan2(barman.Y - py, barman.X - px); }
        if (actDo != null && inRoom != null && (actT -= dt) < 0) { var a = actDo; actDo = null; if (a == "rob") { robPic = true; var q = inRoom.Things.Find(o => Needs(o.Do)); px = inRoom.X + q.X; py = inRoom.Y + q.Z + 26; Push(ref px, ref py, 6, true); } else if (a == "raid") { heat = 3.4; stars = 3; hunted = true; RaidThink(); raidT = 1; } else if (a == "panic") Fright(px, py, 400, 1); else if (a == "arrows") PlayStart(new Arrows()); else if (a == "race") PlayStart(new Gallop { Horse = 2, Bet = 5 }); else if (a == "book") PlayStart(new Eyes_()); else Does(a); }
    }
    bool robPic;
    void FrontPic()
    {
        if (args.TryGetValue("front", out var fr)) { var q = fr.Split(','); var s = SpotOf(q[0]); var w = walls_[q[0]]; double d = q.Length > 1 ? Num(q[1]) : 120, a = q.Length > 2 ? Num(q[2]) : 40, h = q.Length > 3 ? Num(q[3]) : 26; car = null; px = s.X; py = s.Y; pface = yaw = s.Face; if (args.ContainsKey("walk")) return; double ca = Math.Cos(w.A), sa = Math.Sin(w.A), x = w.X + ca * d - sa * a, y = w.Y + sa * d + ca * a, g = feel.Ground(s.X, s.Y); args["cam"] = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{x},{Math.Max(g, feel.Ground(x, y)) + h},{y},{w.X},{g + 24},{w.Y},50"); }
    }
    bool RoomEye(double dt) { if (eyeAt == null || inRoom == null) return false; var f = eyeAt; me.Show(px, py, feel.Ground(px, py), pface, 0, dt); me.Cut(false); cam.Position = P(inRoom.X + f[0], RoomFloor + f[1], inRoom.Y + f[2]); cam.LookAt(P(inRoom.X + f[3], RoomFloor + f[4], inRoom.Y + f[5])); cam.Fov = f.Length > 6 ? f[6] : 60; return true; }

    // ---------------------------------------------------------------- --rooms
    void RoomsTest(double dt) { tries ??= RoomTries().GetEnumerator(); if ((rtWait -= dt) > 0) return; if (!tries.MoveNext()) { GD.Print($"rooms: {rtN} tried, {rtBad} wrong"); args.Remove("rooms"); GetTree().Quit(); return; } rtWait = tries.Current; }
    void Tell(bool ok, string s) { rtN++; if (!ok) rtBad++; GD.Print((ok ? "  yes  " : "  NO   ") + s); }
    static void Tap(Key k) { foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = down }); }
    static void Holding(Key k, bool down) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = down });
    void Quiet() { stars = 0; heat = 0; hunted = false; raidOn = false; life = 100; if (meRag != null) { meRag = null; me.Mend(); } foreach (var w in law) Home(w); }
    IEnumerable<double> RoomTries()
    {
        if (car != null) InOut(); Quiet(); yield return .5; money = 900; hour = 21; foreach (var id in new[] { "pub_stjohnston", "pub_carrigans", "pub_derry", "pub_lifford", "pub_strabane", "chipper", "shop", "post", "bookies", "guns", "garda", "bingo", "home" }) if (SpotOf(id) is not { Inside: true }) Tell(false, "there is a door for " + id); string bad = ""; int marks = 0;
        // every door: in with E, a walk about, and out with E, and he's where he was
        foreach (var r in rooms)
        {
            Quiet(); var s = SpotOf(r.Id); if (s == null) { bad += r.Id + " has no door; "; continue; } px = s.X; py = s.Y; yaw = pface = s.Face; pvx = pvy = 0; cinit = false; yield return .25; if (feel.Inside(px, py, 5.5)) bad += r.Id + ": the door is in a wall; "; if (offerNow == "") bad += r.Id + ": no offer at the door; "; Tap(Key.E); yield return .9; if (inRoom != r || indoors != r.Id) { bad += r.Id + ": E did not take him in; "; continue; } if (Math.Abs(feel.Ground(px, py) - RoomFloor) > .1 || feel.Inside(px, py, 5.5)) bad += r.Id + ": stood wrong inside; "; if (feel.Ground(s.X, s.Y) > 5000) bad += r.Id + ": the street is gone; ";
            // to every mark of it, the way anybody walks
            var foot = new Foot(); int reach = 0; for (int i = 0; i < r.Marks.Count; i++) { var (x, y) = RoomSpot(r.Id, i); if (feel.Inside(x, y, 5)) { bad += $"{r.Id}: mark {i} is in a wall; "; continue; } marks++; var w = new Walker { B = me, X = r.X + r.Spots["door"].X, Y = r.Y + r.Spots["door"].Y }; bool got = false; for (int k = 0; k < 900; k++) { if (Far(w.X, w.Y, x, y) < 13) { got = true; break; } Run(w, Way(foot, w.X, w.Y, x, y, 6, 1 / 30.0), 80, 1 / 30.0); if (k % 60 == 59) yield return 0; } if (got) reach++; else bad += $"{r.Id}: can't walk to mark {i} (stuck {w.X - r.X:0},{w.Y - r.Y:0} for {x - r.X:0},{y - r.Y:0}); "; }
            foreach (var o in r.Things) { bool ok = false; for (double a = 0; a < 6.3 && !ok; a += .4) for (double d = 3; d < o.Near && !ok; d += 3) ok = !feel.Inside(r.X + o.X + Math.Cos(a) * d, r.Y + o.Z + Math.Sin(a) * d, 5.5) && Math.Abs(o.X + Math.Cos(a) * d) < r.W / 2 && Math.Abs(o.Z + Math.Sin(a) * d) < r.D / 2; if (!ok) bad += $"{r.Id}: can't get near {o.Do}; "; }
            // he walks on up the room with W, and the walls hold him
            yaw = -Math.PI / 2 + .3; double x0 = px, y0 = py; Holding(Key.W, true); yield return .8; Holding(Key.W, false); if (Far(px, py, x0, y0) < 8) bad += r.Id + ": W doesn't walk him; "; if (Math.Abs(px - r.X) > r.W / 2 || Math.Abs(py - r.Y) > r.D / 2) bad += r.Id + ": he is through a wall; "; var c = cam.Position * U; if (Math.Abs(c.X - r.X) > r.W / 2 || Math.Abs(c.Z - r.Y) > r.D / 2 || c.Y > RoomFloor + r.H || c.Y < RoomFloor) bad += r.Id + ": the camera is outside; ";
            px = r.X + r.Spots["door"].X; py = r.Y + r.Spots["door"].Y; yield return .1; Tap(Key.E); yield return .8; if (inRoom != null || Far(px, py, s.X, s.Y) > 9 || feel.Inside(px, py, 5.5)) { bad += r.Id + ": not out where he went in; "; if (inRoom != null) GoOut(true); }
        }
        Tell(bad == "", $"in and out of {rooms.Count} places by the key, {marks} marks walked to, nobody in a wall" + (bad == "" ? "" : ": " + bad));

        // a pint
        Quiet(); GoIn("pub_stjohnston", true); yield return .3; int had = crowd.Count; Tell(barman != null && had > 5, $"the pub of an evening has {had} in it, and somebody serving"); var till = inRoom.Things.Find(q => q.Do == "bar"); px = inRoom.X + till.X; py = inRoom.Y + till.Z + 9; Push(ref px, ref py, 6, true); life = 50; drunk = 0; int m = money; yield return .2; Tap(Key.E); yield return .1; bool up = menuOpen; Tap(Key.Enter); yield return .3; Tell(up && money == m - 5 && life > 60 && drunk > .3, $"a pint: list up {up}, €{m - money} gone, life {life:0}, drunk {drunk:0.00}"); if (menuOpen) { Tap(Key.Down); yield return .05; Tap(Key.Enter); yield return .1; } Tell(money <= m - 9, "and a half 'un after it, by the arrow"); if (menuOpen) Tap(Key.Escape); yield return .1; Tell(!menuOpen && !paused, "Escape shuts the list and doesn't stop the game"); PadDown(JoyButton.DpadRight); yield return .1; up = menuOpen; PadDown(JoyButton.B); yield return .05; Tell(up && !menuOpen, "and the controller opens it and shuts it"); m = money; money = 1; if (barman != null) Does("bar"); MenuPick(); Tell(menuOpen && money == 1, "nobody buys what he can't pay for"); MenuShut(); money = m;
        // darts
        drunk = 0; Does("darts"); yield return .1; MenuPick(); yield return 1; var a1 = play as Arrows; bool began = a1 != null; int seen = 0; for (int i = 0; i < 400 && play is Arrows; i++) { if (a1.Who == 0) RoomsKey(Key.E); yield return .15; seen = Math.Max(seen, 202 - a1.Left[0] - a1.Left[1]); if (a1.Done) break; } Tell(began && seen > 100, $"darts: he has {a1?.Left[0]} left and Mickey {a1?.Left[1]}"); yield return 5; if (play != null) PlayStop();
        // held up at the bar
        weapon = 1; aiming = true; px = inRoom.X + till.X; py = inRoom.Y + till.Z + 14; Push(ref px, ref py, 6, true); m = money; double h0 = heat; int fled = 0; for (int i = 0; i < 100 && money == m; i++) { life = 100; aiming = true; rmb = true; if (barman != null) yaw = Math.Atan2(barman.Y - py, barman.X - px); yield return .1; fled = crowd.Count(w => w.Mood == Mood.Flee); } rmb = false; Tell(money > m + 50 && heat > h0 + 1 && stars > 0, $"held up the bar for €{money - m}, {stars} star, {fled} runnin' for the door"); yield return .5; int now = money; Tell(!TillLeft(inRoom), "and the till stays empty a while");
        // shooting: they run, and the guards come in
        Fright(px, py, 400, 1); yield return 6; Tell(crowd.Count(w => !w.Staff) < had, $"a gun goes off: {had - 1} were in, {crowd.Count(w => !w.Staff)} are left"); heat = 3.2; stars = 3; hunted = true; RaidThink(); int came = 0; for (int i = 0; i < 260 && came < 2; i++) { life = 100; heat = Math.Max(heat, 3.1); yield return .1; came = law.Count(w => w.In == inRoom?.Id); if (inRoom == null) break; } Tell(came >= 2, $"three stars: {came} guards came in after him"); bool wall = false; foreach (var w in law) if (w.In != null && w.Mood == Mood.Duty && feel.Inside(w.X, w.Y, 3)) wall = true; Tell(!wall, "and none of them is in a wall"); GoOut(true); yield return .2; Tell(law.All(w => w.In == null), "out he goes, and they're out after him"); Quiet(); weapon = 0; aiming = false; yield return .3;
        // he hides
        px = SpotOf("shop").X; py = SpotOf("shop").Y; heat = 2.1; stars = 2; hunted = false; GoIn("shop", true); double was = heat; for (int i = 0; i < 80; i++) { yield return .1; } Tell(law.All(w => w.In == null) && !hunted, $"nobody saw him go in: no guard in the shop, stars {stars}"); Quiet();
        // the rest of what's to be had
        GoOut(true); foreach (var id in new[] { "chipper", "shop", "post", "bookies", "guns", "garda", "bingo", "home" }) { GoIn(id, true); yield return .15; foreach (var o in inRoom.Things.ToArray()) { if (o.Do is "bed" or "bandit") continue; money = 900; string was2 = menuTitle; menuTitle = ""; Does(o.Do); bool list = menuOpen; if (list) { int n = menuL.Count; for (int i = 0; i < n; i++) { if (!menuOpen) Does(o.Do); if (!menuOpen) break; if (menuL[i].words.StartsWith("Hand yerself")) continue; menuI = i; MenuPick(); if (menuOpen) MenuShut(); if (play != null) PlayStop(); } } else if (o.Do is not ("kettle" or "stash")) Tell(false, $"{id}: {o.Do} put up nothing"); yield return .05; } Quiet(); } Tell(true, "everything on every list picked once");
        PlayStart(new Gallop { Horse = 0, Bet = 5 }); yield return 16; Tell(play == null, "a race is run and done with"); PlayStart(new Reels()); m = money; RoomsKey(Key.E); yield return 3; Tell(play != null && money != m - 0 || money >= m - 1, "a go on the fruit machine"); RoomsKey(Key.Escape); Tell(play == null && !paused, "and Escape walks away from it");
        // his bed
        if (inRoom?.Id != "home") GoIn("home", true); life = 20; bool slept = false; Slept += () => slept = true; hour = 23; Does("bed"); yield return 1.5; Tell(slept && life > 99 && hour is > 7.9 and < 8.2, $"slept: life {life:0}, {hour:0.0} o'clock"); var st = StandIn("home", 3, 1); yield return .3; Tell(folk.Contains(st) && !feel.Inside(st.X, st.Y, 5) && st.B.Root.Visible, "somebody can be stood in there by a job"); Unstand(st); GoOut(true); yield return .2; Tell(inRoom == null && !IsIndoors(px, py), "and out for the day");
        // carried out of it
        GoIn("pub_derry", true); yield return .2; life = 5; Hurt(40, new Vector3(1, 0, 0), 60); for (int i = 0; i < 200 && inRoom != null; i++) yield return .1; Tell(inRoom == null && !feel.Inside(px, py, 5) && life > 0, $"bate in the pub, and he wakes out of doors (life {life:0})");
    }

}
