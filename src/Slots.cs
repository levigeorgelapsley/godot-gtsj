using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

/// Three games kept side by side, and which to play picked while the valley loads. The first is the file there always was (gtsj.json), so whatever was saved before is still there; the others are gtsj-2.json and gtsj-3.json. JobSave.cs reads and writes whichever it is.
/// Left and right and Enter, a click, or the cross and the bottom button. Delete (the top button) twice throws one out: its file is only put by, with .thrown on the end
public partial class Main
{
    const int Slots = 3; bool choosing; int slotI, slotSure = -1; double slotStick; string slotStem = "gtsj"; SlotIs[] slots;
    /// what's in one: nothing (no file, or none that can be read), or the money, the jobs done and when it was last written
    sealed record SlotIs(bool Any, int Money, int Jobs, DateTime At, double Played);
    string SlotFile(int i) => slotStem + (i == 0 ? "" : $"-{i + 1}") + ".json"; static string UserPath(string f) => ProjectSettings.GlobalizePath("user://" + f);
    SlotIs SlotRead(int i)
    {
        string at = UserPath(SlotFile(i)); var d = Whole(at); if (d == null) { at += ".old"; d = Whole(at); } if (d == null) return new(false, 0, 0, default, 0); int n = 0; foreach (var q in d.GetValueOrDefault("jobs", "").Split(',')) if (jobs.Exists(j => !j.Side && j.Id == q.Split(':')[0])) n++;
        double.TryParse(d.GetValueOrDefault("purse", "").Split(';')[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double t0); return new(true, int.TryParse(d.GetValueOrDefault("money", ""), out int m) ? m : 0, n, System.IO.File.GetLastWriteTime(at), t0);
    }
    /// asked at the start of a real game (KeepMake): nothing is read till he has picked, and the last one played is the one it starts on
    void SlotsOpen(string stem) { slotStem = stem; choosing = true; slotSure = -1; slots = new SlotIs[Slots]; for (int i = 0; i < Slots; i++) slots[i] = SlotRead(i); slotI = 0; for (int i = 1; i < Slots; i++) if (slots[i].Any && (!slots[slotI].Any || slots[i].At > slots[slotI].At)) slotI = i; }
    void SlotPick() { if (!choosing) return; choosing = false; keepFile = SlotFile(slotI); KeepRead(); if (!args.ContainsKey("slots")) Input.MouseMode = Input.MouseModeEnum.Captured; loadCard?.QueueRedraw(); }
    void SlotGo(int by) { slotSure = -1; slotI = ((slotI + by) % Slots + Slots) % Slots; }
    void SlotThrow() { if (!slots[slotI].Any) return; if (slotSure != slotI) { slotSure = slotI; return; } slotSure = -1; foreach (string x in new[] { "", ".old" }) { string f = UserPath(SlotFile(slotI)) + x; if (System.IO.File.Exists(f)) System.IO.File.Move(f, f + ".thrown", true); } slots[slotI] = SlotRead(slotI); }
    void SlotEvent(InputEvent e)
    {
        if (e is InputEventMouse m) { int at = -1; for (int i = 0; i < Slots; i++) if (SlotBox(i).HasPoint(m.Position / scale)) at = i; if (at >= 0 && at != slotI && e is InputEventMouseMotion { Relative: var r } && r.LengthSquared() > 0) SlotGo(at - slotI); if (at >= 0 && e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { if (at != slotI) SlotGo(at - slotI); SlotPick(); } return; }
        if (e is InputEventKey { Pressed: true, Echo: false } k) switch (k.PhysicalKeycode) { case Key.Left or Key.A: SlotGo(-1); break; case Key.Right or Key.D: SlotGo(1); break; case >= Key.Key1 and <= Key.Key3: SlotGo((int)(k.PhysicalKeycode - Key.Key1) - slotI); SlotPick(); break; case Key.Enter or Key.KpEnter or Key.Space or Key.E: SlotPick(); break; case Key.Delete: SlotThrow(); break; case Key.F2 or Key.F3: UpdateKey(k.PhysicalKeycode); break; case Key.Escape: if (slotSure >= 0) slotSure = -1; else GetTree().Quit(); break; }
        if (e is InputEventJoypadButton { Pressed: true } j) switch (j.ButtonIndex) { case JoyButton.DpadLeft: SlotGo(-1); break; case JoyButton.DpadRight: SlotGo(1); break; case JoyButton.A or JoyButton.Start: SlotPick(); break; case JoyButton.Y: SlotThrow(); break; case JoyButton.B: slotSure = -1; break; case JoyButton.RightStick or JoyButton.LeftStick: UpdatePad(j.ButtonIndex); break; }
    }
    // every frame of the loading card: the stick, a push at a time
    void SlotsOn() { if (!choosing) return; if (Input.MouseMode != Input.MouseModeEnum.Visible) Input.MouseMode = Input.MouseModeEnum.Visible; double x = Axis(JoyAxis.LeftX); int way = x > .55 ? 1 : x < -.55 ? -1 : 0; if (way != 0 && slotStick == 0) SlotGo(way); slotStick = way; }
    long SlotSay => !choosing ? 0 : 1000 * (1 + slotI + 4 * (slotSure + 1) + (byPad ? 20 + pad * 40 : 0) + (slots[slotI].Any ? 7000 : 0));

    // ---- how it looks: three plates along the foot of the big road sign
    float SlotMid => page.Y / 2 - 30 - Math.Max(0, 1080 - page.Y) * .22f; Rect2 SlotBox(int i) { const float w = 446, gap = 31; return new(page.X / 2 - 700 + i * (w + gap), SlotMid + 176, w, 164); }
    void SlotsDraw(Piece p)
    {
        for (int i = 0; i < Slots; i++)
        {
            var r = SlotBox(i); var s = slots[i]; bool on = i == slotI, sure = slotSure == i; var bg = sure ? Stamp.Red : on ? Colors.White : new Color("0a5532"); var ink = sure ? Colors.White : on ? Stamp.Ink : Colors.White; var dim = sure || !on ? new Color(1, 1, 1, .82f) : new Color("4d5648"); if (on) p.Plate(r.Grow(8), Stamp.Whin, 20); p.Plate(r, bg, 13, 4, on && !sure ? Stamp.Ink : Colors.White); float x = r.Position.X + 24, y = r.Position.Y;
            p.Text(Piece.Tight, (i + 1).ToString(), r.End.X - 24, y + 62, 58, on && !sure ? Stamp.Green : dim, 1); if (sure) { p.Text(Piece.Bold, "Throw it out?", x, y + 56, 36, ink); p.Text(Piece.Plain, "Every job and every euro in it.", x, y + 98, 25, dim); p.Text(Piece.Plain, "Press it again if ye're sure", x, y + 132, 25, dim); continue; }
            if (!s.Any) { p.Text(Piece.Bold, "New game", x, y + 58, 40, ink); p.Text(Piece.Plain, "Nobody's had this one yet", x, y + 104, 25, dim); continue; } int all = jobs.FindAll(j => !j.Side).Count; p.Text(Piece.Bold, "€" + s.Money.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), x, y + 58, 42, ink); p.Text(Piece.Plain, $"{s.Jobs} of {all} jobs done" + (s.Played >= 3600 ? $", {s.Played / 3600:0} hours at it" : s.Played >= 60 ? $", {s.Played / 60:0} minutes at it" : ""), x, y + 101, 25, dim); p.Text(Piece.Plain, "Last played " + s.At.ToString("d MMMM, HH:mm", System.Globalization.CultureInfo.InvariantCulture), x, y + 138, 25, dim);
        }
        float kx = page.X / 2 - 700, ky = page.Y - Edge - 62; void K(string k, string w) { kx += p.Key(k, kx, ky, 40) + 14; kx += p.Text(Piece.Plain, w, kx, ky + 9, 28, Colors.White) + 46; } if (byPad) { kx += p.Key(Piece.PadLeft, kx, ky, 40) + 16; K(Piece.PadRight, "pick a game"); K(bottom, slots[slotI].Any ? "play it" : "start it"); if (slots[slotI].Any) K(top, "throw it out"); } else { K("A  D", "pick a game"); K("Enter", slots[slotI].Any ? "play it" : "start it"); if (slots[slotI].Any) K("Delete", "throw it out"); K("Esc", "quit"); }
    }

    // ---- --slots: the picking, with files of its own. --slots=FILE.png: a picture of it
    int slN, slBad; void SlotsTest()
    {
        void Is(string s, bool ok) { GD.Print($"  {s}: {(ok ? "yes" : "NO")}"); if (!ok) slBad++; } void Press(Key k) => SlotEvent(new InputEventKey { PhysicalKeycode = k, Pressed = true }); void Pad(JoyButton b) => SlotEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = true }); void Clear() { for (int i = 0; i < Slots; i++) foreach (string x in new[] { "", ".old", ".new", ".thrown", ".old.thrown" }) System.IO.File.Delete(UserPath(SlotFile(i)) + x); }
        string pic = args["slots"]; if (slN++ == 0) { slotStem = "slots-test"; Clear(); System.IO.File.WriteAllText(UserPath(SlotFile(0)), "{\"money\":\"321\",\"jobs\":\"pension:1,taxi:4\",\"purse\":\"5400;0;\"}"); System.IO.File.WriteAllText(UserPath(SlotFile(1)), "{\"money\":\"7\",\"jobs\":\"\"}"); System.IO.File.SetLastWriteTime(UserPath(SlotFile(1)), DateTime.Now.AddHours(-3)); SlotsOpen("slots-test"); if (args.ContainsKey("aspad")) byPad = true; return; }
        if (pic != "") { if (!valley.Ready || slN < 40) return; if (args.ContainsKey("sure") && slotSure < 0) { SlotThrow(); slN = 30; return; } GetViewport().GetTexture().GetImage().SavePng(pic); Clear(); GetTree().Quit(); return; }
        if (!valley.Ready || slN < 10) return; Is("it waits till one is picked", !ready && choosing && keepFile == "" && money == 40); Is("the last one played is the one it starts on", slotI == 0); Is("and it says what's in it", slots[0] is { Any: true, Money: 321, Jobs: 1 } && slots[1] is { Any: true, Money: 7, Jobs: 0 } && !slots[2].Any);
        Press(Key.Left); Is("left goes round to the last, which is empty", slotI == 2); Pad(JoyButton.DpadRight); Pad(JoyButton.DpadRight); Is("and the cross goes along them", slotI == 1); Press(Key.Delete); Is("thrown out, it asks first", slots[1].Any && slotSure == 1); Press(Key.Right); Press(Key.Left); Press(Key.Delete); Is("and asks again if he has been away from it", slots[1].Any); Press(Key.Delete); Is("then it's gone, and put by", !slots[1].Any && System.IO.File.Exists(UserPath(SlotFile(1)) + ".thrown") && slots[0].Any); Press(Key.Delete); Is("an empty one can't be thrown out", slotSure < 0);
        Pad(JoyButton.DpadLeft); Pad(JoyButton.A); Is("the bottom button plays it, and it's all there", !choosing && money == 321 && Did("pension") && keepFile == "slots-test.json"); money = 555; KeepNow(true); Is("what he does after goes in that one and no other", SlotRead(0).Money == 555 && !SlotRead(1).Any && !SlotRead(2).Any);
        foreach (var (k, v) in keeps) v.set(blank[k]); SlotsOpen("slots-test"); SlotEvent(new InputEventMouseButton { Position = SlotBox(2).GetCenter() * scale, Pressed = true, ButtonIndex = MouseButton.Left }); Is("a click on an empty one starts from nothing", !choosing && money == 40 && !Did("pension") && keepFile == "slots-test-3.json"); money = 12; KeepNow(true); Is("and leaves the first as it was", SlotRead(0).Money == 555 && SlotRead(2).Money == 12);
        slotStem = "gtsj"; Is("the save there was before these is the first of them", SlotFile(0) == "gtsj.json" && SlotFile(1) == "gtsj-2.json"); slotStem = "slots-test"; keepFile = ""; Clear(); GD.Print(slBad == 0 ? "slots: all as it should be" : $"slots: {slBad} WRONG"); GetTree().Quit();
    }
}
