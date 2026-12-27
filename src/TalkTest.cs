using Godot;
using System;
using System.Collections.Generic;

/// --talk (with --headless --fixed-fps 60): stands people about him and listens. --talkpic=crowd, pair, far, car (with --shot): somebody saying something, for a picture. --subtitles starts with the words along the bottom
public partial class Main
{
    IEnumerator<double> talkRun; double talkWait; int talkBad; bool talkPosed; readonly HashSet<Chatter> talkSeen = new(); readonly List<string> talkSaid = new(); double talkGap = 99, talkIdle = -99; int talkMost; bool talkMeet;
    void TalkIsSo(string what, bool ok) { GD.Print($"  {what}: {(ok ? "yes" : "NO")}"); if (!ok) talkBad++; }
    void TalkTest(double dt)
    {
        if (!ready || t < .4) return; if (args["talk"] == "pic") return; life = 100; talkMost = Math.Max(talkMost, chats.Count); foreach (var c in chats) if (talkSeen.Add(c)) { talkSaid.Add(c.S); if (c.Rank == 0) { talkGap = Math.Min(talkGap, t - talkIdle); talkIdle = t; } }
        talkRun ??= TalkPlay(); if ((talkWait -= dt) > 0) return; if (!talkRun.MoveNext()) { GD.Print(talkBad == 0 ? "talk: all as it should be" : $"talk: {talkBad} WRONG"); GetTree().Quit(); return; } talkWait = talkRun.Current;
    }
    // everybody but these gone, and these stood where they're put
    void Emptied() { foreach (var w in folk) if (w.Law == null && w.Ex == null) { Mended(w); w.X = w.Y = 1e7; w.Stays = true; w.B.Root.Visible = false; } foreach (var c in cars) if (c != mine) c.Sim.X += 1e6; foreach (var d in new List<Traffic.Driver>(drivers)) drivers.Remove(d); chats.Clear(); yarn = null; idleT = 9e9; }
    Walker Put(int i, double on, double side, double face = Math.PI) { var w = folk[i]; Mended(w); w.B.Root.Visible = true; w.Stays = false; w.Wait = 1e6; w.X = px + Math.Cos(yaw) * on - Math.Sin(yaw) * side; w.Y = py + Math.Sin(yaw) * on + Math.Cos(yaw) * side; w.Face = yaw + face; w.HelloT = w.QuipT = w.BumpT = -99; return w; }
    IEnumerator<double> TalkPlay()
    {
        // the lines themselves
        int n = 0, bad = 0; var known = new HashSet<string> { "hello", "phone", "mutter", "night", "bump", "fast", "jump", "wanted", "hurt", "gun", "aimed", "spared", "robbed", "brave", "shot", "punch", "hit", "body", "bless", "blast", "flee", "cower", "again", "gawk", "road" }; string old = "rod" + "gers"; void Look(string k, string s) { n++; if (string.IsNullOrWhiteSpace(s) || s.Length >= 60 || s.ToLowerInvariant().Contains(old)) { bad++; GD.Print($"    {k}: \"{s}\" ({s.Length})"); } }
        foreach (var (k, l) in Lines_) { if (!known.Contains(k.Split('.')[1])) { bad++; GD.Print("    nobody asks for " + k); } foreach (var s in l) Look(k, s); } foreach (var l in Yarns) { foreach (var s in l) Look("yarn", s); if (l.Length != 3) bad++; } foreach (var l in Nights) foreach (var s in l) Look("night", s); foreach (var k in known) if (k != "road" && k != "bless" && !Lines_.ContainsKey("any." + k)) { bad++; GD.Print("    nothing for any." + k); } TalkIsSo($"{n} lines, none empty, none too long, no old surname", bad == 0);
        var (ox, oy) = Open(); px = ox; py = oy; yaw = pface = 0; pitch = .28; cinit = false; Emptied(); yield return .6; Emptied();
        // one before him, and one too far off
        var woman = Put(KindIn("woman"), 40, 0); int said = 0; for (int i = 0; i < 10; i++) { woman.HelloT = woman.QuipT = -99; chats.Clear(); yield return .5; if (chats.Exists(c => c.W == woman && c.Rank == 1)) said++; } TalkIsSo($"a woman he walks up to says hello ({said} in 10)", said is >= 1 and <= 9);
        Put(folk.IndexOf(woman), 200, 0); bool heard = false; for (int i = 0; i < 40; i++) { woman.QuipT = -99; heard |= Quip(woman, "hello"); } TalkIsSo("one 200 off says nothing", !heard);
        // a house in between
        Put(folk.IndexOf(woman), 40, 0); chats.Clear(); woman.QuipT = -99; yield return .3; TalkIsSo("in the open she can be heard", Shows(woman.X, woman.Y)); { bool found = false; for (int k = 0; k < 400 && !found; k++) foreach (var b in feel.BoxesBy(feel.At[0] + Math.Cos(k * 2.4) * k * 5, feel.At[1] + Math.Sin(k * 2.4) * k * 5)) { if (b.Low || Math.Min(b.W, b.H) < 60 || Math.Min(b.W, b.H) > 140) continue; bool wide = b.W > b.H; double a = b.A + (wide ? Math.PI / 2 : 0), r = Math.Min(b.W, b.H) / 2 + 14; if (feel.Inside(b.X - Math.Cos(a) * r, b.Y - Math.Sin(a) * r, 5) || feel.Inside(b.X + Math.Cos(a) * r, b.Y + Math.Sin(a) * r, 5)) continue; px = b.X - Math.Cos(a) * r; py = b.Y - Math.Sin(a) * r; yaw = pface = a; cinit = false; Put(folk.IndexOf(woman), r * 2, 0); found = true; break; } if (found) { yield return .5; Emptied(); var w2 = Put(folk.IndexOf(woman), Far(px, py, woman.X, woman.Y) is < 400 and var q ? q : 120, 0); Chat(w2, "Can ye see this?", 5); yield return .7; TalkIsSo("behind a house nothing is written over her, and she doesn't start", !chatP.Exists(p => p.Visible) && !Quip(w2, "hello")); } else TalkIsSo("a house to try it behind", false); }
        px = ox; py = oy; yaw = pface = 0; cinit = false; yield return .5;
        // two in a line, both talking
        Emptied(); var one = Put(1, 50, 1); var two = Put(2, 95, 4); yield return .4; Chat(one, "Seven euro for a sandwich, and not even a plate", 6); Chat(two, "Was there gold in it, or was it only the egg?", 6); yield return 1; TalkIsSo($"two talking at once, one behind the other, are both to be read (the farther lifted {chatL[^1].Up:0})", chatR.Count == 2 && !chatR[0].Intersects(chatR[1]) && chatP[0].Visible && chatP[1].Visible);
        // walked into
        chats.Clear(); one.BumpT = one.QuipT = -99; int b0 = one.Bumps; for (int i = 0; i < 30 && one.Bumps == b0; i++) { px += 1.6; pvx = 60; yield return .017; } TalkIsSo("walked into, and she knows it", one.Bumps == b0 + 1); px = ox; pvx = 0; cinit = false; yield return .4;
        // thirty of them, for a minute
        Emptied(); var r2 = new Random(5); for (int i = 0; i < Math.Min(30, folk.Count); i++) if (folk[i].Law == null) { var w = Put(i, 20 + r2.NextDouble() * 110, (r2.NextDouble() - .5) * 120, r2.NextDouble() * 6); w.HelloT = t; w.Wait = 0; w.Stays = false; } idleT = 0; talkSaid.Clear(); talkGap = 99; talkIdle = t - 99; talkMost = 0; int y0 = 0; for (int i = 0; i < 60; i++) { if (yarn != null) y0++; foreach (var w in folk) if (w.B.Root.Visible && Far(w.X, w.Y, px, py) > 140 && w.X < 1e6) { w.X = px + (r2.NextDouble() - .5) * 200; w.Y = py + (r2.NextDouble() - .5) * 200; } yield return 1; }
        bool twice = false; for (int i = 0; i < talkSaid.Count; i++) for (int j = Math.Max(0, i - 20); j < i; j++) twice |= talkSaid[i] == talkSaid[j]; TalkIsSo($"thirty people for a minute: {talkSaid.Count} things said, some of it two at a time ({y0} s)", talkSaid.Count is >= 10 and <= 40 && y0 > 3); TalkIsSo($"never more than {MostOut} at once ({talkMost})", talkMost <= MostOut); TalkIsSo($"never one idle remark on top of another ({talkGap:0.0} s)", talkGap >= Hush1 - .02); TalkIsSo("nothing said twice in twenty", !twice); GD.Print("    " + string.Join(" / ", talkSaid.GetRange(0, Math.Min(6, talkSaid.Count))));
        // somebody with a job for him is talking (always one line more waiting, or there would be half a second between them when anybody may speak)
        chats.Clear(); yarn = null; talkSaid.Clear(); for (int i = 0; i < 12; i++) { while (talk.Count < 2) Speak("Nuala", "Hold yer whisht a minute and listen to me, Dezzie, it's important"); yield return .5; } TalkIsSo($"nobody butts in on a job ({talkSaid.Count})", talkSaid.Count == 0); talk.Clear();
        // the other way of writing it, and keeping the choice
        Emptied(); Chat(Put(1, 50, 0), "It's all along the bottom now", 5); bool was = subtitles; Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.T, Keycode = Key.T, Pressed = true }); Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.T, Keycode = Key.T, Pressed = false }); yield return .3; string kept = keeps["talk"].get(); TalkIsSo("T puts it along the bottom", subtitles != was && subP.Visible == subtitles && !chatP.Exists(p => p.Visible && subtitles)); keeps["talk"].set(was ? "subtitles" : "bubbles"); bool back1 = subtitles == was; keeps["talk"].set(kept); TalkIsSo("and that's kept", back1 && subtitles != was && kept == "subtitles"); subtitles = was;
        // a driver
        Emptied(); mine.Sim.X = px + 90; mine.Sim.Y = py + 20; mine.Sim.Vx = mine.Sim.Vy = mine.Sim.Speed = 0; yield return .3; Shout("\"There's a chicken curry on that seat, hi!\"", 0, null, mine); yield return .3; TalkIsSo("a roar from a car is written over the car", chats.Exists(c => c.C == mine && !c.S.Contains('"'))); mine.Sim.X = px + 900; Shout("\"I know yer mother!\"", 0, null, mine); yield return 2.4; TalkIsSo("and from far off it goes along the bottom", saying == "\"I know yer mother!\"");
    }
    int KindIn(string body) { for (int i = 0; i < folk.Count; i++) if (folk[i].Law == null && folk[i].Ex == null && BodyOf(folk[i]) == body) return i; return 0; }
    /// --talkpic
    void TalkPic()
    {
        if (talkPosed || !args.TryGetValue("talkpic", out var k) || !ready || shotAt > 60) return; talkPosed = true; keysTill = 0; if (k == "crowd") { var r = new Random(3); for (int i = 0; i < 18; i++) Put(i, 34 + r.NextDouble() * 110, (r.NextDouble() - .5) * 110, r.NextDouble() * 6).Wait = 60; Chat(folk[2], "Did ye hear about Concepta's hip?", 60); Chat(folk[5], "I came out for somethin'.", 60); Chat(folk[9], "SLOW DOWN! Ye'll kill somebody! ...Me!", 60); Chat(folk[12], "It's goin' to me voicemail and I'm ON it.", 60); return; }
        Emptied(); if (k == "pair") { Put(1, 52, -6, 2.2); Put(3, 84, 6, 3.6); Chat(folk[1], "Seven euro for a sandwich.", 60); Chat(folk[3], "Was there gold in it?", 60); } if (k == "far") { Put(1, 140, 0); Chat(folk[1], "Soft day.", 60); Put(3, 60, 24); Chat(folk[3], "I'm not idle. I'm supervisin'.", 60); } if (k == "car") { mine.Sim.X = px + Math.Cos(yaw) * 80; mine.Sim.Y = py + Math.Sin(yaw) * 80; mine.Sim.Angle = yaw + 2.4; Chat(mine, "Are ye crossin' or are ye campin'?", 60); }
    }
}
