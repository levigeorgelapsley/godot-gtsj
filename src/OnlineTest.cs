using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// --online (with --headless --fixed-fps 60): first he's the host and a pretend player joins him down a real line on this PC; then he's the one that joins, and the host's a pretend one. What each is told, what it does about it, and that nonsense gets nobody anywhere.
/// It says nothing about how it looks, nor two real games on two PCs: that has to be played
public partial class Main
{
    IEnumerator<int> onT; int onWait, onBad; ENetMultiplayerPeer farEnd; readonly List<byte[]> farGot = new(); bool farOff;
    void OnlineTest()
    {
        if (!ready || t < .5) return; bool halved = args.ContainsKey("splittest"); string its = halved ? "split" : "online"; onT ??= halved ? SplitGoes() : OnlineGo(); if (farEnd != null) { if (farEnd.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Disconnected) farOff = true; else { farEnd.Poll(); while (farEnd.GetAvailablePacketCount() > 0) farGot.Add(farEnd.GetPacket()); } }
        if (onWait-- > 0) return; if (onT.MoveNext()) { onWait = onT.Current; return; } GD.Print(onBad == 0 ? $"{its}: all as it should be" : $"{its}: {onBad} WRONG"); args.Remove(its == "split" ? "splittest" : its); GetTree().Quit(onBad == 0 ? 0 : 1);
    }
    void OnIs(string s, bool ok, string more = "") { GD.Print($"  {s}: {(ok ? "yes" : "NO")}{(more == "" ? "" : $" ({more})")}"); if (!ok) onBad++; }
    void FarSay(int to, byte[] b, bool sure = true) { farEnd.SetTargetPeer(to); farEnd.TransferMode = sure ? MultiplayerPeer.TransferModeEnum.Reliable : MultiplayerPeer.TransferModeEnum.UnreliableOrdered; farEnd.PutPacket(b); }
    int FarCount(Word w) => farGot.FindAll(b => b.Length > 0 && b[0] == (byte)w).Count;
    ENetMultiplayerPeer FarJoin(int port) { farGot.Clear(); farOff = false; var p = new ENetMultiplayerPeer(); p.CreateClient("127.0.0.1", port); return p; }
    static byte[] HelloAs(string ver, string name) => Said(Word.Hello, w => { w.Write(LinkWords); w.Write(ver); w.Write(name); });
    Bearing FarAt(double x, double y, byte flags = 0) => new() { X = (float)x, Y = (float)y, Z = (float)feel.Ground(x, y), Flags = flags };
    static byte[] PlayerSays(int id, Bearing b) => Said(Word.Player, w => { w.Write(id); b.Write(w); });

    IEnumerator<int> OnlineGo()
    {
        const int port = 24699; gardaOff = true;
        // ---- what's written is what's read
        { var b = new Bearing { Flags = 18, Weapon = 4, Shots = 250, X = 61000.5f, Y = -42000, Z = 33, Face = -2, Speed = 58, Pitch = .5f, HasCar = true, Kind = 2, CarFlags = 9, R = 1, G = 2, B = 3, Cx = 5, Cy = 6, Cz = 7, Ca = 1, Cvx = -300, Cvy = 20, Steer = -.5f }; using var m = new MemoryStream(); using var w = new BinaryWriter(m); b.Write(w); w.Flush(); m.Position = 0; using var r = new BinaryReader(m); OnIs("where somebody is comes out as it went in", Bearing.Read(r).Equals(b) && m.Position == m.Length, $"{m.Length} bytes"); }
        { var b = FarAt(0, 0); b.X = float.NaN; using var m = new MemoryStream(); using var w = new BinaryWriter(m); b.Write(w); w.Flush(); m.Position = 0; using var r = new BinaryReader(m); bool threw = false; try { Bearing.Read(r); } catch (InvalidDataException) { threw = true; } OnIs("a place that's no number is thrown out", threw); }
        OnIs("a name is only a name", NameOnly("  <b>Big\nJim</b> of the long townland") is { Length: <= 16 } nn && !nn.Contains('<') && !nn.Contains('\n') && NameOnly("%%%") == "Dezzie");

        { bool all = true; foreach (string a in new[] { "192.168.1.20", "10.0.0.7", "100.101.102.103", "0.0.0.0", "255.255.255.255" }) all &= JoinCode(a) is { Length: 9 } jc && IsCode(jc, out var back) && back == a && IsCode(jc.ToLowerInvariant().Replace("-", "").Replace('0', 'o'), out back) && back == a; OnIs("a join code leads back to the address, however it's typed", all, JoinCode("192.168.1.20")); }
        { string jc = JoinCode("192.168.1.20"); OnIs("one taken down wrong is caught", IsCode((jc[0] == '7' ? '8' : '7') + jc[1..], out var led) && led == null); OnIs("and he's told, without trying it", !LinkJoin((jc[0] == '7' ? '8' : '7') + jc[1..]) && link == null && linkSaid != "", linkSaid); OnIs("an address isn't taken for a code", !IsCode("10.0.0.7", out _) && !IsCode("mypc:24680", out _) && JoinCode("mypc") == null); }

        OnIs("an address nobody could get to from outside is known for one", OutThere("81.2.69.142") && OutThere("172.32.0.1") && OutThere("100.128.0.1") && !OutThere("192.168.1.1") && !OutThere("10.1.2.3") && !OutThere("172.20.0.1") && !OutThere("100.64.0.9") && !OutThere("") && !OutThere("fe80::1"));

        // ---- all of it from a controller
        {
            void Tap(JoyButton b) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventJoypadButton { Device = 3, ButtonIndex = b, Pressed = on }); } int tier0 = tier; paused = true; linkAt = ""; yield return 3; Tap(JoyButton.A); yield return 3; OnIs("the bottom button asks where they are", linkTyping && byPad);
            Tap(JoyButton.A); yield return 3; Tap(JoyButton.DpadRight); yield return 3; Tap(JoyButton.A); yield return 3; Tap(JoyButton.DpadLeft); yield return 3; Tap(JoyButton.DpadLeft); yield return 3; Tap(JoyButton.A); yield return 3; Tap(JoyButton.DpadUp); yield return 3; Tap(JoyButton.A); yield return 3; OnIs("the cross goes round the letters, and off one end onto the other", linkAt == "12-z", linkAt);
            Tap(JoyButton.X); yield return 3; OnIs("the left button rubs one out", linkAt == "12-", linkAt); void Stick(float v) => Input.ParseInputEvent(new InputEventJoypadMotion { Device = 3, Axis = JoyAxis.LeftX, AxisValue = v }); int c0 = linkCol; Stick(-1); yield return 5; OnIs("the stick goes one at a time", linkCol == c0 - 1); yield return 60; OnIs("and on by itself if it's held", linkCol < c0 - 3); Stick(0); yield return 3;
            Tap(JoyButton.Back); yield return 3; Tap(JoyButton.B); yield return 3; OnIs("the right button gives up on it, and the game's still stopped", !linkTyping && paused && link == null && tier == tier0); Tap(JoyButton.Y); yield return 5; OnIs("the top button makes him the host", hosting, linkSaid); OnIs("and his router isn't asked for anything till he says", linkOut == WayIn.Off && !linkOutAsked && router == null); Tap(JoyButton.Y); yield return 5; OnIs("and stops it again", link == null); paused = false; linkAt = ""; byPad = false; pad = -1; yield return 3;
        }

        // ---- he's the host
        OnIs("he's the host", LinkHost(port) && hosting, linkSaid); if (link == null) yield break;
        farEnd = FarJoin(port); yield return 40; FarSay(1, HelloAs("0.0.1", "Auld One")); yield return 20; OnIs("somebody on another version isn't let in, and is told", mates.Count == 0 && FarCount(Word.No) == 1); farEnd.Close(); yield return 20;
        farEnd = FarJoin(port); yield return 40; FarSay(1, PlayerSays(0, FarAt(px + 60, py))); yield return 10; OnIs("nor anybody who hasn't said who he is", mates.Count == 0);
        FarSay(1, HelloAs(Mine_, "Dezzie")); yield return 20; int id = farEnd.GetUniqueId(); OnIs("the right version is", mates.Count == 1 && mates.ContainsKey(id) && FarCount(Word.Welcome) == 1); if (!mates.TryGetValue(id, out var mate)) yield break; OnIs("two of the one name are told apart", mate.Name == "Dezzie 2", mate.Name);
        FarSay(1, PlayerSays(0, FarAt(px + 60, py)), false); yield return 40; OnIs("he's stood where he says he is", mate.W != null && mate.W.B.Root.Visible && Far(mate.W.X, mate.W.Y, px + 60, py) < 5); OnIs("and is told where the host is", FarCount(Word.Player) > 5); OnIs("and who's about", FarCount(Word.Folk) > 5 && FarCount(Word.Cars) > 5, $"{FarCount(Word.Folk)}, {FarCount(Word.Cars)}"); OnIs("in bits that go in one piece", farGot.TrueForAll(b => b.Length < 1300));
        // he hurts one of the host's people
        var who = Stand(1, px + 90, py + 20, 0); FarSay(1, PlayerSays(0, FarAt(px + 60, py)), false); yield return 12; folkTag.TryGetValue(who, out int tag); var h = new Blow_ { Owner = 0, Id = tag, N = 500, Shove = 100, Way = Vector3.Right, Off = -1, Gun = true }; FarSay(1, Said(Word.Hurt, h.Write)); yield return 20; OnIs("one of the host's people is hurt when he says so", tag != 0 && who.Mood == Mood.Dead); OnIs("and the host isn't blamed", stars == 0);
        life = 100; h.Owner = 1; h.N = 20; FarSay(1, Said(Word.Hurt, h.Write)); yield return 12; OnIs("and so is the host himself", life < 95, $"{life:0}"); life = 100;
        // and into a car: his own, and then one of the host's
        var b1 = FarAt(px + 60, py, Bearing.Driving); b1.HasCar = true; b1.Kind = (byte)Array.IndexOf(linkKinds, "polo"); b1.Cx = (float)px + 200; b1.Cy = (float)py; b1.Cz = b1.Z; FarSay(1, PlayerSays(0, b1), false); yield return 12; OnIs("in a car he's in the car, and not on the road", mate.C != null && cars.Contains(mate.C) && !mate.W.B.Root.Visible && mate.C.SeatOf(0) != null); OnIs("and nobody can drive it off on him", mate.C != null && JobDriven(mate.C));
        var ours = drivers.Find(d => !d.Home && Loose(d) && Free_(d.C)); if (ours != null) { ours.C.Sim.X = px + 260; ours.C.Sim.Y = py + 60; yield return 10; carTag.TryGetValue(ours.C, out int ct); FarSay(1, Said(Word.Took, w => w.Write(ct))); yield return 15; OnIs("a car he takes is gone off the host's road", ct != 0 && ours.Home && !ours.C.Root.Visible); }
        // he isn't stopped by the host looking at his map
        { double t0 = t; paused = true; yield return 20; OnIs("the game doesn't stop for the host's map", t > t0 && deaf); paused = false; yield return 2; }
        FarSay(1, new byte[] { (byte)Word.Player, 1, 2 }); yield return 30; OnIs("nonsense, and he's put off", mates.Count == 0 && !cars.Exists(c => c.Remote != null) && !folk.Exists(w => w.Remote != null)); farEnd.Close(); farEnd = null; LinkEnd(""); yield return 20; OnIs("nobody's the host any more", link == null && !Online);

        // ---- he's the one that joins
        farGot.Clear(); farOff = false; farEnd = new ENetMultiplayerPeer(); if (farEnd.CreateServer(port, 2) != Error.Ok) { OnIs("a pretend host", false); yield break; } money = 77; OnIs("he sets about joining", LinkJoin($"127.0.0.1:{port}")); yield return 40; OnIs("and says who he is", FarCount(Word.Hello) == 1 && !joined);
        FarSay(0, Said(Word.Welcome, w => { w.Write(5); w.Write(1); w.Write("Big Jim"); })); yield return 10; OnIs("he's in", joined && mates.Count == 1); int before = FolkOut(); FarSay(0, PlayerSays(1, FarAt(px + 80, py))); yield return 10; OnIs("near the host, his own people and traffic are put by", guest && FolkOut() == 0 && CarsOut <= 1, $"{before} people before");
        void Crowd(int how) { var g = (float)feel.Ground(px + 40, py + 30); FarSay(0, Said(Word.Folk, w => { w.Write((byte)1); w.Write(900); w.Write((ushort)2); w.Write((byte)how); w.Write((float)px + 40); w.Write((float)py + 30); w.Write(g); w.Write((short)0); w.Write((byte)0); }), false); FarSay(0, Said(Word.Cars, w => { w.Write((byte)1); w.Write(901); w.Write((byte)Array.IndexOf(linkKinds, "micra")); w.Write((byte)3); w.Write((byte)200); w.Write((byte)20); w.Write((byte)20); w.Write((ushort)3); w.Write((float)px + 45); w.Write((float)py - 40); w.Write(g); w.Write((short)0); w.Write((short)0); w.Write((short)0); w.Write((sbyte)0); }), false); FarSay(0, PlayerSays(1, FarAt(px + 80, py)), false); }
        for (int i = 0; i < 10; i++) { Crowd(0); yield return 3; } farFolk.TryGetValue(900, out var man); farCars.TryGetValue(901, out var micra); OnIs("the host's are there instead", man != null && man.B.Kind == 2 && man.B.Root.Visible && micra != null && micra.Kind.Name == "micra" && micra.SeatOf(0)?.Kind == 3); if (man == null || micra == null) yield break;
        farGot.Clear(); Harm(man, 30, Vector3.Right, 60, new() { (Base(man) + Vector3.Up * 16, 1) }, -1, true); yield return 5; OnIs("hurting one of them asks the host, and does nothing itself", FarCount(Word.Hurt) == 1 && man.Rag == null); for (int i = 0; i < 4; i++) { Crowd(2); yield return 3; } OnIs("and down he goes when the host says", man.Rag != null && man.Mood == Mood.Dead); for (int i = 0; i < 4; i++) { Crowd(0); yield return 3; } OnIs("and up again", man.Rag == null && man.Mood == Mood.Calm);
        RemoteTake(micra); for (int i = 0; i < 4; i++) { Crowd(0); yield return 3; } OnIs("a car of theirs he takes is his, and the host is told", micra.Remote == null && FarCount(Word.Took) == 1 && !farCars.ContainsKey(901) && cars.Contains(micra) && drivers.Exists(d => d.C == micra));
        FarSay(0, Said(Word.Hour, w => w.Write(22f))); yield return 8; OnIs("it's the hour the host says", Math.Abs(hour - 22) < .2, $"{hour:0.0}"); life = 100; { var bl = new Blow_ { Owner = 5, Id = 5, N = 15, Shove = 20, Way = Vector3.Right, Off = -1 }; FarSay(0, Said(Word.Hurt, bl.Write)); yield return 8; OnIs("and he can be hurt", life < 95, $"{life:0}"); }
        FarSay(0, Encoding.UTF8.GetBytes("\u0005rubbish")); FarSay(0, new byte[] { (byte)Word.Folk, 200, 1 }); yield return 10; OnIs("a host talking nonsense does him no harm", joined && farFolk.Count <= 1);
        for (int i = 0; i < 6; i++) { FarSay(0, PlayerSays(1, FarAt(px + 5000, py)), false); yield return 3; } OnIs("away from the host he has his own back", !guest && farFolk.Count == 0 && farCars.Count == 0); yield return 240; OnIs("and they come out again", FolkOut() > 0, $"{FolkOut()} out");
        farEnd.Close(); farEnd = null; yield return 420; OnIs("with the host gone, so is the line, and he plays on", link == null && mates.Count == 0 && !folk.Exists(w => w.Remote != null) && !cars.Exists(c => c.Remote != null)); OnIs("and his money's his own", money == 77);
    }
}
