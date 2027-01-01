using Godot;
using System;
using System.Collections.Generic;

/// Four chavs on Letterkenny's Main Street who'll sell him a bag (Levi, 31 December 2026). It doubles how fast he runs and how fast he punches for the best part of a minute, and the picture thumps like a heart; then he's paid back for it, a bit slower for a while.
/// All four are grown men and women, and made up. They stand on the footpath, in the gap between two buildings, and are only there while he's about. What's in him is never saved, and is gone when he's killed or lifted. Test: --chavs
public partial class People
{
    /// where they come in House, after the five that work in Svetlanas and the seven that sit in it (HouseLooks in Club.cs), in the order of Main.ChavNames
    public const int Chavs = 12;
    static IEnumerable<Look_> ChavLooks(int man, int man2, int woman2, int lad)
    {
        Look_ P(string n, int head, int top, int legs, string cloth, string hair, float fat, float tall) => new() { House = true, Name = n, Head = head, Top = top, Legs = legs, TopC = Hex(cloth), LegC = Hex(cloth), Hair = Hex(hair), Fat = fat, Tall = tall };
        // tracksuits, the top the same as the bottoms
        var a = P("man", man2, man, lad, "#c9ccd0", "#a8602a", -.35f, 1.04f); a.Cap = true; a.Extra = Hex("#e8e4d8"); a.Extra2 = Hex("#c8302a"); yield return a;
        a = P("man", man, man2, man2, "#1c2a4a", "#2c1c12", 1.0f, .99f); a.Do = Hair_.Close; a.Tash = true; yield return a;
        a = P("woman", woman2, woman2, woman2, "#d0508a", "#d8b860", .3f, .97f); yield return a;
        a = P("man", man2, man2, lad, "#1f5a3a", "#15110e", .4f, 1.07f); a.Bucket = true; a.Extra = Hex("#26282c"); a.Beard = true; yield return a;
    }
}

public partial class Main
{
    // ---------------------------------------------------------------- who they are and what they say
    static readonly string[] ChavNames = { "SKITTER", "SPUDGUN", "DOLLY TWO-PHONES", "BIG SOVEREIGN" }; const int BagCost = 50;
    /// among themselves: which of the four, and what. The first is always the first he hears
    static readonly (int who, string s)[][] ChavTalks =
    {
        new[] { (0, "Dyou ever ride a doll on coke"), (1, "Mannn its such a good buzz liek") },
        new[] { (2, "Who ate me curry chip?"), (1, "What curry chip"), (2, "It's in yer TASH, Spudgun") },
        new[] { (3, "I'm off it, lads. Clean livin' from now on"), (0, "Since when?"), (3, "Since I dropped it down the drain") },
        new[] { (0, "I ran to Ramelton last night"), (2, "What for?"), (0, "Dunno. Ran back then") },
        new[] { (1, "Me heart's goin' like a Honda Civic"), (3, "Yer heart has a better exhaust, hi") },
        new[] { (2, "I've two phones and not one of yous has credit"), (0, "Ring us and see, then") },
        new[] { (3, "I cleaned the whole house at four in the mornin'"), (2, "Fair play"), (3, "Wasn't my house") },
        new[] { (1, "Me ma says I've a gift"), (0, "Aye. Take it back to the shop") },
        new[] { (0, "I could bate anybody on this street, me"), (2, "Ye lost a fight til a wheelie bin"), (0, "There was TWO of them") },
        new[] { (3, "D'ye think horses know they're horses?"), (1, "...Mannn"), (1, "I'll have to sit down") },
        new[] { (2, "He told me I'd lovely eyes"), (3, "Ye have. They're lookin' at two different chippers") },
        new[] { (1, "I'm gettin' the tracksuit dry cleaned"), (2, "For court?"), (1, "For the weddin'"), (3, "It's the same day, ye eejit") },
    };
    static readonly string[] ChavHail = { "Well granda. Ye lookin' sorted?", "Hi. HI. Auld fella. Ye want a wee pick-me-up?", "Nice slippers, granda. Wanna go FAST in them?", "Are you a guard? Ye have to tell us if ye're a guard", "Mon over here til I tell ye nothin'", "Any odds on ye, boss? For the bus. The bus to Ibiza", "Purest in Letterkenny, hi. Only half of it's bakin' soda" },
        ChavSold = { "There ye go, granda. Mind yer pacemaker", "Pleasure doin' business. We never met. Who are ye?", "Fifty quid well spent. Don't operate a tractor", "Up ye go, boss! See ye on the moon", "No refunds, hi. No survivors either" },
        ChavSkint = { "FIFTY, granda. That's not fifty. That's bus fare", "Come back when the pension's in, hi", "We don't do tick. We done tick once. Never again", "Does this look like the Credit Union?" },
        ChavLaw = { "Ye've half the guards in Donegal behind ye! Away on!", "Shades! Shades! I sell raffle tickets, me", "Not wi' them blue lights after ye. Lose them first" },
        ChavFull = { "Ye're flyin' already, granda! Yer eyes is like dinner plates", "Any more and ye'd take off. Come down first", "One at a time, hi. We've SOME morals" },
        ChavSore = { "Not after that carry on. Ye're barred. From the FOOTPATH", "Ye think we'd sell to ye after THAT?", "Say sorry to Spudgun first. He bruises like a banana" },
        CokeOnSay = { "Oh. OH. I can hear me own teeth", "I'm twenty-one again! And I was wild at twenty-one!", "Me knees! I can't feel me KNEES! They're GREAT!", "I could plough the county wi' a SPOON" },
        CokeMidSay = { "I've had an idea for a business. I've had NINE", "Is that me heart or is there a disco?", "D'ye know who's sound? Everybody. Everybody's SOUND", "I never blinked since Tuesday" },
        CokeOffSay = { "Och, no. There's me knees back", "Oh, that's away. And it took me legs wi' it", "I'll never do that again. I'm seventy-odd. I've a cat", "I feel like the inside of a wellie" };

    // ---------------------------------------------------------------- where they stand
    /// the middle of Letterkenny's Main Street, out of the map, from the north end of it down; and half how wide the road is. The footpath is about 28 more
    static readonly (double x, double y)[] MainStreet = { (-139388, -9878), (-139449, -9768), (-139785, -9242), (-139864, -9097), (-139923, -8970) }; const double MainHw = 72, ChavX = -139950, ChavY = -9070;
    /// the four of them round a spot: how far towards the road, and to the side
    static readonly (double f, double s)[] ChavStands = { (5, -17), (-6, -7), (-6, 8), (5, 18) };
    Walker[] chavs; bool chavsOut; (double x, double y, double a)[] chavAt; (double x, double y, double a) chavMid; readonly bool[] chavHome = new bool[4]; readonly double[] chavGone = { -1, -1, -1, -1 }, chavLife = { 100, 100, 100, 100 }; readonly Random chavDice = new(77);
    double chavLook, chavHurt = -999, chavSaid = -99, chavWait = 1, chavNext; (int who, string s)[] chavTalk; int chavLine, chavHeard, chavLast;
    /// room for one of them there: on the footpath, clear of walls, roads and doors
    bool ChavRoom(double x, double y) => Bare(x, y, 9) && !feel.OnCars(x, y, 6) && !feel.Wet(x, y, 0) && feel.LowNear(x, y) > 10 && feel.OnSide(x, y, 34) && !spots.Exists(s => Far(s.X, s.Y, x, y) < 45);
    /// the first place along the street with room for all four, or null. It starts with the gap by the bottom of the street, which is the widest
    (double x, double y, double a)[] ChavFind()
    {
        for (int i = MainStreet.Length - 2; i >= 0; i--)
        {
            var (ax, ay) = MainStreet[i]; var (bx, by) = MainStreet[i + 1]; double l = Far(ax, ay, bx, by), ux = (bx - ax) / l, uy = (by - ay) / l;
            for (double off = 0; off < l / 2; off += 8) foreach (int way in new[] { 1, -1 }) foreach (int side in new[] { 1, -1 })
            {
                double on = l / 2 + off * way, x = ax + ux * on - uy * side * (MainHw + 18), y = ay + uy * on + ux * side * (MainHw + 18), a = Math.Atan2(-ux * side, uy * side), ca = Math.Cos(a), sa = Math.Sin(a); var at = new (double x, double y, double a)[ChavStands.Length]; bool ok = true;
                for (int k = 0; k < at.Length && ok; k++) { var (f, s) = ChavStands[k]; double X = x + f * ca - s * sa, Y = y + f * sa + s * ca; at[k] = (X, Y, Math.Atan2(y + 10 * sa - Y, x + 10 * ca - X)); ok = ChavRoom(X, Y); }
                if (ok) { chavMid = (x, y, a); return at; }
            }
        }
        return null;
    }
    /// one of them, good as new, in his own place
    void ChavPut(int i) { var w = chavs[i]; var p = chavAt[i]; Mended(w); w.Hard = i is 0 or 3; w.Tv = 0; w.X = w.StayX = p.x; w.Y = w.StayY = p.y; w.Face = w.StayFace = p.a; w.B.Root.Visible = true; chavGone[i] = -1; chavLife[i] = 100; }
    /// all of them away, off the map, till he's back
    void ChavsAway() { chavsOut = false; chavTalk = null; chavHurt = -999; foreach (var w in chavs) { Mended(w); w.Tv = 0; w.B.Root.Visible = false; w.X = w.Y = 1e7; } }

    // ---------------------------------------------------------------- once a frame
    void ChavsOn(double dt)
    {
        CokeOn(dt); if (people.House.Count < People.Chavs + ChavNames.Length) return; var (hx, hy) = Street(); double far = Far(hx, hy, ChavX, ChavY); if (far > 2600) { if (chavsOut) ChavsAway(); return; }
        if (!chavsOut)
        {
            if (far > 1800 || (chavLook -= dt) > 0) return; chavLook = 1; chavAt ??= ChavFind(); if (chavAt == null) return; foreach (var p in chavAt) if (Far(hx, hy, p.x, p.y) < 150 || Seen(p.x, p.y)) return;   // (they don't come out of the air before his eyes)
            if (chavs == null) { chavs = new Walker[ChavNames.Length]; for (int i = 0; i < chavs.Length; i++) { chavs[i] = Stand(people.House[People.Chavs + i], chavAt[i].x, chavAt[i].y, chavAt[i].a); chavs[i].Who = ChavNames[i]; } }
            for (int i = 0; i < chavs.Length; i++) ChavPut(i); chavsOut = true; chavLook = 0;
        }
        bool foot = car == null && boat == null && indoors == null && inRoom == null && !MeDown && liftT < 0; Walker seller = null; double near = 1e9; int home = 0; for (int i = 0; i < chavs.Length; i++)
        {
            var w = chavs[i]; var p = chavAt[i]; chavHome[i] = false; if (w.Life < chavLife[i] - .5) chavHurt = t; chavLife[i] = w.Life;
            // dead, or lifted off the street: he's back after a minute and a half, once nobody's looking
            if (w.Mood == Mood.Dead || !w.B.Root.Visible || w.X > 1e6) { if (chavGone[i] < 0) chavGone[i] = t; if (t - chavGone[i] > 90 && Far(hx, hy, p.x, p.y) > 450 && !Seen(p.x, p.y) && (w.X > 1e6 || !Seen(w.X, w.Y))) ChavPut(i); continue; }
            if (w.Mood != Mood.Calm) continue; w.Life = chavLife[i] = Math.Min(100, w.Life + dt * 2);
            // run off: he comes back to where he was
            if (Far(w.X, w.Y, p.x, p.y) > 12 && w.Tv <= 0) { if (!Seen(w.X, w.Y) && !Seen(p.x, p.y)) (w.X, w.Y) = (p.x, p.y); else w.Go(p.x, p.y, 60); } if (w.Tv > 0) continue;
            chavHome[i] = true; home++; double d = Far(w.X, w.Y, px, py); if (foot && d < near) { near = d; seller = w; } w.Face += CarSim.WrapA((foot && d < 80 ? Math.Atan2(py - w.Y, px - w.X) : p.a + Math.Sin(t * .37 + i * 2) * .25) - w.Face) * Math.Min(1, dt * 4);
        }
        ChavSays(); ChavBanter(dt, far, foot ? seller : null, near, home);
    }
    void ChavSays()
    {
        if (!chavsOut || chavs == null || car != null || boat != null || inRoom != null || MeDown || liftT >= 0) return; Walker seller = null; double near = 1e9; for (int i = 0; i < chavs.Length; i++) if (chavHome[i] && Far(chavs[i].X, chavs[i].Y, px, py) is var d && d < near) { near = d; seller = chavs[i]; }
        if (seller != null && near < 32) { var who = seller; Offer(cokeT > 0 ? "Talk to the chavs" : $"Buy a bag, €{BagCost}", near, () => ChavDeal(who)); }
    }
    void ChavSay(Walker w, string s) { chavTalk = null; chavWait = Math.Max(chavWait, 5); chavSaid = t; Chat(w, s, 1 + Takes(s)); }
    void ChavBanter(double dt, double far, Walker seller, double near, int home)
    {
        if (talk.Count > 0 || inRoom != null || liftT >= 0 || meRag != null) { chavTalk = null; return; }
        if (chavTalk == null)
        {
            if (seller != null && near < 60 && t - chavSaid > 20 && chavHeard > 0) { ChavSay(seller, One(stars > 0 ? ChavLaw : t - chavHurt < 60 ? ChavSore : cokeT > 0 ? ChavFull : ChavHail, chavDice)); return; }
            if ((chavWait -= dt) > 0 || far > 140 || home < 2 || chavHeard == 0 && car != null) return; int k = 0; if (chavHeard > 0) do k = chavDice.Next(ChavTalks.Length); while (k == chavLast); var l = ChavTalks[k]; if (!Array.TrueForAll(l, q => chavHome[q.who])) { chavWait = 2; return; } chavTalk = l; chavLast = k; chavLine = 0; chavNext = t;
        }
        if (t < chavNext) return; if (chavLine >= chavTalk.Length && far <= 140) chavHeard++;   // (the first is said over till he has heard the end of it)
        if (chavLine >= chavTalk.Length || !chavHome[chavTalk[chavLine].who]) { chavTalk = null; chavWait = 5 + chavDice.NextDouble() * 6; return; }
        var (n, s) = chavTalk[chavLine++]; double secs = 1 + Takes(s); Chat(chavs[n], s, secs); chavNext = t + secs - .5;
    }
    void ChavDeal(Walker w)
    {
        if (car != null || w.Mood != Mood.Calm) return; var no = cokeT > 0 ? ChavFull : stars > 0 ? ChavLaw : t - chavHurt < 60 ? ChavSore : money < BagCost ? ChavSkint : null; if (no != null) { ChavSay(w, One(no, chavDice)); return; }
        if (!Spend(BagCost)) return; At("paper", px, py, .9f); ChavSay(w, One(ChavSold, chavDice)); CokeUp(); KeepNow();
    }

    // ---------------------------------------------------------------- what's in him
    const double CokeFor = 52, CokeAfter = 14; double cokeT, cokeDown, cokeSay;
    /// how fast he goes on foot, and how fast his fists go (not a gun), against the usual
    double FootK => noKeys ? 1 : cokeT > 0 ? 2 : cokeDown > 0 ? .75 : 1; double FistK => cokeT > 0 ? 2 : 1;
    void CokeUp() { cokeT = CokeFor; cokeDown = 0; cokeSay = CokeFor * .55; wind = 1; Synth(Sound.Wave.Band, 700, 2600, .35f, .16f, px, py); Mouth(One(CokeOnSay, chavDice), 3.6); }
    void CokeOff() { cokeT = cokeDown = 0; }
    void CokeOn(double dt)
    {
        if (cokeT <= 0 && cokeDown <= 0) return; if (life <= 0 || liftT >= 0) { CokeOff(); return; }
        if (cokeT > 0) { double was = cokeT; cokeT -= dt; if (was > cokeSay && cokeT <= cokeSay) Mouth(One(CokeMidSay, chavDice), 3.4); if (cokeT <= 0) { cokeT = 0; cokeDown = CokeAfter; Mouth(One(CokeOffSay, chavDice), 4); } return; }
        cokeDown = Math.Max(0, cokeDown - dt);
    }
    /// a frame of him moving on foot. Never more than about 4 at a time, which is what a run is on the slowest frame: twice as fast is two goes at it, so he can't be through a wall before he has met it
    void Strides(double dt)
    {
        int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(pvx * pvx + pvy * pvy) * dt / 4.1)), low = -1; for (int i = 0; i < n; i++) { px += pvx * dt / n; py += pvy * dt / n; Push(ref px, ref py, 7, true); if (lowHit >= 0) low = lowHit; } lowHit = low;
    }

    // ---- the picture goes like a heart: in a bit on the lub, less on the dub, and the edges redden with it, once a beat and slowly (a beat and a half a second, so nothing flickers)
    double poundK, poundP; float poundFov = -1, poundFrom; TextureRect poundRed; static double Throb(double p, double at) { double q = (p - at) / .07; return Math.Exp(-q * q); }
    void Pound(double dt)
    {
        poundK = cokeT > 0 ? Math.Clamp(Math.Min((CokeFor - cokeT) / 2.5, cokeT / 6), 0, 1) : Math.Max(0, poundK - dt * 1.5); if (poundK < .004) { poundP = 0; poundFov = -1; if (poundRed != null) poundRed.Visible = false; return; }
        const double Lub = .18, Dub = .40; double was = poundP; poundP += dt * 1.5; void Thud(double at, float f, float g) { if (was >= at || poundP < at) return; float k = (float)poundK * g; sound?.Synth(Sound.Wave.Sine, f, f * .5f, .18f, .5f * k); sound?.Synth(Sound.Wave.Hiss, 420, 90, .08f, .14f * k); } Thud(Lub - .05, 92, 1); Thud(Dub - .05, 74, .65f); if (poundP >= 1) poundP -= 1;
        // (what it was before, if nothing has set it since: or it would creep in, a bit more each frame)
        float fov = cam.Fov; if (fov == poundFov) fov = poundFrom; poundFrom = fov; cam.Fov = (float)(fov * (1 - .06 * poundK * (Throb(poundP, Lub) + .5 * Throb(poundP, Dub)))); poundFov = cam.Fov;
        if (poundRed == null)
        {
            var red = new Color(.62f, .02f, .05f); var g = new Gradient { Offsets = new[] { 0f, .52f, 1f }, Colors = new[] { new Color(red, 0), new Color(red, 0), new Color(red, 1) } }; var pic = new GradientTexture2D { Gradient = g, Width = 256, Height = 256, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(.5f, .5f), FillTo = new Vector2(1.15f, .5f) };
            poundRed = new TextureRect { Texture = pic, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore }; poundRed.SetAnchorsPreset(Control.LayoutPreset.FullRect); below.AddChild(poundRed);
        }
        poundRed.Visible = hud.Visible; poundRed.Modulate = new Color(1, 1, 1, (float)(poundK * (.30 + .30 * (.5 + .5 * Math.Cos(Math.Tau * (poundP - .24))))));
    }
}
