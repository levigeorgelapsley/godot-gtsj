using System;
using System.Collections.Generic;

/// The two lots of police: the Garda in the Republic and the PSNI in the North, each with its own stars for him, its own cars and people, its own roads and its own way of putting things.
/// stars, heat, hunted and the rest of what Garda.cs keeps are always about the force on the side he's on. What the other lot have on him is put by here till he's back.
/// One star or two is left behind at the line. At three or more the other side is rung up, and has him one star lower. What he does is remembered by the side he did it on
public partial class Main
{
    class Force
    {
        public string Name, Short, See, Taken, Raid; public bool North; /* what's put by: only right while he's on the other side */ public double Heat, Left; public int Stars; public string[][] Radio; public string[] Lost, Lift, Out, /* he's over the line and they can't follow */ Line, /* he's been handed on to them */ Rung, /* he's back */ Back, Stations; public int[] Wants; public double[] Tops, Cools; /* how many stars before they bring guns */ public int Guns;
        public void Clear() { Stars = 0; Heat = Left = 0; }
    }
    /// more of them in the South, and quicker; fewer in the North, but they shoot sooner and give up slower
    readonly Force garda = new()
    {
        Name = "The Garda", Short = "GARDA", See = "The Garda see ye", Taken = "That's a GARDA car, ye madman", Raid = "GARDA! Nobody move! Not you, Mrs Doherty, ye're grand", Radio = Radio, Lost = LostSay, Lift = LiftSay, Out = OutSay, Wants = new[] { 0, 1, 1, 2, 3, 4 }, Tops = new double[] { 480, 500, 560, 610, 660, 700 }, Cools = new double[] { 1, 13, 18, 22, 27, 32 }, Guns = 4,
        Stations = new[] { "LIFFORD", "ST JOHNSTON", "CARRIGANS", "KILLEA", "PORTHALL", "BALLINDRAIT", "LETTERKENNY" },
        Line = new[] { "The guards pulled up at the line. They're wavin' at ye", "Lifford: \"He's over. Not our problem. Kettle on\"", "The guards can't follow ye there. They're ragin'" },
        Rung = new[] { "Lifford: \"PSNI on the phone. He's ours now. Lucky us\"", "The peelers rang ahead. Every guard in Donegal's up", "Lifford: \"They've chased him home till us. Typical\"" },
        Back = new[] { "Lifford: \"He's back. The cheek of him\"", "The guards never forgot ye. Ye weren't away long enough" }
    }, psni = new()
    {
        Name = "The PSNI", Short = "PSNI", North = true, See = "The peelers see ye", Taken = "That's a POLIS car, ye header", Raid = "POLICE! Nobody move! ...Is that a fresh pint?", Wants = new[] { 0, 1, 1, 2, 2, 3 }, Tops = new double[] { 480, 490, 540, 590, 640, 680 }, Cools = new double[] { 1, 15, 21, 27, 33, 40 }, Guns = 3, Stations = new[] { "STRABANE", "DERRY", "NEWBUILDINGS" },
        Radio = new[]
        {
            null,
            new[] { "Strabane: \"Pensioner. Actin' the lig. Aye, another one\"", "Somebody's rung the peelers on ye", "Strabane: \"Could a car go and look at him? Just look\"" },
            new[] { "Strabane: \"All units. Yes, both of yous\"", "The peelers are out, and they've brought a form", "Strabane: \"He's from over the water. Mind yer manners, then lift him\"" },
            new[] { "Strabane: \"Get the wagon out. Mind the paint\"", "They've signed for the guns. In triplicate", "Strabane: \"Right. He's spoilt my crossword\"" },
            new[] { "Strabane: \"Shut the bridges. Donegal can keep the rest\"", "They've cancelled leave. ALL the leave", "Strabane: \"Shoot straight. Bullets come out of my budget\"" },
            new[] { "Strabane: \"I want him before he costs us overtime\"", "Every peeler from here to the coast is after ye", "Strabane: \"Wake the Chief. No, YOU wake the Chief\"" }
        },
        Lost = new[] { "Ye lost the peelers", "Strabane: \"Stand down. Fill in the form\"", "They're away back for the paperwork" }, Lift = new[] { "They read ye yer rights. Ye corrected the spellin'", "Fingerprints in triplicate, and a survey", "The custody sergeant's from Raphoe. He knows ye", "The cell's grand. There's a leaflet about it" }, Out = new[] { "Out ye go, wi' a leaflet", "Released pendin' paperwork. There's a lot o' paperwork", "Rate yer stay, says the peeler. One to five stars" },
        Line = new[] { "The PSNI's stopped at the line. Out o' their patch", "Strabane: \"He's away home. Let him\"", "The peelers can't follow ye there. One's takin' yer picture" },
        Rung = new[] { "Strabane: \"The guards rang. He's comin' over to us, God help us\"", "The guards rang ahead. The peelers are waitin' on ye", "Strabane: \"Donegal's sent us a present. It's him\"" },
        Back = new[] { "Strabane: \"Him again. He's still on the board\"", "The peelers kept yer page open" }
    };
    /// the force on the side he's on, and the other
    Force Here => up ? psni : garda; Force Yon => up ? garda : psni; /* whose business a thing done there is. The rooms are far off the top of the map, on neither side of the line: what's done in one is for the side its door is on. And right beside the line it's whoever has him already */ Force Whose(double x, double y) { if (IsIndoors(x, y)) return Here; bool n = North(x, y); return n == up || ToLine(x, y) < 60 ? Here : Yon; }
    double[] Tops => Here.Tops; double[] Cools => Here.Cools; int[] Wants => Here.Wants; const double PutBy = 90, Fades = 40; int handed; double overT = -99;

    /// he has gone over the line. True: something was said about it
    bool HandOver(bool quiet)
    {
        var was = Yon; var to = Here; int s = stars, back = to.Stars; double h = to.Heat; foreach (var q in cops) q.Sees = false; foreach (var w in law) w.Law.Sees = w.Law.Reach = false;
        // (carried off out of it all, he's as wanted as he was: that's the tests, and nothing in the game)
        if (quiet) { to.Clear(); if (back > s) { stars = 0; Wanted(back); heat = Math.Max(heat, h); } foreach (var q in cops) if (q.F != to && q.Do is Beat.Chase or Beat.Block) ToLine(q); return false; }
        was.Stars = s; was.Heat = heat; was.Left = PutBy; to.Clear(); stars = 0; heat = back > 0 ? 0 : h; hunted = met = false; coolK = unseen = holdT = seekR = 0; patrolT = Dice(30, 70); foreach (var q in cops) if (q.F == was && q.Do is Beat.Chase or Beat.Block) ToLine(q);
        int n = Math.Max(s >= 3 ? s - 1 : 0, back); if (n > 0) { handed++; Wanted(n); heat = Math.Max(heat, h); copT = 1; Say(Pick(s >= 3 ? to.Rung : to.Back)); return true; }
        if (s == 0) return false; overT = t; Say(Pick(was.Line)); return true;
    }
    /// what the other lot have on him wears off, a star at a time, once they've had a while to think of other things
    void Fade(double dt) { var o = Yon; if (o.Stars == 0) { o.Heat = Math.Max(0, o.Heat - dt * .05); return; } if ((o.Left -= dt) > 0) return; o.Left = Fades; o.Stars--; o.Heat = o.Stars == 0 ? 0 : Math.Min(o.Heat, Lines[o.Stars] - .1); }
    /// done over there, from here: kept for when he's back. Two stars at the most, for they never got a right look at him
    void PutByCrime(Force f, double bad, bool guard, double seen) { f.Heat = Math.Min(40, f.Heat + bad * seen * .6); int n = 0; while (n < 2 && f.Heat >= Lines[n]) n++; if (guard && bad >= 1.5) n = Math.Max(n, 1); if (n > f.Stars) f.Stars = n; if (f.Stars > 0) f.Left = PutBy; }
    /// let alone by everybody, on both sides
    void AllForgiven(string say = null) { Forgiven(say); garda.Clear(); psni.Clear(); }

    // ---------------------------------------------------------------- their own side of it, and no further
    /// is that far enough over the line that they'd be told off for it?
    bool Past(Force f, double x, double y) => f != null && North(x, y) != f.North && ToLine(x, y) > 45;
    /// the bit of road to make for: that one, or if it's over the line, the last of their own before the nearest road over
    int Ours(Force f, int i) { if (f == null || i < 0 || nth[i] == f.North) return i; var n = traffic.ND[i]; Crossing b = null; double bd = 1e18; foreach (var c in crossings) { double d = Far(c.X, c.Y, n.X, n.Y); if (d < bd) { bd = d; b = c; } } return f.North ? b.J : b.I; }
    void ToLine(Cop q) { var h = Him(); q.Do = Beat.Line; q.T = 0; q.WayT = 0; q.Sees = false; q.Want = 0; q.Over = null; double bd = 1200; foreach (var c in crossings) { double d = Far(c.X, c.Y, h.x, h.y); if (d < bd) { bd = d; q.Over = c; } } if (q.Over == null || Far(q.C.Sim.X, q.C.Sim.Y, q.Over.X, q.Over.Y) > 1800) Away(q); }
    /// up to the line, and sit there with the lights going, looking at him. Any of them that was over it comes back
    Pedals AtLine(Cop q, double dt)
    {
        var c = q.C.Sim; if (q.Back > 0) { q.Back -= dt; return new Pedals { Down = true, DownAmt = 1, Steer = q.BackS }; } bool over = North(c.X, c.Y) != q.F.North; double d = Far(c.X, c.Y, q.Over.X, q.Over.Y), look = 40 + Math.Max(0, c.Speed) * .34; if (!over && (d < 130 + q.Role * 85 || North(c.X + Math.Cos(c.Angle) * look, c.Y + Math.Sin(c.Angle) * look) != q.F.North && c.Speed > 0)) { q.Want = 0; return Whoa(c); }
        var p = Along(q.Over, q.F.North, over ? 260 : 60); var (st, v) = ByRoad(q, c, p.x, p.y, over ? 260 : 420, dt); return Going(q, c, st, over ? v : Math.Min(v, 90 + (d - 100) * 1.3), 14, dt);
    }
}
