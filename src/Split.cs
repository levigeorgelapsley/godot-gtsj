using Godot;
using System;
using System.Collections.Generic;

/// Split screen: two on the one PC, side by side. It's a second copy of the game in the right half of the screen, joined to this one as anybody online would be (Online.cs), so each of them has all of it: his own money, jobs, police, map and pause, and he can go wherever he likes.
/// With the game stopped: K, or the right button of a controller, and then player 2 presses the bottom button on his. Player 1 keeps the keyboard and mouse, or the other controller.
/// If nobody else is playing online, it's only this PC that can get in. What player 2 has is kept in gtsj-player2.json, and no saved game of player 1's is touched.
/// The two copies can't be sure of counting the controllers in the same order, so player 2 presses Start once more when his half comes up, and that copy listens to that one and no other.
/// It's the whole game twice over: twice the memory, and on the card too, so both halves are drawn on Medium at the most. Test: --splittest (with --headless --fixed-fps 60)
public partial class Main
{
    const string SplitSave = "gtsj-player2.json", SplitName = "Player 2"; const int SplitTier = 1; enum Halves { Off, Asking, Loading, On }
    /// splitPad: player 2's controller, as this copy counts them. In player 1's copy it's the one that's left alone, and in player 2's the only one that's heard
    Halves halves; int splitPad = -1, splitPid = -1, splitTierWas; string splitGuid = ""; bool splitAlone, splitStood, splitDry; double splitLookT; Piece splitP; (DisplayServer.WindowMode mode, Vector2I at, Vector2I size, bool edge)? splitWas;
    /// is this player 2's copy; and is there one at all
    bool Second => args.ContainsKey("second"); bool Split => Second || halves >= Halves.Loading;
    /// player 2's never takes hold of the mouse: it's player 1's
    Input.MouseModeEnum MouseIs { set => Input.MouseMode = Second ? Input.MouseModeEnum.Visible : value; }
    /// is that controller one for this copy to listen to
    bool OurPad(int d) => Second ? d == splitPad : halves < Halves.Loading || d != splitPad;

    void SplitMake()
    {
        Input.Singleton.Set("ignore_joypad_on_unfocused_application", false); splitP = new Piece { On = SplitCard, Visible = false }; front.AddChild(splitP); splitDry = args.ContainsKey("splittest"); splitGuid = args.GetValueOrDefault("guid", "");
        Input.JoyConnectionChanged += (d, on) => { if (!Split) return; if (!on && d == splitPad) splitPad = -1; else if (on && !Second && splitPad < 0 && Input.GetJoyGuid((int)d) == splitGuid) { splitPad = (int)d; if (pad == splitPad) { pad = -1; byPad = false; } } };
            }
    /// player 2's copy, before anything's loaded: into its half, and the keys straight back to player 1. (A window that's just come up has them, and Windows only lets that one hand them on)
    void SplitSoon()
    {
        if (!Second) return; MouseIs = Input.MouseModeEnum.Visible; var f = args["second"].Split(','); if (f.Length == 4) { var n = Array.ConvertAll(f, s => int.TryParse(s, out int v) ? v : 0); HalfAt(new Rect2I(n[0], n[1], n[2], n[3])); }
        DisplayServer.WindowSetTitle("Grand Theft St Johnston: player 2"); DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.NoFocus, true); if (OS.GetName() == "Windows" && long.TryParse(args.GetValueOrDefault("back", ""), out long to) && to != 0) SetForegroundWindow(new IntPtr(to));
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    static void HalfAt(Rect2I r) { if (r.Size.X < 300 || r.Size.Y < 300) return; DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed); DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true); DisplayServer.WindowSetSize(r.Size); DisplayServer.WindowSetPosition(r.Position); }

    // ---------------------------------------------------------------- player 1's copy
    /// K, or the right button: ask who's playing, or stop it
    void SplitKey()
    {
        if (Second || link != null && !hosting) return; if (halves >= Halves.Loading) { SplitEnd("Ye have the screen to yerself"); return; } if (halves == Halves.Asking) { halves = Halves.Off; return; }
        if (Input.GetConnectedJoypads().Count == 0 && !splitDry) { linkSaid = "Player 2 needs a controller. Plug one in and try again"; Note(linkSaid); return; } halves = Halves.Asking; linkSaid = "";
    }
    /// that's player 2's controller, so away we go
    void SplitGo(int device)
    {
        halves = Halves.Off; splitAlone = false; if (link == null) { if (!LinkHost(LinkPort, true)) { Note(linkSaid); return; } splitAlone = true; }
        splitPad = device; splitGuid = Input.GetJoyGuid(device); halves = Halves.Loading; splitLookT = linkT; if (pad == device) { pad = -1; byPad = false; } splitTierWas = tier; if (tier > SplitTier) Tier(SplitTier);
        var all = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen()); int half = all.Size.X / 2; var his = new Rect2I(all.Position + new Vector2I(half, 0), new Vector2I(all.Size.X - half, all.Size.Y));
        if (!splitDry)
        {
            splitWas = (DisplayServer.WindowGetMode(), DisplayServer.WindowGetPosition(), DisplayServer.WindowGetSize(), DisplayServer.WindowGetFlag(DisplayServer.WindowFlags.Borderless)); HalfAt(new Rect2I(all.Position, new Vector2I(half, all.Size.Y)));
            var l = new List<string>(); if (!OS.HasFeature("template")) { l.Add("--path"); l.Add(ProjectSettings.GlobalizePath("res://")); } l.AddRange(new[] { "--windowed", "--position", $"{his.Position.X},{his.Position.Y}", "--resolution", $"{his.Size.X}x{his.Size.Y}", "--", $"--second={his.Position.X},{his.Position.Y},{his.Size.X},{his.Size.Y}", $"--back={DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle)}", $"--guid={splitGuid}", $"--join=127.0.0.1:{linkPort}", $"--name={SplitName}", $"--save={SplitSave}", $"--q={(tier == 0 ? "low" : "medium")}" });
            splitPid = OS.CreateInstance(l.ToArray()); if (splitPid <= 0) { splitPid = -1; SplitEnd("Couldn't start player 2's half"); return; }
        }
        paused = false; MouseIs = Input.MouseModeEnum.Captured; Note("Player 2's half is on its way. Give it a minute");
    }
    /// back to the one. (Player 2's copy shuts itself, and saves, when the line goes. One that's still loading has nothing to save, and would only come looking for us after)
    void SplitEnd(string why)
    {
        if (halves == Halves.Off) return; var was = halves; halves = Halves.Off; if (was == Halves.Asking) return; splitPad = -1; if (was == Halves.Loading && splitPid > 0 && OS.IsProcessRunning(splitPid)) OS.Kill(splitPid); splitPid = -1;
        if (splitAlone && link != null) LinkEnd(""); else if (link != null) foreach (var m in new List<Mate>(mates.Values)) if (m.Name == SplitName) PutOff(m.Id, null); splitAlone = false; if (tier == SplitTier || tier < splitTierWas) Tier(splitTierWas);
        if (splitWas is { } w) { splitWas = null; DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, w.edge); if (w.mode is DisplayServer.WindowMode.Windowed or DisplayServer.WindowMode.Minimized) { DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed); DisplayServer.WindowSetSize(w.size); DisplayServer.WindowSetPosition(w.at); } else DisplayServer.WindowSetMode(w.mode); } if (!string.IsNullOrEmpty(why)) Note(why);
    }
    /// every frame, in either copy (LinkOn)
    void SplitOn()
    {
        if (Second) { if (linkAsked && link == null && !splitDry) { GetTree().Quit(); return; } splitP.Visible = splitPad < 0; if (splitP.Visible) { splitP.Position = new(page.X / 2 - 480, page.Y / 2 - 60); splitP.Say(1); } SplitStand(); return; }
        if (halves == Halves.Asking && (!paused || jobBook || link != null && !hosting)) halves = Halves.Off; if (halves < Halves.Loading) return;
        if (halves == Halves.Loading) foreach (var m in mates.Values) if (m.Name == SplitName) { halves = Halves.On; Note("Player 2 is in"); if (!splitDry) DisplayServer.WindowMoveToForeground(); break; }
        if (splitPid > 0 && linkT - splitLookT > .5) { splitLookT = linkT; if (!OS.IsProcessRunning(splitPid)) { splitPid = -1; SplitEnd("Player 2 is away"); } }
    }

    // ---------------------------------------------------------------- player 2's copy
    /// Start pressed on some controller, before he has one: that's him. (Heard in _Input, for till then none is listened to)
    bool SplitClaim(InputEvent e)
    {
        if (!Second || splitPad >= 0 || !ready || e is not InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Start }) return false; if (splitGuid != "" && Input.GetJoyGuid(e.Device) != splitGuid) return false; splitPad = e.Device; At("tick", px, py, .5f, 1.3f); return true;
    }
    /// he starts beside player 1, with his own car at the kerb by him, and not wherever the game starts
    void SplitStand()
    {
        if (splitStood || !joined || !mates.TryGetValue(1, out var m) || !m.Seen) return; splitStood = true; if (car != null || inRoom != null || liftT >= 0) return;
        StandBy(m.At.X, m.At.Y); double nx = px + Math.Cos(pface) * 40, ny = py + Math.Sin(pface) * 40; if (!feel.Inside(nx, ny, 8)) { px = nx; py = ny; } var k = KerbCar(px, py, 60); SetCar(mine, k.x, k.y, k.a); cinit = false; veilT = 1;
    }
    void SplitCard(Piece p)
    {
        const float w = 960, h = 120; p.Plate(new Rect2(4, 5, w, h), new Color(0, 0, 0, .3f), 11); p.Plate(new Rect2(0, 0, w, h), Stamp.Paper, 11, 3, Stamp.Ink); p.Text(Piece.Bold, "PLAYER 2", w / 2, 50, 34, Stamp.Red, .5f); p.Text(Piece.Bold, "Press Start (Options, or Plus) on yer controller", w / 2, 94, 28, Stamp.Ink, .5f);
    }
}
