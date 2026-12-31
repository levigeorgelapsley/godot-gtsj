using Godot;
using System;
using System.Collections.Generic;

/// --chavs (--headless, --fixed-fps 60): where the chavs of Letterkenny stand, buying a bag and being refused one, the money, twice as fast on his feet and with his fists, no way through a wall at it, wearing off, and gone when he's killed or lifted. Ends with 0, or 1 if anything's wrong
public partial class Main
{
    IEnumerator<double> chavRun; double chavRest; int chavBad;
    void ChavsTest(double dt)
    {
        if ((chavRest -= dt) > 0) return; chavRun ??= ChavTries().GetEnumerator(); if (chavRun.MoveNext()) { chavRest = chavRun.Current; return; }
        args.Remove("chavs"); GD.Print(chavBad == 0 ? "chavs: all as it should be" : $"chavs: {chavBad} WRONG"); GetTree().Quit(chavBad == 0 ? 0 : 1);
    }
    void ChavIs(string what, bool ok, string how = "") { GD.Print($"  {what}: {(ok ? "yes" : "NO")} {how}"); if (!ok) chavBad++; }
    IEnumerable<double> ChavTries()
    {
        void Keys(bool on) { foreach (var k in new[] { Key.W, Key.Shift }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = on }); }
        void Up() { PutAt(-139578, -9566); StandBy(px, py); pvx = pvy = 0; wind = 1; yaw = pface = Math.Atan2(-9878 + 9566, -139388 + 139578); cinit = false; }   // (up the street, with his back to them)
        void To() { PutAt(chavMid.x + Math.Cos(chavMid.a) * 9, chavMid.y + Math.Sin(chavMid.a) * 9); pvx = pvy = 0; cinit = false; }
        bool Says(string[] l) => chats.Exists(c => c.W != null && Array.IndexOf(ChavNames, c.W.Who) >= 0 && Array.IndexOf(l, c.S) >= 0);
        gardaOff = true; life = 100; ChavIs("the two of them say what they were told to", ChavTalks[0][0].s == "Dyou ever ride a doll on coke" && ChavTalks[0][1].s == "Mannn its such a good buzz liek" && ChavTalks[0][0].who != ChavTalks[0][1].who); ChavIs("there are bodies made for all of them", people.House.Count >= People.Chavs + ChavNames.Length, $"{people.House.Count}"); if (chavBad > 0) yield break;

        // ---- where they are
        Up(); for (int i = 0; i < 100 && !chavsOut; i++) yield return .1; ChavIs("they come out when he's in the town", chavsOut && chavs != null); if (!chavsOut) yield break; yield return .3;
        for (int i = 0; i < chavs.Length; i++)
        {
            var w = chavs[i]; double low = feel.LowNear(w.X, w.Y); GD.Print($"    {w.Who} at {w.X:0},{w.Y:0}, ground {feel.Ground(w.X, w.Y):0.0}"); ChavIs("  grown", w.B.Name is "man" or "woman" && !Young(w), w.B.Name); ChavIs("  in no wall, hedge or river", !feel.Inside(w.X, w.Y, 7) && low > 7 && !feel.Wet(w.X, w.Y, 0)); ChavIs("  on the footpath and not the road", feel.OnSide(w.X, w.Y, 34) && !feel.OnCars(w.X, w.Y, 2));
            ChavIs("  in nobody's door", !spots.Exists(s => Far(s.X, s.Y, w.X, w.Y) < 40)); ChavIs("  up and about", w.B.Root.Visible && w.Mood == Mood.Calm && folk.Contains(w)); for (int j = 0; j < i; j++) if (Far(w.X, w.Y, chavs[j].X, chavs[j].Y) < 12) ChavIs("  not on top of another", false);
        }

        // ---- how fast he is without it
        double Gone() => Math.Sqrt(pvx * pvx + pvy * pvy); Up(); double slow = 0, quick = 0; Keys(true); for (double t0 = t; t < t0 + 1.2;) { slow = Math.Max(slow, Gone()); yield return 0; } Keys(false); yield return .5;
        weapon = 0; int hits = 0, fast = 0; for (double t0 = t; t < t0 + 3;) { if (swingT > Now.Rate) { Trigger(); hits++; } yield return 0; }

        // ---- buying it
        life = 100; Forgiven(null); To(); yield return .3; ChavIs("he's offered a bag", offerNow.StartsWith("Buy a bag"), offerNow); money = BagCost - 1; Use(); ChavIs("not without the money", money == BagCost - 1 && cokeT <= 0 && Says(ChavSkint)); yield return .2;
        money = 200; stars = 2; Use(); ChavIs("nor with the guards after him", money == 200 && cokeT <= 0 && Says(ChavLaw)); Forgiven(null); yield return .2;
        SetCar(mine, chavMid.x + Math.Cos(chavMid.a) * 34, chavMid.y + Math.Sin(chavMid.a) * 34, chavMid.a + Math.PI / 2); GetIn(mine); yield return .2; ChavIs("nor out of a car", !offerNow.StartsWith("Buy a bag"), offerNow); InOut(); SetCar(mine, chavMid.x + 3000, chavMid.y, 0); To(); yield return .3;
        ChavIs("offered it again on his feet", offerNow.StartsWith("Buy a bag"), offerNow); Use(); ChavIs($"€{BagCost} for it, and it's in him", money == 200 - BagCost && cokeT > 45 && cokeT <= 60 && Says(ChavSold), $"€{money}, {cokeT:0} s"); yield return .2; Use(); ChavIs("and not another till that's done", money == 200 - BagCost && Says(ChavFull));

        // ---- what it does
        Up(); yield return .1; Keys(true); for (double t0 = t; t < t0 + 1.2;) { quick = Math.Max(quick, Gone()); yield return 0; } Keys(false); yield return .5; ChavIs("he runs twice as fast", slow > 100 && Math.Abs(quick / slow - 2) < .1, $"{slow:0}, then {quick:0}");
        life = 100; for (double t0 = t; t < t0 + 3;) { if (swingT > Now.Rate) { Trigger(); fast++; } yield return 0; } ChavIs("and hits twice as fast", hits > 4 && fast / (double)hits is > 1.7 and < 2.3, $"{hits} in three seconds, then {fast}");
        int inside = 0; foreach (var (ax, ay) in new[] { (-139707.0, -9363.0), (-139621.0, -9498.0), (-139804.0, -9206.0) }) foreach (int side in new[] { 1, -1 }) { px = ax; py = ay; for (int i = 0; i < 20; i++) { pvx = .843 * side * 244; pvy = .538 * side * 244; Strides(.033); if (feel.Inside(px, py, 1)) inside++; } } ChavIs("and never into a wall, on the slowest frame there is", inside == 0, $"{inside}");
        Up(); double least = 999, most = 0; for (double t0 = t; t < t0 + 1.5;) { least = Math.Min(least, cam.Fov); most = Math.Max(most, cam.Fov); yield return 0; } ChavIs("the picture beats, and gently", poundK > .9 && most - least is > 2 and < 6 && poundRed != null && poundRed.Modulate.A < .7f, $"{least:0.0} to {most:0.0}");

        // ---- wearing off
        cokeT = .2; yield return .6; ChavIs("it wears off, and he's slower for it", cokeT <= 0 && cokeDown > 0 && FootK < 1 && FistK == 1); cokeDown = .2; yield return .8; ChavIs("and then himself again", FootK == 1 && poundK < .01 && poundRed is { Visible: false } && Math.Abs(cam.Fov - 62) < 1.5f, $"{cam.Fov:0.0}");

        // ---- killed, and lifted
        CokeUp(); yield return .3; ChavIs("in him again", FootK == 2); Hurt(500, new Vector3(1, 0, 0), 30); yield return .2; ChavIs("gone when he's killed", cokeT <= 0 && cokeDown <= 0 && life <= 0); for (int i = 0; i < 200 && (MeDown || life <= 0); i++) yield return .1; ChavIs("and he comes back without it", life > 0 && FootK == 1);
        Up(); yield return .2; CokeUp(); yield return .3; Lift(); yield return .2; ChavIs("gone when he's lifted", cokeT <= 0 && FootK == 1); for (int i = 0; i < 250 && liftT >= 0; i++) yield return .1; ChavIs("and let out again", liftT < 0);

        // ---- one of them killed: the rest want nothing to do with him, and all four are there when he's been away
        life = 100; Forgiven(null); Up(); for (int i = 0; i < 100 && !chavsOut; i++) yield return .1; if (!chavsOut) { ChavIs("there after that", false); yield break; } yield return .3; Harm(chavs[1], 500, new Vector3(1, 0, 0), 60, new List<(Vector3 at, int zone)>(), -1, false); yield return .3; ChavIs("one can be killed", chavs[1].Mood == Mood.Dead && t - chavHurt < 2); money = 200; cokeT = 0; Forgiven(null);
        { var w = chavs[2]; w.Mood = Mood.Calm; ChavDeal(w); ChavIs("and they'll not sell to him after it", money == 200 && cokeT <= 0 && Says(ChavSore)); }
        PutAt(ChavX + 3000, ChavY + 1500); yield return .3; ChavIs("they're away when he is", !chavsOut && Array.TrueForAll(chavs, o => !o.B.Root.Visible)); Up(); for (int i = 0; i < 100 && !chavsOut; i++) yield return .1; yield return .2; ChavIs("and all four back when he's back, good as new", chavsOut && Array.TrueForAll(chavs, o => o.B.Root.Visible && o.Mood == Mood.Calm && o.Life >= 100 && o.X < 1e6));
        Up(); To(); chavHeard = 0; chavTalk = null; chavWait = 0; bool a1 = false, b1 = false; talk.Clear(); for (int i = 0; i < 120 && !b1; i++) { a1 |= Says(new[] { ChavTalks[0][0].s }); b1 |= a1 && Says(new[] { ChavTalks[0][1].s }); yield return .1; } ChavIs("the one asks and the other answers", a1 && b1);
    }
}
