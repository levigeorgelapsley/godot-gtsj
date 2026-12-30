using Godot;
using System;
using System.Collections.Generic;
using static Kit;
using System.Threading.Tasks;
using Inn = Room;

/// The Velvet Turnip in Letterkenny: a late club with rooms up the stair, run by Milena and hers from away in the east. A stage and a singer, a bar, a stair with a rope across it, two men on the door, and bother.
/// What goes on up the stair is never seen, only guessed at. Everybody in it is a grown man or woman, and it and all of them are made up
public partial class Room
{
    void Club()
    {
        Wood = Of(Stuff.Wood, "3a1c14", .7f); Trim = Of(Stuff.Wood, "1a0f10", .6f); Hide = Of(Stuff.Leather, "8a1a3a", .55f); Floor = Of(Stuff.Carpet, "3c1228", .04f); Wall = Of(Stuff.Paper, "6a1a3c", .12f); Dado = Of(Stuff.Groove, "20101a", .5f); Ceil = Of(Stuff.Plaster, "241420", .1f); Sky = new(.34f, .17f, .25f); Ground = new(.17f, .085f, .12f); Pale = 0; Shell(250, 170, 56, 58);
        M pink = Of(0, "ff2f86", .5f, 3.4f), blue = Of(0, "4a6aff", .5f, 3.2f), amber = Of(0, "ff9a3a", .5f, 3f), velvet = Of(Stuff.Cloth, "7a1230", .12f), dark = Of(Stuff.Cloth, "52091f", .12f), gold = Of(Stuff.Metal, "d8a848", .85f);
        // the bar, down the west wall, with a light under the lip of it
        Back('w', 2, 104, "PAY FIRST. LAUGH AFTER"); BarAt(-91, 2, 98, 0, 6, 3); K.Pipe(.35f, pink, 6, new(-82.6f, 16.4f, -46), new(-82.6f, 16.4f, 50)); K.Pipe(.35f, blue, 6, new(-119, 46, -48), new(-119, 46, 52));
        // the stage: a curtain behind, bulbs along the front, a microphone
        K.Box(10, 0, -67, 124, 6, 34, Of(Stuff.Groove, "2a1018", .5f)); K.Box(10, 6, -67, 126, .8f, 35, Of(Stuff.Boards, "6a3c22", .7f)); Solid(10, -67, 126, 35, 20); for (float x = -48; x < 69; x += 4.6f) K.Turned(x, 6.8f, -80 + (int)((x + 48) / 4.6f) % 2 * 1.1f, (int)((x + 48) / 4.6f) % 2 == 0 ? velvet : dark, 8, 2.9f, 0, 2.3f, 20, 2.6f, 47); K.Box(10, 52, -79, 128, 4, 5, dark, 0, .5f); for (float x = -48; x < 70; x += 6.4f) K.Ball(x, 5.2f, -49.2f, .62f, amber, 7);
        K.Turned(6, 6.8f, -58, Iron, 14, 0, 0, 3, .4f, 3, .7f, .5f, 1, .32f, 17.6f, 0, 17.8f); K.Pipe(.32f, Iron, 6, new(6, 24.4f, -58), new(5.4f, 25.6f, -59.6f)); K.Ball(5.3f, 26, -60.2f, .8f, Of(Stuff.Metal, "8a8e94", .6f), 9); foreach (float x in new[] { -42f, 62f }) { K.Box(x, 6.8f, -72, 9, 17, 8, Black, 0, .4f); foreach (float y in new[] { 12f, 19f }) K.Turned(x, y, -67.8f, Rubber, 14, 0, 0, 2.6f, .1f); }
        On('n', 10, 0); K.Box(9.6f, 34.6f, 0, 1, 12.8f, 64, Black, 0, .3f); K.Card(10.3f, 41, 0, 62, 11, 0, Say("club sign", 620, 110, "1a0a14", "ff5aa0", ("THE VELVET TURNIP", .62f, "ff8ac0", 'f')), 2.4f); Off();
        // a ball of bits of looking-glass
        K.Pipe(.2f, Iron, 5, new(10, 56, -14), new(10, 50, -14)); K.Ball(10, 46.4f, -14, 4, Steel, 14); for (int i = 0; i < 46; i++) { float y = 1 - (i + .5f) / 23, q = i * 2.4f, c = MathF.Sqrt(1 - y * y); K.Ball(10 + MathF.Cos(q) * c * 3.9f, 46.4f + y * 3.9f, -14 + MathF.Sin(q) * c * 3.9f, .5f, i % 3 == 0 ? pink : i % 3 == 1 ? blue : Of(0, "fff0e0", .9f, 2.4f), 5); }
        // tables before the stage, booths down the east side
        Rug(12, -14, 74, 44, "2a0c1c"); Round(-44, -24, 6.2f, 3, .8f); Round(-40, 22, 6.2f, 3, .3f); Round(-8, 40, 6.2f, 3, 1.4f); Round(26, 34, 6.2f, 3, 2.1f); Round(66, -20, 6.2f, 3, .9f); Settle('e', -8, 44, 3, 23); Settle('e', 44, 44, 3, 23); Table(104, -8, 26, 11, HP); Table(104, 44, 26, 11, HP); Chair(92, -8, 0); Chair(92, 44, 0); Settle('s', -52, 62, 3, 23); Round(-52, 64, 6.2f, 2, -2.4f); Bandit('s', 100, "LUCKY TURNIP");
        // the stair: a red door with a number of its own, and a rope across
        On('n', 104); K.Box(.7f, 0, -11.4f, 2, 40, 2.4f, gold); K.Box(.7f, 0, 11.4f, 2, 40, 2.4f, gold); K.Box(.9f, 38, 0, 2.4f, 2.6f, 25.4f, gold); K.Box(.4f, .3f, 0, 1, 37.6f, 20.4f, Of(Stuff.Leather, "9a1a2c", .5f)); for (int i = 0; i < 15; i++) K.Ball(1.1f, 6 + i / 3 * 7, (i % 3 - 1) * 6, .6f, gold, 6); K.Card(1.4f, 45, 0, 20, 5, 0, Say("club stair", 240, 60, "1a0a14", "ffb060", ("UP THE STAIR", .55f, "ffc070", 'f')), 2.2f); Off();
        foreach (int s in new[] { -1, 1 }) { K.Turned(104 + s * 13, 0, -66, gold, 12, 0, 0, 2.8f, .5f, 2.8f, .9f, .55f, 1.4f, .55f, 14, 1, 14.6f, 0, 15.8f); } K.Pipe(.7f, velvet, 7, new(91, 13.6f, -66), new(97, 11, -66), new(104, 10.2f, -66), new(111, 11, -66), new(117, 13.6f, -66)); Solid(104, -66, 28, 2, 15); Does(104, -58, "ask about up the stair", "stair", 20); Does(6, -44, "slip the singer a tenner", "singer", 15);
        // pictures, and something to read
        Portrait('e', -54, 35, 3, "THE FOUNDER. DON'T ASK", 16); Portrait('e', 0, 36, 6, "UNCLE TEO, IN HIS GOOD COAT", 16); Pic('e', 43, 36, 20, 15, Art.View("view turnip", 21)); Notice('s', -8, 33, 30, 18, Say("club rules", 300, 180, "14080e", "d8a848", ("HOUSE RULES", .17f, "ffd890", 'f'), ("NO GUNS   ·   NO WELLIES", .12f, "ffffff", 'b'), ("NO CREDIT   ·   NO CRYIN'", .12f, "ffffff", 'b'), ("NOBODY SAW YE", .13f, "ff8ac0", 'b')), .5f); Notice('s', 26, 33, 20, 16, Say("club coats", 200, 160, "14080e", "d8a848", ("COATS €2", .2f, "ffd890", 'f'), ("SHAME: FREE", .14f, "ffffff", 'b')), .4f);
        foreach (float z in new[] { -32f, 18f, 66f }) Sconce('e', z, 31, "ff5a7a"); Sconce('s', -84, 31, "ff5a7a"); Sconce('n', -84, 31, "ff5a7a"); K.Pipe(.35f, blue, 6, new(123.4f, 51, -80), new(123.4f, 51, 82)); K.Pipe(.35f, pink, 6, new(-60, 51, 83.4f), new(122, 51, 83.4f));
        Glow(-20, 46, -44, "ff2a78", 4.2f, 11, true); Glow(40, 46, -44, "7a4aff", 4.4f, 11, true); Glow(10, 40, -8, "e878c8", 2.6f, 11); Glow(-84, 42, 2, "ffa060", 3f, 12, true); Glow(98, 38, 18, "ff6a70", 2.8f, 11); Glow(56, 42, 62, "ffb880", 2.4f, 11); Glow(-48, 40, 52, "b060ff", 2.4f, 10); Glow(104, 36, -62, "ffb060", 2f, 7);
        Mark(84, 62, MathF.PI); Mark(84, -58, HP); Mark(0, 12, -HP); Mark(-20, -34, -HP); Bin(-117, 74);
    }
}

public partial class People
{
    /// those who work there: 0 and 1 the men on the door, 2 behind the bar, 3 the singer, 4 at the stair. Nobody else is ever one of them
    public readonly List<int> House = new(); readonly List<Kind> house = new();
    static IEnumerable<Look_> HouseLooks(int man, int man2, int woman2, int priest)
    {
        Look_ P(string n, int head, int top, int legs, string topC, string legC, string hair, float fat, float tall) => new() { House = true, Name = n, Head = head, Top = top, Legs = legs, TopC = Hex(topC), LegC = Hex(legC), Hair = Hex(hair), Fat = fat, Tall = tall, NoCollar = top == priest };
        var a = P("man", man, priest, priest, "#16161b", "#121216", "#1c1410", .75f, 1.09f); a.Do = Hair_.Close; yield return a; a = P("man", man2, priest, priest, "#1c1820", "#121216", "#3a2a1c", 1.05f, 1.06f); a.Do = Hair_.Close; a.Beard = true; yield return a;
        a = P("woman", woman2, man2, woman2, "#4a1030", "#15131a", "#6a1c14", .25f, .99f); a.Skirt = true; a.Extra2 = Hex("#17131b"); yield return a; a = P("woman", woman2, man2, woman2, "#b88a22", "#15131a", "#c9a368", -.1f, 1.0f); a.Gown = Robe.Wrapper; a.C1 = Hex("#b88a22"); a.C2 = Hex("#e0b84a"); a.C3 = Hex("#8a6414"); yield return a;
        a = P("woman", woman2, man2, woman2, "#17171c", "#15131a", "#1c120e", 0, 1.0f); a.Skirt = true; a.Extra2 = Hex("#8a1424"); yield return a;
    }
}

public partial class Main
{
    const string ClubId = "club_letterkenny"; int clubBar = -1; Walker clubIn, clubSing, clubStair, clubOut, clubRow; double clubT = 40, clubLed, clubSaid, clubNear, clubSong, clubDraw; bool clubWarn; Task<float[]> clubTune; Sound.Engine clubPlay; partial class Walker { public bool Jigs; public double Up; }
    bool ClubBarred => days < clubBar; bool InClub => inRoom?.Id == ClubId;
    void ClubMake() { keeps["club"] = (() => clubBar.ToString(), s => clubBar = int.Parse(s)); }

    // ---- the door of it
    /// why he won't be let in, or null
    string ClubNo() => ClubBarred ? "Ye are barred. Tomorrow, maybe. Maybe not" : GunOut ? "Put that away. THEN we talk" : stars > 0 ? "Police behind you, and you come HERE? No" : drunk > 1.15 ? "You cannot find the door. Is good sign to go home" : null;
    void ClubDoor(Spot s, double d) { var no = ClubNo(); if (no == null) { Offer("Go intil the Velvet Turnip", d, () => GoIn(s.Id)); return; } Offer("Try the door", d, () => { if (clubOut != null && clubOut.Mood == Mood.Calm && clubOut.B.Root.Visible) Chat(clubOut, no, 3.4); else Say(ClubBarred ? "Barred. There's a photo of ye on it" : no); At("bump", px, py, .3f, .8f); }); }
    void ClubStreet(double dt)
    {
        if (people.House.Count < 5 || SpotOf(ClubId) is not { } s) return; if (clubOut == null) { double bx = 0, by = 0; bool ok = false; foreach (int k in new[] { 1, -1 }) foreach (double u in new[] { 21.0, 26, 32 }) { double x = s.X - Math.Sin(s.Face) * u * k - Math.Cos(s.Face) * 2, y = s.Y + Math.Cos(s.Face) * u * k - Math.Sin(s.Face) * 2; if (!ok && !feel.Inside(x, y, 6) && !feel.OnTar(x, y, 0)) { bx = x; by = y; ok = true; } } if (!ok) return; clubOut = Stand(people.House[0], bx, by, s.Face + Math.PI); clubOut.Who = "BOGDAN"; clubOut.Hard = true; clubOut.Life = 160; clubOut.Wits = 80; }
        var w = clubOut; var h = Him(); if (w.Mood == Mood.Dead || !w.B.Root.Visible || w.X > 1e6) { if (Far(w.StayX, w.StayY, h.x, h.y) > 1300 && !Seen(w.StayX, w.StayY) && !(w.Mood == Mood.Dead && (w.T < 20 || Seen(w.X, w.Y)))) { Mended(w); w.Life = 160; w.B.Root.Visible = true; (w.X, w.Y, w.Face) = (w.StayX, w.StayY, w.StayFace); } return; }
        if (w.Mood != Mood.Calm) return; double off = Far(w.X, w.Y, w.StayX, w.StayY), d = Far(w.X, w.Y, h.x, h.y); if (off > 12 && w.Tv <= 0) { if (!Seen(w.X, w.Y) && !Seen(w.StayX, w.StayY)) (w.X, w.Y) = (w.StayX, w.StayY); else w.Go(w.StayX, w.StayY, 60); } if (w.Tv > 0) return; w.Face += CarSim.WrapA((d < 150 ? Math.Atan2(h.y - w.Y, h.x - w.X) : w.StayFace) - w.Face) * Math.Min(1, dt * 4);
        if (d < 70 && car == null && indoors == null && t - clubSaid > 16) { clubSaid = t; Chat(w, ClubNo() ?? One(new[] { "Evening. Hands where I see them", "Wipe the boots. Is carpet", "No wellies. Is that wellies?", "Your wife was looking for you. I said nothing", "Is turnip. Is also velvet. Go in", "Fifteen years I stand here. Never once is it warm" }, rnd2), 3.4); }
    }

    // ---- who's in it
    void ClubFolk(Room r, Func<int, float, float, float, Inn.How, Walker> put)
    {
        clubIn = clubSing = clubStair = clubRow = null; clubT = 26 + rnd2.NextDouble() * 40; clubLed = clubNear = 0; clubWarn = false; if (people.House.Count < 5) return; var H = people.House; float hp = MathF.PI / 2;
        clubIn = put(H[1], r.Marks[1].x, r.Marks[1].z, r.Marks[1].face, Inn.How.Stand); clubIn.Who = "TEODOR"; clubIn.Hard = true; clubIn.Life = 170; clubIn.Wits = 80; clubSing = put(H[3], 6, -64, hp, Inn.How.Stand); clubSing.Who = "ZLATA"; clubSing.Up = 6.8; clubSing.Jigs = true; clubStair = put(H[4], r.Marks[2].x, r.Marks[2].z, r.Marks[2].face, Inn.How.Stand); clubStair.Who = "VESNA";
        if (hour is > 19 or < 4) for (int i = 0; i < 5; i++) { var w = put(Grown(rnd2), -14 + i * 13, -16 + i % 2 * 13, -hp + (i - 2) * .3f, Inn.How.Stand); w.Jigs = true; }
    }
    /// a grown man or woman from round about, for in there
    int Grown(Random d) { var s = SpotOf(ClubId); int k = s == null ? 0 : Local(s.X, s.Y, d, n => n is "man" or "woman" or "farmer"); return k > 0 ? k : 4; }
    /// one of them who's up dancing, or singing. In time to the music, more or less
    bool Jig(Walker w, double dt)
    {
        if (!w.Jigs || w.Mood != Mood.Calm) return false; double beat = clubSong * Math.Tau * Beats / 60 / 2 + w.Off * .12; bool sings = w == clubSing; w.X = w.StayX; w.Y = w.StayY; if (sings) { double d = Far(px, py, w.X, w.Y); w.Face += CarSim.WrapA(w.StayFace + Math.Sin(t * .4) * .35 + (d < 60 ? 0 : 0) - w.Face) * Math.Min(1, dt * 2); } else w.Face = w.StayFace + Math.Sin(t * .31 + w.Off) * .7;
        w.B.Show(w.X, w.Y, Feel.RoomZ + w.Up, w.Face, 0, dt); var m = w.B.Take(w.Kept ??= new Transform3D[34]); var f = new Vector3((float)Math.Cos(w.Face), 0, (float)Math.Sin(w.Face)); var r = new Vector3(-f.Z, 0, f.X); float s = (float)Math.Sin(beat), c = (float)Math.Abs(Math.Cos(beat)), k = sings ? .6f : 1;
        var pel = (Rag.Joint(m, Rag.Pel, Rag.HL) + Rag.Joint(m, Rag.Pel, Rag.HR)) / 2; var kn = new Vector3[2]; var ft = new Vector3[2]; for (int i = 0; i < 2; i++) { int sh = i == 1 ? Rag.ShR : Rag.ShL, th = i == 1 ? Rag.ThR : Rag.ThL; kn[i] = Rag.Joint(m, th, i == 1 ? Rag.KR : Rag.KL); ft[i] = Rag.Joint(m, sh, i == 1 ? Rag.FR : Rag.FL); }
        var by = r * (s * .9f * k) + Vector3.Down * (.3f + c * .7f * k); for (int i = 0; i < 34; i++) m[i].Origin += by; pel += by; var q = new Quaternion(Vector3.Up, s * .16f * k) * new Quaternion(f, -s * .07f * k); var turn = new Transform3D(new Basis(q), pel - new Basis(q) * pel); foreach (int i in Upper) m[i] = turn * m[i]; for (int i = 0; i < 2; i++) Bend(m, i == 1, kn[i] + f * 1.6f, ft[i]);
        var L = Rag.Joint(m, Rag.ArL, Rag.SL); var R = Rag.Joint(m, Rag.ArR, Rag.SR); if (sings) { var head = Rag.Joint(m, Rag.Head, Rag.HD); Rag.Reach(m, true, head + f * 3.4f + Vector3.Down * 3.4f + r * .5f, Vector3.Down + r); Rag.Fist(m, true, .7f); float o = (float)Math.Sin(t * .55 + 1); Rag.Reach(m, false, L + f * (3 + o * 2) - r * (3.2f + o) + Vector3.Up * (o * 4 - 1), Vector3.Down - r); }
        else foreach (int i in new[] { -1, 1 }) { float o = (float)Math.Sin(beat + (i > 0 ? 1.2 : 0) + w.Off); Rag.Reach(m, i > 0, (i > 0 ? R : L) + f * (3.6f + o * .8f) + r * (i * 1.6f) + Vector3.Up * (-2.6f + o * 1.8f + (w.Off > 6 ? 3 : 0)), Vector3.Down + r * i); }
        w.Pose = m; w.B.Lay(m, w.X, Feel.RoomZ + w.Up, w.Y); return true;
    }

    // ---- once a frame while he's in there
    void ClubOn(double dt)
    {
        if (!InClub) return; for (int i = 0; i < inRoom.Lamps.Count && i < 3; i++) { double b = clubSong * Beats / 60, k = b - Math.Floor(b); lamps[i].LightEnergy = inRoom.Lamps[i].E * (float)(.72 + .5 * Math.Exp(-k * 4) * (((int)b + i) % 2)); }
        if (clubSing != null && clubSing.Mood == Mood.Flee) { clubSing.B.Root.Visible = false; folkGone.Add(clubSing); clubSing = null; }   // (off by the back of the stage)
        // has he started something?
        bool mine_ = false; if (!clubWarn) foreach (var w in crowd) if (w != clubRow && w.Mood is Mood.Down or Mood.Dead or Mood.Fight && w != clubIn) mine_ = true; bool up = clubIn is { Mood: Mood.Calm or Mood.Fight } && clubIn.B.Root.Visible;
        if (GunOut && !MeDown) clubDraw += dt; else clubDraw = 0; if (!clubWarn && (mine_ || clubDraw > 2.2 || stars > 0 && raidOn || clubIn?.Mood == Mood.Fight)) { clubWarn = true; if (up) { Chat(clubIn, GunOut ? "Gun? In MY carpet?" : "Is enough. OUT", 3); clubIn.Mood = Mood.Fight; clubIn.T = 60; clubIn.Pose = null; } }
        if (clubWarn && up) { clubIn.Mood = Mood.Fight; clubIn.T = Math.Max(clubIn.T, 20); double d = Far(clubIn.X, clubIn.Y, px, py); if (d < 17 && !GunOut && !MeDown && dimT < 0) clubNear += dt; if (clubNear > 1.3) ClubOutHim(); }
        // the odd night somebody takes a set against him
        if (clubWarn || GunOut || stars > 0 || play != null || menuOpen || dimT >= 0) return; if (clubRow != null) { ClubRow(dt); return; } if ((clubT -= dt) > 0 || hour is > 5 and < 19) return; Walker best = null; double bd = 130; foreach (var w in crowd) if (w.Mood == Mood.Calm && !w.Staff && !w.Jigs && w.Who == null && w.B.Name is "man" or "farmer") { double d = Far(w.X, w.Y, px, py); if (d < bd && d > 18 && w.Mood == Mood.Calm && !w.Staff && w.Who == null && !w.Jigs) { bd = d; best = w; } } clubT = 50 + rnd2.NextDouble() * 60; if (best == null) return; clubRow = best; clubLed = 0; Chat(best, One(new[] { "You. Turnip-face. That's my seat ye're lookin' at", "Are you the boy sold me the van?", "He's laughin' at me. Are ye laughin' at me?", "I know that head. That head owes me forty euro" }, rnd2), 3.2);
    }
    void ClubRow(double dt)
    {
        var w = clubRow; double was = clubLed; clubLed += dt; if (!crowd.Contains(w) || w.Mood is Mood.Dead or Mood.Flee || !w.B.Root.Visible) { clubRow = null; return; } if (was < 3 && clubLed >= 3 && w.Mood == Mood.Calm) { w.Mood = Mood.Fight; w.T = 40; w.Pose = null; if (w.Held != null) { w.Held.QueueFree(); w.Held = null; } }
        // the man on the door lets it run a wee while. It's a show, and it's free
        if (clubLed > 13 && w.Mood is Mood.Fight or Mood.Calm && clubLed > 13) { if (clubIn is { Mood: Mood.Calm }) Chat(clubIn, "You, out. Dezzie, sit. Show is over", 3.2); w.Mood = Mood.Flee; w.T = 9; clubRow = null; clubT = 90 + rnd2.NextDouble() * 60; }
    }
    /// put out by the scruff, and barred till tomorrow
    void ClubOutHim() { clubNear = 0; clubBar = days + 1; At("bump", px, py, .9f, .7f); life = Math.Max(1, life - 9); GoOut(true); Say("Barred till tomorrow. Ye landed on yer good side"); if (clubOut is { Mood: Mood.Calm }) { Chat(clubOut, "And stay out. ...Mind the step", 3.4); clubSaid = t; } }

    // ---- what's to be had
    void ClubBarList(List<(string words, int price, Action pick)> l, string act)
    {
        l.Add(Buy("A pint o' stout, in a glass wi' a stem", 7, () => Sup(12, .34, "It tastes the same. It costs more"), act)); l.Add(Buy("The good stuff, from the freezer", 9, () => Sup(8, .55, "Smooth. I can't feel me ears"), act)); l.Add(Buy("The other stuff, from under the sink", 4, () => Sup(4, .7, "I can see through time"), act)); l.Add(Buy("Black bread and a pickle", 6, () => Sup(35, -.12, "Now THAT'S a pickle"), act)); l.Add(Buy("Tay. Two bags", 3, () => { Sup(5, -.4, "She put lemon in it. LEMON"); TwoBags(); }));
        l.Add(Buy("Fizz for the whole house", 12 * Math.Max(4, crowd.Count), () => { OnHim(); if (clubSing != null) Chat(clubSing, "For Mister Dezzie! Is for you, this one!", 3.4); }, null));
    }
    void ClubStairList(List<(string words, int price, Action pick)> l)
    {
        l.Add(Buy("An hour o' somebody's time", 80, () => ClubUp(One(new[] { "Ye talked about hedges the whole hour. She'd good points", "Ye lost at draughts. Twice. Best eighty euro ye ever spent", "Not a word to Fr. Brian. He was in the next room", "What happens up the stair stays up the stair. So did yer cap" }, rnd2), 1, true))); l.Add(Buy("Ten minutes and a cup o' tay", 20, () => ClubUp("She's a sister in Ballybofey. Ye know the hedge", .2, false))); l.Add(("Ask what's up there", 0, () => { if (clubStair != null) Chat(clubStair, One(new[] { "Rooms. Very quiet. Nobody has ever been there. Ask anybody", "Upstairs? Is storage. For turnips", "If you have to ask, is draughts" }, rnd2), 3.6); }));
    }
    /// up the stair: the screen goes black, and it's later
    void ClubUp(string after, double hours, bool well) { if (dimT >= 0) return; dimTo = null; dimT = 0; dimSwap = false; dimRest = () => { double from = hour; hour = (hour + hours) % 24; if (hour < from) { days++; } hourSeen = hour; if (well) { life = 100; wind = 1; } drunk = Math.Max(0, drunk - hours * .5); roomHour = null; pvx = pvy = 0; Say(after); }; }

    // ---- the music: made here, eight bars of it round and round. Loud inside, and a thump through the wall from the street
    const double Beats = 122;
    static float[] ClubTune(float sr)
    {
        int beat = (int)(sr * 60 / Beats), n = beat * 32; var d = new float[n]; var r = new Random(8); void At(double b, double secs, Func<double, double> f) { int i0 = (int)(b * beat), m = (int)(secs * sr); for (int i = 0; i < m; i++) d[(i0 + i) % n] += (float)f(i / (double)sr); } double Hz(double note) => 440 * Math.Pow(2, (note - 69) / 12); double Saw(double p) => 2 * (p - Math.Floor(p + .5));
        int[] root = { 45, 45, 41, 43, 45, 45, 50, 40 }; int[][] chord = { new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 57, 62, 65 }, new[] { 56, 59, 64 } }; int[] air = { 76, 0, 75, 76, 0, 72, 71, 69, 0, 69, 71, 72, 71, 0, 69, 68 };
        for (int b = 0; b < 32; b++) { double ph = 0; At(b, .22, s => { ph += (46 + 110 * Math.Exp(-s * 38)) / sr; return .62 * Math.Sin(ph * Math.Tau) * Math.Exp(-s * 13); }); At(b + .5, .06, s => .10 * (r.NextDouble() * 2 - 1) * Math.Exp(-s * 60)); if (b % 2 == 1) At(b, .13, s => .20 * (r.NextDouble() * 2 - 1) * Math.Exp(-s * 28)); int bar = b / 4; double low = Hz(root[bar] - 12); foreach (double o in new[] { .5, .75 }) At(b + o, .2, s => .22 * (Math.Sin(s * low * Math.Tau) + .4 * Saw(s * low)) * Math.Exp(-s * 6) * Math.Min(1, s * 300)); foreach (int k in chord[bar]) { double f = Hz(k); At(b + .5, .2, s => .055 * (Saw(s * f) + Saw(s * f * 1.006)) * Math.Exp(-s * 11) * Math.Min(1, s * 200)); } }
        for (int i = 0; i < 64; i++) { int k = air[i % 16]; if (k == 0) continue; double f = Hz(i / 16 % 2 == 1 && i % 16 > 9 ? k + (k == 71 || k == 68 ? 3 : 4) - 12 : k - 12); At(i * .5, .3, s => .075 * (Saw(s * f + .012 * Math.Sin(s * 38)) + .6 * Saw(s * f * 2.003)) * Math.Min(1, s * 90) * Math.Exp(-s * 5)); } float top = 0; foreach (float v in d) top = Math.Max(top, Math.Abs(v)); for (int i = 0; i < n; i++) d[i] *= .9f / top; return d;
    }
    void ClubHear(double dt)
    {
        clubSong += dt; double vol = 0; bool on = InClub; if (on) vol = clubSing == null && clubWarn ? 0 : .30; else if (inRoom == null && SpotOf(ClubId) is { } s && hour is > 18 or < 4) { var e = Ears(); double d = Far(SpotOf(ClubId).X, SpotOf(ClubId).Y, e.x, e.y); vol = d < 620 ? .16 * (1 - d / 620) * (1 - d / 620) : 0; } if (vol <= 0) { if (clubPlay != null) { clubPlay.Vol = 0; clubPlay.Gone = true; clubPlay = null; } return; } float sr = sound.SR; clubTune ??= Task.Run(() => ClubTune(sr)); if (!clubTune.IsCompletedSuccessfully) return; if (clubPlay == null) { clubPlay = sound.Start(clubTune.Result); clubSong = 0; } clubPlay.F = 1; clubPlay.In = .8f; clubPlay.Tone = on ? 6500 : 260; clubPlay.Vol = (float)vol; clubPlay.Pan = 0;
    }

    // ---- --club (--headless, --fixed-fps 60): in by the key, a drink, the stair, the row, thrown out and barred, a gun, and the music stopping
    IEnumerator<double> clRun; double clWait = .5; int clBad; void ClIs(string what, bool ok, string more = "") { GD.Print($"  {what}: {(ok ? "yes" : "NO")}{(more == "" ? "" : " (" + more + ")")}"); if (!ok) clBad++; }
    void ClubTest(double dt) { if ((clWait -= dt) > 0) return; clRun ??= ClubTries().GetEnumerator(); if (clRun.MoveNext()) { clWait = clRun.Current; return; } GD.Print(clBad == 0 ? "club: all as it should be" : $"club: {clBad} WRONG"); args.Remove("club"); GetTree().Quit(); }
    IEnumerable<double> ClubTries()
    {
        if (car != null) InOut(); Quiet(); gardaOff = true; money = 5000; hour = 22; clubBar = -1; var s = SpotOf(ClubId); ClIs("it's there, in Letterkenny", s is { Inside: true, Town: "LETTERKENNY" }); void Stood() { px = s.X; py = s.Y; yaw = pface = s.Face; pvx = pvy = 0; cinit = false; } Stood(); yield return 1.2; ClIs("a man on the door, out of the wall and off the road", clubOut != null && !feel.Inside(clubOut.X, clubOut.Y, 5) && Far(clubOut.X, clubOut.Y, s.X, s.Y) < 40); weapon = 1; yield return .3; ClIs("not in with a gun in his hand", GunOut && offerNow == "Try the door", offerNow); Tap(Key.E); yield return .9; ClIs("and the key doesn't take him in", inRoom == null); weapon = 0; yield return .3; Tap(Key.E); yield return 1; ClIs("without it he's let in", InClub);
        int all = crowd.Count, grown = 0, house = 0; foreach (var w in crowd) { if (w.B.Name is "man" or "woman" or "farmer") grown++; if (people.House.Contains(w.B.Kind)) house++; } ClIs($"{all} in it, all of them grown, {house} of the house", all > 12 && grown == all && house == 4); yield return 2; ClIs("she sings up on the stage", clubSing is { Mood: Mood.Calm } && Math.Abs(clubSing.B.Root.Position.Y - RoomFloor - 6.8) < 2.5, clubSing == null ? "nobody" : $"{clubSing.B.Root.Position.Y - RoomFloor:0.0}");
        clubT = 1e9; int m = money; foreach (var act in new[] { "bar", "stair", "singer" }) { Does(act); ClIs($"{act} puts up a list", menuOpen, menuL.Count + " on it"); if (act == "stair") { menuI = 0; life = 30; double h0 = hour; MenuPick(); yield return 1.4; ClIs("up the stair and down again an hour after, the better of it", money == m - 80 && life > 99 && hour - h0 is > .9 and < 1.2 && InClub, $"€{m - money}, life {life:0}, {hour - h0:0.00} h"); m = money; } if (menuOpen) MenuShut(); yield return .2; }
        // somebody takes a set against him
        life = 100; px = inRoom.X; py = inRoom.Y + 12; clubT = 0; yield return .5; ClIs("somebody takes a set against him", clubRow != null); var bad = clubRow; bool fought = false; for (int i = 0; i < 170 && clubRow != null; i++) { life = 100; if (meRag != null) { meRag = null; me.Mend(); } fought |= bad.Mood == Mood.Fight; yield return .1; } ClIs("he comes at him, and the man on the door ends it", fought && clubRow == null && InClub && !ClubBarred); clubT = 1e9; yield return 1; ClIs("and it's quiet after", !clubWarn && clubIn.Mood == Mood.Calm);
        // he starts it himself
        Fright(px, py, 260, 1, "punch"); yield return .3; ClIs("a punch thrown doesn't frighten the man on the door", clubIn is { Mood: not Mood.Flee } && clubIn.B.Root.Visible && crowd.Contains(clubIn)); foreach (var w in crowd) if (w != clubIn && w.Mood == Mood.Flee) w.Mood = Mood.Calm;
        var one = crowd.Find(w => w.Who == null && !w.Staff && !w.Jigs && w.Mood == Mood.Calm); Fell(one, new Vector3(30, 20, 0), .5f, 0); one.Mood = Mood.Down; one.T = 2; for (int i = 0; i < 250 && InClub; i++) { life = 100; if (meRag != null) { meRag = null; me.Mend(); } yield return .1; } ClIs("he puts somebody down, and he's put out", inRoom == null && ClubBarred && !feel.Inside(px, py, 5)); yield return 1.2; ClIs("the music's only through the wall now, or off", clubPlay == null || clubPlay.Tone < 400); Stood(); yield return .4; ClIs("barred: the door won't have him", offerNow == "Try the door", offerNow); var kept = keeps["club"].get(); clubBar = -1; keeps["club"].set(kept); ClIs("and it's kept with the game", ClubBarred); days++; yield return .3; ClIs("tomorrow he's let in", ClubNo() == null);
        // a gun
        GoIn(ClubId, true); yield return .5; weapon = 1; int had = crowd.Count; for (int i = 0; i < 30; i++) { life = 100; yield return .1; } ClIs("he stands about with a gun out, and the man on the door comes for him", clubIn.Mood is Mood.Fight or Mood.Down or Mood.Dead); Fright(px, py, 400, 1); yield return 5; ClIs($"a shot, and they run: {had} were in, {crowd.Count} are left, and the singer's off", crowd.Count < had * .6 && clubSing == null); GoOut(true); weapon = 0; Quiet(); yield return .5; px = feel.Towns[0].X; py = feel.Towns[0].Y; yield return 1; ClIs("a town away there's no music", clubPlay == null);
    }
}
