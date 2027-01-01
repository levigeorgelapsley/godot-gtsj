using Godot;
using System;
using System.Collections.Generic;
using static Kit;
using Inn = Room; // (Main has a Room() of its own)

/// Sergeant Blitman, over all the guards in the area. He's in the barracks in Letterkenny behind his own counter, and he's the only one in there who can fill in a form. Made up, and nobody in particular.
/// He's Jewish, and it's a plain part of him: the kippah where the cap would be, the mezuzah on his door, the menorah on his desk, home afore sundown on a Friday. The jokes are about the job, the tay and Dezzie, and never about that
public partial class People
{
    /// which of them he is: after everybody else there is, so that nobody's number is changed by him
    public int Blitman { get; private set; }
    // a guard's uniform from the neck down, a plain tired face, his hair going grey, and the kippah
    void BlitmanMake()
    {
        int From(string n, int no = 0) { for (int i = 1; i < kinds.Count; i++) if (kinds[i].Name == n && no-- == 0) return i; return 1; } int g = From("garda"), man = From("man"); var b = kinds[man]; var q = new Look_ { Name = "garda", Head = man, Top = g, Legs = g, Hair = Hex("#77736d"), Fat = .25f, Tall = 1.01f };
        var k = new Kind { Name = "garda", Stand = b.Stand, Walk = b.Walk, Run = b.Run, Sit = b.Sit, Tall = q.Tall }; for (int l = 0; l < 3; l++) { if (l > 0 && kinds[man].Lod[l] == kinds[man].Lod[l - 1] && kinds[g].Lod[l] == kinds[g].Lod[l - 1]) { k.Lod[l] = k.Lod[l - 1]; continue; } q.Kippah = l == 0 ? 2 : 1; var body = Read(kinds[g].Lod[l]); k.Lod[l] = Sewn(q, Read(kinds[man].Lod[l]), body, body, null, l); } Blitman = kinds.Count; kinds.Add(k);
    }
    // laid on his hair: from inside his head out through it every few degrees, and a few millimetres on from there, so that it sits down on him whatever shape he is
    static void Kippah(Sew s, Raw head, int fine)
    {
        var blue = Hex("#1d3f8c"); var pale = Hex("#d9dee8"); int rings = fine > 1 ? 9 : 5, seg = fine > 1 ? 32 : 16; const float wide = .86f; var mid = new Vector3(-.012f, 1.665f, 0); var up = new Vector3(-.36f, 1, 0).Normalized(); var fore = up.Cross(Vector3.Back).Normalized(); var side = fore.Cross(up); var top = new List<int>(); for (int t = 0; t + 2 < head.I.Length; t += 3) if (head.Of[head.I[t]] == Bit.Head && head.V[head.I[t]].Y > 1.66f) top.Add(t);
        float Out(Vector3 d) { float far = .07f; foreach (int t in top) { var a = head.V[head.I[t]]; var e = head.V[head.I[t + 1]] - a; var f = head.V[head.I[t + 2]] - a; var p = d.Cross(f); float det = e.Dot(p); if (Math.Abs(det) < 1e-10f) continue; var o = mid - a; float u = o.Dot(p) / det; if (u < 0 || u > 1) continue; var q = o.Cross(e); float v = d.Dot(q) / det; if (v < 0 || u + v > 1) continue; far = Math.Max(far, f.Dot(q) / det); } return far; }
        Vector3 Way(float a, float b) => up * MathF.Cos(a) + (fore * MathF.Cos(b) + side * MathF.Sin(b)) * MathF.Sin(a); var r = new float[rings + 1, seg]; var on = new float[rings + 1, seg]; for (int j = 0; j <= rings; j++) { for (int i = 0; i < seg; i++) on[j, i] = Out(Way(wide * j / rings, i * MathF.Tau / seg)); for (int i = 0; i < seg; i++) r[j, i] = Math.Max(on[j, i], (on[j, (i + 1) % seg] + on[j, (i + seg - 1) % seg]) / 2) + .003f; }
        int from = s.V.Count; for (int j = 0; j <= rings + 1; j++) for (int i = 0; i < seg; i++) { int k = Math.Min(j, rings); float a = wide * k / rings; var d = Way(a, i * MathF.Tau / seg); float l = r[k, i] - (j > rings ? .012f : 0); bool knit = j == rings - 1 || fine > 1 && j == rings - 3 && i % 2 == 0; s.Pt(mid + d * l, j > rings ? d + Way(a + .9f, i * MathF.Tau / seg) : d, knit ? pale : blue, 1, 7, 2, .95f, (2, 1)); }
        for (int j = 0; j <= rings; j++) for (int i = 0; i < seg; i++) { int p = from + j * seg + i, q = from + j * seg + (i + 1) % seg; if (j > 0) s.Tri(p, q, q + seg); s.Tri(p, q + seg, p + seg); }
    }
}

public partial class Room
{
    public const string BlitmanAt = "garda_letterkenny"; public bool Blitmans => Id == BlitmanAt;
    /// where his mezuzah is, and which way in the door is: for the test
    public Vector3 MezuzahAt, MezuzahIn;
    // his end of the barracks: the door of his office, and the desk he got so as he could keep an eye on Turnip
    void BlitmanRoom(float m)
    {
        On('e', -34); var leaf = Of(Stuff.Wood, "7a4a26", .55f); K.Box(.9f, 0, -11.4f, 2.4f, 40, 3.2f, Trim); K.Box(.9f, 0, 11.4f, 2.4f, 40, 3.2f, Trim); K.Box(1, 38, 0, 2.6f, 2.8f, 26, Trim); K.Box(.8f, .3f, 0, 1.5f, 37.6f, 19.8f, leaf); foreach (int s in new[] { -1, 1 }) K.Box(1.6f, 3, s * 4.6f, .5f, 11, 7, leaf); K.Turned(2.2f, 16, 7.6f, Brass, 8, 0, 0, .9f, .2f, .9f, 1.2f, 0, 1.5f); K.Card(1.62f, 33.6f, 0, 15, 3.6f, 0, Say("blitman door", 260, 62, "1c3a7c", "d8b050", ("SERGEANT BLITMAN", .56f, "f6f2e4", 'b')), .15f);
        K.Card(1.62f, 24, 0, 12.6f, 14.4f, 0, Say("blitman back", 190, 216, "f6f2e4", null, ("BACK AFTER", .11f, "1c3a7c", 'b'), ("SUNDOWN SATURDAY", .11f, "1c3a7c", 'b'), ("Good Shabbos", .10f, "222222", 'h'), ("Turnip has the keys.", .085f, "222222", 'h'), ("Don't tell him", .085f, "222222", 'h'), ("which is which", .085f, "222222", 'h')), .08f);
        // the mezuzah: on the right as ye go in, near enough two thirds of the way up, and the head of it leaned in to the door
        K.Tip(2.5f, 27.6f, -11.4f, Vector3.Right, .32f); K.Box(0, -2.9f, 0, .9f, 5.8f, 1.6f, Steel, 0, .4f); K.Box(.1f, 2.5f, 0, 1.1f, .6f, 1.9f, Brass); K.Box(.1f, -3.1f, 0, 1.1f, .6f, 1.9f, Brass); K.Card(.5f, .5f, 0, 1.3f, 2.1f, 0, Hebrew("mezuzah", 44, 70, "c4c9ce", null, "1c3a7c", "ש"), .1f, .6f); K.Back(); MezuzahAt = K.At * new Vector3(2.5f, 27.6f, -11.4f); MezuzahIn = -K.At.Basis.X; Off();
        // a blessing on the wall
        Pic('n', -84 * m, 35, 14, 16.5f, Hebrew("shalom", 170, 200, "f4ecd6", "1c3a7c", "1c3a7c", "שלום", true), "b08a3c");
        Seats.RemoveAll(s => Math.Abs(s.X + 58 * m) < 8 && s.Z < -40);   // (nobody sits at it but him)
        // his own desk: the menorah, his loaf for the Friday, and the tay
        At(-58 * m, 12.8f, -42, HP); K.Turned(-2.4f, 0, 0, Brass, 16, 0, 0, 2.6f, 0, 2.6f, .5f, 1.5f, .9f, .6f, 1.7f, .45f, 3, .9f, 3.6f, .45f, 4.2f, .42f, 10.6f, 0, 10.6f); foreach (float r in new[] { 1.8f, 3.6f, 5.4f }) { var arc = new Vector3[17]; for (int i = 0; i < 17; i++) { float a = MathF.PI * (1 + i / 16f); arc[i] = new(-2.4f, 10.4f + MathF.Sin(a) * r, MathF.Cos(a) * r); } K.Pipe(.38f, Brass, 8, arc); }
        for (int i = -3; i <= 3; i++) { K.Turned(-2.4f, 10.2f, i * 1.8f, Brass, 10, .35f, 0, .8f, .7f, .8f, 1, 0, 1); K.Turned(-2.4f, 11.1f, i * 1.8f, White, 8, .36f, 0, .36f, 2.2f, 0, 2.3f); }
        K.Box(3, .25f, .2f, 5, .5f, 9.4f, Oak, 0, .2f); K.Box(3, .75f, .2f, 4.4f, .12f, 8.4f, White); var crust = Of(0, "a8622a", .55f); for (int i = 0; i < 8; i++) { float u = i / 7f * 2 - 1, fat = 1.55f - .75f * u * u; K.Ball(3 + (i % 2 == 0 ? .5f : -.5f) * (1 - u * u), .75f + fat * .85f, .2f + u * 3.3f, fat, crust, 10); } Mug(3.6f, 0, 7.4f, "2a5a9a"); Off();
        K.Card(-50 * m, 21.6f, -3.2f, 13, 3.4f, HP, Say("blitman plate", 260, 68, "1a1612", "d8b050", ("SGT. BLITMAN", .6f, "f0d890", 'b')), .2f); K.Box(-50 * m, 20, -3.7f, 13.6f, 3.6f, .8f, Dark, 0, .2f);
    }
    // the tay rota, where the other barracks have their Biscuit Fund
    static Rect2 Rota() => Say("blitman rota", 160, 200, "ffffff", "1c3a7c", ("TAY ROTA", .13f, "1c3a7c", 'f'), ("Monday to Friday:", .08f, "222222", 'b'), ("SGT. BLITMAN", .09f, "1c3a7c", 'b'), ("Saturday: TURNIP", .09f, "b8242a", 'b'), ("(bring yer own)", .08f, "222222", 'h'));
    static Font hebrew;
    /// Hebrew letters, in a face that has them; framed, with the star over it and what it says under it
    static Rect2 Hebrew(string id, int w, int h, string ground, string rim, string ink, string words, bool star = false) => Art.Put("hebrew " + id, w, h, (p, W, H) =>
    {
        hebrew ??= new SystemFont { FontNames = new[] { "Times New Roman", "David", "Arial", "Segoe UI" }, FontWeight = 700 }; p.DrawRect(new Rect2(0, 0, W, H), new Color(ground)); if (rim != null) foreach (float e in new[] { 7f, 12 }) p.DrawRect(new Rect2(e, e, W - e * 2, H - e * 2), new Color(rim), false, 2); int z = (int)(H * (star ? .30f : .95f)); while (z > 8 && Piece.Wide(hebrew, words, z) > W * .78f) z--; p.Text(hebrew, words, W / 2, star ? H * .70f : H / 2 + z * .33f, z, new Color(ink), .5f); if (!star) return;
        var c = new Vector2(W / 2, H * .29f); foreach (int s in new[] { -1, 1 }) { var v = new Vector2[5]; for (int i = 0; i < 5; i++) { float a = s * MathF.PI / 2 + i * MathF.Tau / 3; v[i] = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * H * .135f; } p.DrawPolyline(v, new Color(ink), 4, true); } p.Text(Art.Serif, "peace on this house", W / 2, H * .84f, 12, new Color(ink), .5f);
    });
}

public partial class Main
{
    /// is it his barracks he's in?
    bool AtBlitmans => inRoom?.Blitmans == true; double blitAt = -999; int blitLine = -1; string blitWas;
    /// whoever's behind the counter in a barracks. He can't be in there and out on the road: if he was out after him, it's only a guard that's out there now
    int OnDesk(Room r) { if (!r.Blitmans) return gardaKind; foreach (var w in law) if (w.B.Kind == people.Blitman) w.B.Become(gardaKind); return people.Blitman; }

    // at five stars he puts down his tay and comes himself: the once, with no gun, and not while he's minding the desk
    void BlitmanOut(Walker w, bool thrown) { if (thrown || stars < 5 || w.Law.F != garda || Here != garda || AtBlitmans || t - blitAt < 600) return; blitAt = t; w.B.Become(people.Blitman); w.Law.Armed = false; Chat(w, "DEZZIE! Put it down. I've yer form half filled in", 4); }
    void BlitmanHome(Walker w) { if (w.B.Kind == people.Blitman) w.B.Become(gardaKind); }

    /// what he says when Dezzie comes up to the counter: by how wanted he is, how often he has been lifted, and the time of day
    string BlitmanSays()
    {
        var l = new List<string>(); if (stars >= 4) l.AddRange(new[] { "They've the guns signed out, Dezzie. SIGNED. I'm near proud", "Hands where I can see them. Mind the tay", "Every guard in Donegal's out lookin' for ye. Sit there" }); else if (stars > 0) l.AddRange(new[] { "There's four men out lookin' for ye. And here ye are", "Ye're wanted, Dezzie. By them. I was havin' me tay", "Turnip! He's HERE. No. Here. Behind ye", "Ye've come in by yerself. That saves a form" });
        else
        {
            l.AddRange(new[] { "Shalom, Dezzie. Now. What did ye do?", "Start at the beginnin'. Leave out the lies", "Twelve forms the day, and ye're in eleven", "Turnip's radio isn't plugged in. I've told him twice", "I'm the only one here can spell 'arson'", "Take yer time, Dezzie. I've taken mine", "Somebody handed in a bullock. There's no form for it" });
            if (timesLifted > 0) l.AddRange(new[] { timesLifted == 1 ? "Yer bed's made up. Same cell" : $"Lifted {timesLifted} times. I'd to start a second folder", "Ye left yer glasses in the cell. I cleaned them", "Ye were no bother the last time. Ye slept" }); if (hour is < 5 or >= 22) l.AddRange(new[] { "It's the middle o' the night. Even the crime's in bed", "Night shift. Me, the kettle, and now you" }); else if (hour < 12) l.AddRange(new[] { "Mornin'. I've had one sup o' this tay. ONE", "Ye're early. What's burnin'?" }); else if (hour >= 17) l.Add("I was near out that door, Dezzie. Near");
        }
        l.Remove(blitWas); return blitWas = One(l, rnd2);
    }
    static T One<T>(List<T> l, Random r) => l[r.Next(l.Count)];
    // what can be asked of him. He takes no fines quietly: there's a receipt
    void BlitmanList(List<(string words, int price, Action pick)> l, string act)
    {
        int fine = 60 * stars; void Ask(string w, params string[] a) => l.Add((w, 0, () => Chat(barman, One(a, rnd2), 4)));
        if (stars > 0) l.Add(("Pay the fine, and get a receipt", fine, stars > 2 ? () => Chat(barman, "It's gone past fines, Dezzie. Sit down there", 3) : () => { if (Spend(fine)) { Forgiven("Paid, stamped, and filed in triplicate"); raidOn = false; Chat(barman, "There's yer receipt. Away home", 3); } })); Ask("Pass the time o' day", "Turnip lifted a scarecrow. It gave a statement", "Thirty years a guard. I've finished four cups o' tay", "I asked for six guards. They sent me Turnip", "I don't shout. I write it down. It's worse"); Ask("Report a crime", "I've it written up already. You sign there", "Was it you? No, take yer time. I've a pen", "That's the first true thing ye ever told me. Date it");
        Ask("Ask about the menorah", "That was my grandmother's. It's the one thing here that works", "My grandmother's. Turnip dusts it. It's all he's let dust"); Ask("Ask what's on his doorpost", "A mezuzah. There's a blessin' in it, for the house", "It's a mezuzah, Dezzie. It minds the door. Turnip doesn't"); Ask("Ask about the loaf", "Challah, for the Friday. Here, take the heel of it", "My wife's. Ye can have a cut if ye wipe yer hands");
        l.Add(("Hand yerself in", 0, () => { Say("He'd the form filled in afore ye sat down"); liftT = -1; Lift(); })); GunsBack(l); Ask("Ask to use the toilet", "Down the hall. Mind the bullock", "Can ye not READ? ...Go on. Be quick");
    }
}
