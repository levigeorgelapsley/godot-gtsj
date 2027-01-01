using Godot;
using System;
using System.Collections.Generic;
using Inn = Room;

/// The street talks. Who has something to say, and when; and it written over their heads, or along the bottom with who said it (T changes it over, and the choice is kept). TalkLines.cs is what they say.
/// For the rest of the game: Quip(somebody, what has happened, how likely) finds them a line and says whether they said it; Chat(somebody, words, secs) has them say just that. Neither is a voice: Cry (Noise.cs) is that
public partial class Main
{
    // how often: seconds between one bit of idle talk and the next, how long before the same person speaks again, how long before he's greeted again, how far off they can be read, and how many at once out of doors and in
    const double Hush1 = 2.5, Hush2 = 7, HelloWait = 40, Earshot = 170; const int MostOut = 4, MostIn = 3, NotTwice = 24;
    partial class Walker { public double QuipT = -99, HelloT = -99, BumpT = -99, SawT = -99; public int Bumps; }
    /// one thing said. Rank 0: only passing the time; 1: about something that has just happened; 2: told to say it. Up: how far it's lifted clear of a nearer one
    class Chatter
    {
        public Walker W; public Car C; public string S; public double T, Age; public int Rank; public bool Me; public List<string> L; public float Wide, High;
        // how each player sees it: [1] is player 2's
        readonly double[] look = new double[2], far = new double[2]; readonly bool[] sees = { true, true }; readonly float[] up = { -1, -1 }; readonly Vector2[] at = new Vector2[2]; static int I => noKeys ? 1 : 0; public readonly bool His = noKeys;
        public double LookT { get => look[I]; set => look[I] = value; } public double Far { get => far[I]; set => far[I] = value; } public bool Sees { get => sees[I]; set => sees[I] = value; } public float Up { get => up[I]; set => up[I] = value; } public Vector2 At { get => at[I]; set => at[I] = value; }
    }
    readonly List<Chatter> chats = new(), chatL = new(); readonly List<Piece> chatP = new(); readonly List<Rect2> chatR = new(); Piece subP; bool subtitles, chatUp; readonly Random talkDice = new(103);
    readonly Queue<string> spokenL = new(); readonly HashSet<string> spokenS = new(); readonly List<string> pool = new(); double idleAt = -99, quickAt = -99, idleT = 3, nearT, roadT, passT; Walker shoutBy; Car shoutCar; int idleSaid, quickSaid;
    class Yarn { public Walker A, B; public string[] L; public int I; public double T; } Yarn yarn;

    void TalkMake() { keeps["talk"] = (() => subtitles ? "subtitles" : "bubbles", s => subtitles = s == "subtitles"); if (args.ContainsKey("subtitles")) subtitles = true; }
    /// T, or left on the cross with the game stopped: bubbles over their heads, or words along the bottom
    void TalkWay() { subtitles = !subtitles; At("tick", Him().x, Him().y, .5f, 1.3f); if (!paused) Note(TalkIs); stopCard.QueueRedraw(); }
    string TalkIs => subtitles ? "Talk: subtitles" : "Talk: bubbles";

    // ---------------------------------------------------------------- finding something to say
    /// whose body it is, in a word: granny, farmer, woman, man, lad or priest
    static readonly string[] Bodies6 = { "granny", "farmer", "woman", "lad", "priest" }; static string BodyOf(Walker w) { foreach (var s in Bodies6) if (w.B.Name.StartsWith(s)) return s; return "man"; }
    string LineFor(string sort, string body, string what)
    {
        pool.Clear(); void Add(string who) { if (who != null && Lines_.TryGetValue(who + "." + what, out var l)) foreach (var s in l) if (!spokenS.Contains(s)) pool.Add(s); } Add(sort); if (sort is not ("drunk" or "tourist" or "nightout") || pool.Count == 0) { if (body != sort) Add(body); Add("any"); } return pool.Count == 0 ? null : pool[talkDice.Next(pool.Count)];
    }
    /// anybody who is only out for a walk: no guard, nobody a job has put there, nobody indoors, and nobody with business of his own
    static bool Plain(Walker w) => w.Remote == null && w.In == null && w.Law == null && w.Foe == null && w.Who == null && !w.Staff && w.Ex is not { Do: not 0 };
    static bool Upright(Walker w) => w.Rag == null && w.Mood is not (Mood.Dead or Mood.Down) && w.B.Root.Visible;
    /// is there a clear look at it from where the picture is taken? (a bubble is drawn over everything, walls and all)
    bool Shows(double x, double y) => Open(cam.GlobalPosition.X * U, cam.GlobalPosition.Z * U, x, y);
    /// he, she or it has something to say about that, if the odds are with it. False if not, or if it isn't the time. Anything but passing the time jumps the queue
    bool Quip(Walker w, string what, double odds = 1, double secs = 0, bool idle = false)
    {
        if (w == null || inRoom != null || talk.Count > 0 || liftT >= 0 || !Plain(w) || !Upright(w)) return false; var h = Him(); if (Far(w.X, w.Y, h.x, h.y) > Earshot || t < w.QuipT && (idle || !chats.Exists(c => c.W == w && c.Rank == 0))) return false;
        if (idle ? t - idleAt < Hush1 || chats.Count >= MostOut : t - quickAt < .3 || chats.Count >= MostOut && !chats.Exists(c => c.Rank == 0 && c.W != w)) return false; if (talkDice.NextDouble() > odds || !Shows(w.X, w.Y)) return false;
        var s = LineFor(SortOf(w), BodyOf(w), what); if (s == null) return false; Told(s); Put(new Chatter { W = w, S = s, T = secs > 0 ? secs : Takes(s), Rank = idle ? 0 : 1 }); w.QuipT = t + Hush2; if (idle) { idleAt = t; idleSaid++; } else { quickAt = t; quickSaid++; } return true;
    }
    string SortOf(Walker w) => KinOf(w).Id;
    static double Takes(string s) => 1.6 + s.Length * .05; void Told(string s) { spokenL.Enqueue(s); spokenS.Add(s); while (spokenL.Count > NotTwice) spokenS.Remove(spokenL.Dequeue()); }
    /// somebody says just that
    void Chat(Walker w, string s, double secs) { if (w != null) Put(new Chatter { W = w, S = s, T = secs, Rank = 2 }); }
    /// and somebody in a car
    void Chat(Car c, string s, double secs) { if (c != null) Put(new Chatter { C = c, S = s, T = secs, Rank = 2 }); }
    /// himself. Through his own eyes, or at the wheel, there's no head to put it over: it goes along the bottom
    void Mouth(string s, double secs) { if (first || car != null || meRag != null) { Note(s); return; } Put(new Chatter { Me = true, S = s, T = secs, Rank = 2 }); }
    double XOf(Chatter c) => c.Me ? c.His == noKeys || pal == null ? px : pal.Px : c.W?.X ?? c.C.Sim.X; double YOf(Chatter c) => c.Me ? c.His == noKeys || pal == null ? py : pal.Py : c.W?.Y ?? c.C.Sim.Y;
    void Put(Chatter c) { chats.RemoveAll(o => c.Me && o.Me || c.W != null && o.W == c.W || c.C != null && o.C == c.C); int most = inRoom != null ? MostIn : MostOut; while (chats.Count >= most) { int k = 0; for (int i = 1; i < chats.Count; i++) if (chats[i].Rank < chats[k].Rank) k = i; chats.RemoveAt(k); } chats.Add(c); }
    /// what a driver, or somebody out of a car, roars: over his own head if he's near enough to be read. False: it has to go along the bottom
    bool Aloud(string s) { var w = shoutBy; var c = shoutCar; shoutBy = null; shoutCar = null; if (inRoom != null || talk.Count > 0) return false; var h = Him(); double secs = 1.4 + Takes(s); s = s.Trim('"'); if (w != null && Upright(w) && Far(w.X, w.Y, h.x, h.y) < Earshot - 15 && Shows(w.X, w.Y)) { Chat(w, s, secs); return true; } if (c != null && c != car && c.Root.Visible && Far(c.Sim.X, c.Sim.Y, h.x, h.y) < Earshot - 15 && Shows(c.Sim.X, c.Sim.Y)) { Chat(c, s, secs); return true; } return false; }

    // ---------------------------------------------------------------- whose turn it is
    bool Idling(Walker w) => Plain(w) && Upright(w) && w.Mood == Mood.Calm && t > w.QuipT; bool Late => hour is > 20.5 or < 5;
    void TalkOn(double dt)
    {
        if (args.ContainsKey("talk")) TalkTest(dt); if (inRoom != null || liftT >= 0 || meRag != null) { yarn = null; return; } var h = Him();
        // two of them at it: they stand, and look at each other, and it goes over and back
        if (yarn is { } y)
        {
            if (!Upright(y.A) || !Upright(y.B) || y.A.Mood != Mood.Calm || y.B.Mood != Mood.Calm || Busy(y.A) || Busy(y.B) || Far(y.A.X, y.A.Y, y.B.X, y.B.Y) > 60) { yarn = null; y.A.Wait = Math.Min(y.A.Wait, .5); y.B.Wait = Math.Min(y.B.Wait, .5); }
            else { void Turn(Walker a, Walker b) { a.Wait = Math.Max(a.Wait, .6); a.Face += CarSim.WrapA(Math.Atan2(b.Y - a.Y, b.X - a.X) - a.Face) * Math.Min(1, dt * 5); } Turn(y.A, y.B); Turn(y.B, y.A); if (t > y.T) { if (y.I >= y.L.Length) yarn = null; else if (talk.Count == 0 && t - idleAt >= Hush1) { var w = y.I % 2 == 0 ? y.A : y.B; string s = y.L[y.I++]; double secs = Math.Max(Hush1 + .2, Takes(s) + .2); if (chats.Count < MostOut || chats.Exists(c => c.W == w)) { Put(new Chatter { W = w, S = s, T = secs, Rank = 0 }); idleAt = t; idleSaid++; w.QuipT = t + Hush2; } y.T = t + secs; } } }
        }
        nearT -= dt; if (nearT > 0) return; nearT = .12; double fx = Math.Cos(pface), fy = Math.Sin(pface); bool foot = car == null;
        foreach (var w in folk)
        {
            double dx = w.X - h.x, dy = w.Y - h.y; if (Math.Abs(dx) > 150 || Math.Abs(dy) > 150 || !Plain(w) || !Upright(w) || w.Mood != Mood.Calm) continue; double d = Math.Sqrt(dx * dx + dy * dy);
            // walked into
            if (foot && d < 11.5 && t - w.BumpT > 2.5 && h.v > 25 && (dx * h.vx + dy * h.vy) > 0) { w.BumpT = t; w.Bumps++; Bumped(w, d); continue; } if (Busy(w)) continue;
            if (!foot) { if (h.v > 330 && d < 90 && Quip(w, "fast", .3)) continue; } else if (h.v < 90 && d < 45 && t - w.HelloT > HelloWait && Math.Cos(Math.Atan2(-dy, -dx) - w.Face) > .3) { w.HelloT = t; if (life < 40 ? Quip(w, "hurt", .8) : Quip(w, "hello", .34)) { if (!feel.OnTar(w.X, w.Y, 0)) w.Wait = Math.Max(w.Wait, 1.6); continue; } }
            if (stars > 0 && d < 110 && t - w.HelloT > 14) { w.HelloT = t; Quip(w, "wanted", .3); }
        }
        // somebody held up behind him, with a horn and an opinion
        if (foot && t > roadT && feel.OnTar(px, py, 0)) foreach (var d in drivers) if (d.Person && Math.Abs(d.C.Sim.Speed) < 12 && d.C.Driver != null && d.C.Root.Visible) { double dx = px - d.C.Sim.X, dy = py - d.C.Sim.Y, on = dx * Math.Cos(d.C.Sim.Angle) + dy * Math.Sin(d.C.Sim.Angle); if (on < 0 || on > 95 || Math.Abs(-dx * Math.Sin(d.C.Sim.Angle) + dy * Math.Cos(d.C.Sim.Angle)) > 22) continue; if ((passT += .12) < 1.4) break; passT = 0; roadT = t + 9 + talkDice.NextDouble() * 6; if (talk.Count == 0 && LineFor("driver", null, "road") is { } s) { Told(s); Chat(d.C, s, Takes(s)); Horn(d.C, .7f); } break; }
        // and nothing much happening: one of those that can be seen passes the time
        if ((idleT -= .12) > 0 || yarn != null || talk.Count > 0 || !foot && h.v > 90) return; idleT = 1.6 + talkDice.NextDouble() * 3.4; Walker best = null; int n = 0; foreach (var w in folk) if (Idling(w) && !Busy(w) && Far(w.X, w.Y, h.x, h.y) < 135 && Seen(w.X, w.Y) && talkDice.Next(++n) == 0) best = w; if (best == null) return;
        Walker other = null; double od = 48; foreach (var w in folk) if (w != best && Idling(w) && !Busy(w)) { double d = Far(w.X, w.Y, best.X, best.Y); if (d < od && d > 9) { od = d; other = w; } }
        if (other != null && !best.Stays && !other.Stays && talkDice.NextDouble() < .7 && !feel.OnTar(best.X, best.Y, 0) && !feel.OnTar(other.X, other.Y, 0) && Shows(best.X, best.Y) && Shows(other.X, other.Y)) { for (int go = 0; go < 8; go++) { var l = Late && talkDice.NextDouble() < .5 ? AnyYarn(Nights) : AnyYarn(Yarns); if (spokenS.Contains(l[0])) continue; foreach (var s in l) Told(s); yarn = new Yarn { A = best, B = other, L = l, T = t + .7 }; return; } }
        Quip(best, best.Idle is { There: true, Do: not Doing.Lean } bi ? bi.Do switch { Doing.Phone => "phone", Doing.Smoke => "smoke", Doing.Queue => "queue", _ => "mutter" } : Late && talkDice.NextDouble() < .35 ? "night" : talkDice.NextDouble() < .25 && BodyOf(best) != "priest" ? "phone" : "mutter", 1, 0, true);
    }
    string[] AnyYarn(string[][] l) => l[talkDice.Next(l.Length)];
    /// taken up with something that has happened (Nature.cs)
    bool Busy(Walker w) => w.Act != Act.None || w.FeltAt >= 0;
    // (three times, and some will have had enough of it)
    void Bumped(Walker w, double d) { w.Wait = Math.Max(w.Wait, .8); if (w.Bumps >= 3 && w.Act != Act.Hands && !natureOff) { w.Bumps = 0; if (kinDice.NextDouble() < w.Bile) { Unmind(w); w.Mood = Mood.Fight; w.T = 14; w.QuipT = -99; Quip(w, "brave", 1); return; } } Quip(w, "bump", .75); if (!Busy(w)) Startle(w, px, py, "bump", 8, 60); }

    // ---------------------------------------------------------------- writing it up
    string Called(Chatter c) => c.Me ? "DEZZIE" : c.C != null ? "DRIVER" : c.W.Who != null ? c.W.Who.ToUpperInvariant() : (Plain(c.W) ? KinOf(c.W).Name : BodyOf(c.W)).ToUpperInvariant();
    void Chats(double dt)
    {
        // (chatUp: something is still written up, so this has to be called again to take it down, even if nobody is talking any more)
        bool indoor = inRoom != null; chatUp = false; var h = Him(); for (int i = chats.Count - 1; i >= 0; i--)
        {
            var c = chats[i]; c.Age += dt; if (!indoor && (talk.Count > 0 && c.Rank < 2 || c.Rank == 0 && c.W != null && c.W.Mood != Mood.Calm)) c.T = Math.Min(c.T, .25);   // (hushed for somebody with a job for him; and nobody goes on about the milk with a gun going off)
            if ((c.T -= dt) < 0 || (c.Me ? c.His == noKeys && (car != null || meRag != null || first) : c.W != null ? c.W.Rag != null || !c.W.B.Root.Visible || !folk.Contains(c.W) || indoor != IsIndoors(c.W.X, c.W.Y) : indoor || AtWheel(c.C) || !c.C.Root.Visible || c.C.SeatOf(0) is { Dead: true } || c.Age > 1.5 && c.C.Driver == null)) { chats.RemoveAt(i); continue; } double x = XOf(c), y = YOf(c); c.Far = indoor ? Far(x, y, px, py) : Far(x, y, h.x, h.y); if (!indoor && c.Far > Earshot + 5 && (pal == null || !noKeys && Far(x, y, pal.Car?.Sim.X ?? pal.Px, pal.Car?.Sim.Y ?? pal.Py) > Earshot + 5)) { chats.RemoveAt(i); continue; } if ((c.LookT -= dt) < 0) { c.LookT = .25; c.Sees = c.Me || indoor || Shows(x, y); }
        }
        chatL.Clear(); chatL.AddRange(chats); chatL.Sort(static (a, b) => a.Far.CompareTo(b.Far)); int z = indoor ? 23 : 20; float row = z + 6;
        while (chatP.Count < MostOut) { int k = chatP.Count; var p = new Piece { Visible = false }; p.On = q => ChatDraw(q, k); face.AddChild(p); face.MoveChild(p, 0); chatP.Add(p); }
        if (subP == null) { subP = new Piece { Visible = false, On = SubDraw }; face.AddChild(subP); face.MoveChild(subP, chatP.Count); }
        subP.Visible = subtitles && chats.Count > 0 && hud.Visible; if (subP.Visible) { chatUp = true; subP.Position = new Vector2(page.X / 2, prompt.Position.Y - (prompt.Visible || talkWas ? 52 : 0)); long say = 7; foreach (var c in chats) say = say * 31 + c.S.GetHashCode() + (c.Far < Earshot - 25 || indoor ? 1 : 0); subP.Say(say + (long)page.X); }
        // the nearest is drawn where it belongs, and on top; whoever is farther off has his lifted clear of it
        chatR.Clear(); for (int i = 0; i < chatP.Count; i++)
        {
            var p = chatP[i]; if (i >= chatL.Count || subtitles || !hud.Visible || !chatL[i].Sees) { p.Visible = false; if (i < chatL.Count) chatL[i].Up = -1; continue; } var c = chatL[i]; double x = XOf(c), y = YOf(c); var at = P(x, feel.Ground(x, y) + (c.Me ? 34 : c.C != null ? c.C.Kind.Name is "van" or "tractor" ? 39 : 29 : HeadOf(c.W)), y); if (cam.IsPositionBehind(at)) { p.Visible = false; c.Up = -1; continue; }
            if (c.L == null) { c.L = Evenly(c.S, z, indoor ? 380 : 330); foreach (var o in c.L) c.Wide = Math.Max(c.Wide, Piece.Wide(Piece.Bold, o, z)); c.Wide += 32; c.High = c.L.Count * row + 16; }
            var q = OnPage(at); if (!indoor && (q.X < -60 || q.X > page.X + 60 || q.Y > page.Y + 60)) { p.Visible = false; c.Up = -1; continue; } c.At = new Vector2(Math.Clamp(q.X, c.Wide / 2 + 12, page.X - c.Wide / 2 - 12), Math.Clamp(q.Y, c.High + 26, page.Y - 90)); float up = 0; Rect2 R() => new(c.At.X - c.Wide / 2 - 3, c.At.Y - up - c.High - 18, c.Wide + 6, c.High + 6); for (int go = 0; go < 4; go++) foreach (var r in chatR) if (R().Intersects(r)) up += R().End.Y - r.Position.Y + 2; if (c.At.Y - up - c.High < 14) { p.Visible = false; continue; } chatR.Add(R());
            c.Up = c.Up < 0 ? up : Mathf.MoveToward(c.Up, up, (float)dt * 420); p.Visible = chatUp = true; p.Position = (c.At - new Vector2(0, c.Up)).Round(); p.Modulate = new Color(1, 1, 1, (float)(Math.Clamp(c.T * 4, 0, 1) * Math.Clamp(c.Age * 9, 0, 1) * (indoor ? 1 : Math.Clamp((Earshot - c.Far) / 40, 0, 1)))); p.Say(c.S.GetHashCode() * 1000L + (int)(c.Up / 2));
        }
    }
    /// where the words go over him: lower if he's sat, or down on his hunkers
    double HeadOf(Walker w) => w == veilMan ? 18 : w.In != null && w.Pose != null && w.Do == Inn.How.Sit ? w.High + 19.5 : 33 - (w.PoseIs == Act.Cower ? 11 * w.PoseK : w.PoseIs == Act.Hands ? -4 * w.PoseK : 0);
    void ChatDraw(Piece q, int k)
    {
        if (k >= chatL.Count || chatL[k].L == null) return; var c = chatL[k]; int z = inRoom != null ? 23 : 20; float row = z + 6, w = c.Wide, h = c.High; var line = c.Rank == 1 ? Stamp.Whin : Stamp.Cream; q.Plate(new Rect2(-w / 2 + 3, -h - 11, w, h), new Color(0, 0, 0, .3f), 9); if (c.Up > 4) { q.DrawLine(new(0, -17), new(0, c.Up), Stamp.Ink, 6); q.DrawCircle(new(0, c.Up), 6, Stamp.Ink); q.DrawLine(new(0, -17), new(0, c.Up), line, 2); q.DrawCircle(new(0, c.Up), 3.5f, line); }   // (lifted: a string down to whoever said it) else q.DrawColoredPolygon(new Vector2[] { new(-9, -17), new(9, -17), new(0, 0) }, Stamp.Ink);
        q.Plate(new Rect2(-w / 2, -h - 15, w, h), Stamp.Ink, 9, 2, line); for (int i = 0; i < c.L.Count; i++) q.Text(Piece.Bold, c.L[i], 0, -h - 15 + z + 7 + i * row, z, Stamp.Cream, .5f);
    }
    // along the bottom: who, and what, the newest lowest
    void SubDraw(Piece p) { float y = 0; for (int i = chats.Count - 1; i >= 0 && y > -132; i--) { var c = chats[i]; if (inRoom == null && c.Far >= Earshot - 25) continue; string who = Called(c) + ":"; int z = 25; while (z > 17 && Piece.Wide(Piece.Bold, who, z) + Piece.Wide(Piece.Plain, c.S, z) > page.X * .62f) z--; float a = Piece.Wide(Piece.Bold, who, z), b = Piece.Wide(Piece.Plain, c.S, z), w = a + b + 42, x = -w / 2; p.Plate(new Rect2(x, y - 21, w, 40), new Color(Stamp.Ink, .82f), 8); p.Text(Piece.Bold, who, x + 16, y + 8, z, Stamp.Whin); p.Text(Piece.Plain, c.S, x + 26 + a, y + 8, z, Stamp.Cream); y -= 44; } }
    // (and no word left on a line by itself, if a narrower bubble would hold it in as many)
    static List<string> Evenly(string s, int z, float wide) { var l = Broken(s, z, wide); if (l.Count > 1) for (float w = wide * .5f; w < wide; w += 14) { var o = Broken(s, z, w); if (o.Count == l.Count) return o; } return l; }
    static List<string> Broken(string s, int z, float wide) { var l = new List<string>(); string at = ""; foreach (var w in s.Split(' ')) { string n = at == "" ? w : at + " " + w; if (at != "" && Piece.Wide(Piece.Bold, n, z) > wide) { l.Add(at); at = w; } else at = n; } l.Add(at); return l; }
}
