using Godot;
using System;
using System.Collections.Generic;

/// The list he picks from in a shop or a bar (anybody may use it: Menu). The game waits while it's up. Up and down, and Enter, E, a click or the bottom button to pick; Escape, right click or the right button to leave it.
/// And the money he has, in the corner while he's indoors or when it changes
public partial class Main
{
    string menuTitle = ""; List<(string words, int price, Action pick)> menuL; int menuI, menuFrom; Piece menuP, moneyP, robP; double menuAt, menuHold, menuStick; int moneyWas; double moneySeen = -99; const int MenuRows = 9;
    void MenuMake() { MenuPieces(); moneyWas = money; }
    void MenuPieces()
    {
        Piece At(Control on, Action<Piece> a) { var p = new Piece { On = a, Visible = false }; on.AddChild(p); return p; } menuP = At(front, MenuDraw); robP = At(face, RobDraw); playP = At(face, p => play?.Draw(p)); moneyP = At(face, p => { string s = "€" + money.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); float w = Piece.Wide(Piece.Bold, s, 34) + 34; p.Plate(new Rect2(-w, 0, w, 46), Stamp.Ink, 9, 2, Stamp.Cream); p.Text(Piece.Bold, s, -17, 35, 34, Stamp.Whin, 1); int d = moneyLast; if (t - moneyT < 3 && d != 0) p.Text(Piece.Bold, d > 0 ? "+" + d : d.ToString(), -w - 12, 34, 30, d > 0 ? Stamp.Leaf : Stamp.Red, 1, 7); });
    }
    /// a list to pick from: what each is, what it costs (0: nothing said), and what happens. It stops the game till it is shut. What it costs is only said, and he can't pick what he can't pay for: the picking does the Spend.
    /// It's shut before pick is called, so pick may put up another
    void Menu(string title, List<(string words, int price, Action pick)> list) { if (list.Count == 0) return; menuI = menuTitle == title && menuL?.Count == list.Count ? menuI : 0; menuTitle = title; menuL = list; menuFrom = 0; menuOpen = true; menuAt = ui; menuHold = .3; pvx = pvy = 0; lmb = false; At("tick", px, py, .7f, .8f); menuP?.QueueRedraw(); }
    void MenuShut() { menuOpen = false; if (menuP != null) menuP.Visible = false; At("tick", px, py, .5f, .7f); }
    void MenuGo(int by) { int n = menuL.Count; menuI = ((menuI + by) % n + n) % n; menuFrom = Math.Clamp(menuFrom, Math.Max(0, menuI - MenuRows + 1), menuI); At("tick", px, py, .4f, 1.3f); menuP.QueueRedraw(); }
    void MenuPick() { if (menuI >= menuL.Count) return; var (_, price, pick) = menuL[menuI]; if (price > money) { menuNo = ui; At("tick", px, py, .9f, .5f); menuP.QueueRedraw(); return; } MenuShut(); lmb = false; pick?.Invoke(); } double menuNo = -9;
    void MenuKey(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } b) { if (b.ButtonIndex == MouseButton.WheelUp) MenuGo(-1); if (b.ButtonIndex == MouseButton.WheelDown) MenuGo(1); if (b.ButtonIndex == MouseButton.Left && ui - menuAt > .15) MenuPick(); if (b.ButtonIndex == MouseButton.Right) MenuShut(); return; }
        if (e is InputEventKey { Pressed: true } k)
        {
            if (k.PhysicalKeycode is Key.W or Key.Up) MenuGo(-1); if (k.PhysicalKeycode is Key.S or Key.Down) MenuGo(1); if (k.Echo) return; if (k.PhysicalKeycode is Key.Enter or Key.KpEnter or Key.E or Key.Space) MenuPick(); else if (k.PhysicalKeycode is Key.Escape or Key.Backspace or Key.F or Key.Q) MenuShut(); else if (k.PhysicalKeycode is >= Key.Key1 and <= Key.Key9 && k.PhysicalKeycode - Key.Key1 < menuL.Count) { menuI = (int)(k.PhysicalKeycode - Key.Key1); MenuPick(); }
        }
        if (e is InputEventJoypadButton { Pressed: true } j) PadDown(j.ButtonIndex);
    }
    void MenuPad(JoyButton b) { if (b == JoyButton.DpadUp) MenuGo(-1); if (b == JoyButton.DpadDown) MenuGo(1); if (b is JoyButton.A or JoyButton.DpadRight) MenuPick(); if (b is JoyButton.B or JoyButton.Start or JoyButton.Back or JoyButton.DpadLeft) MenuShut(); }
    // every frame, whether it's up or not
    void MenuShow(double dt)
    {
        if (menuP == null) return; if (menuOpen && tries != null && args.ContainsKey("rooms")) RoomsTest(dt); if (menuOpen && smStep >= 20) SmuggleTest(dt); if (menuOpen && rvRun != null) RiverTest(dt); if (menuOpen && poRun != null) PoachTest(dt); if (menuOpen) { menuP.Visible = hud.Visible; double y = Axis(JoyAxis.LeftY); int way = y > .55 ? 1 : y < -.55 ? -1 : 0; if (way == 0) { menuStick = 0; menuHold = 0; } else if ((menuHold -= dt) <= 0) { MenuGo(way); menuHold = menuStick == 0 ? .36 : .13; menuStick = 1; } menuP.Position = new Vector2(Edge + 60, page.Y / 2); menuP.Say((byPad ? 1 : 0) + (ui - menuNo < .5 ? 2 : 0) + money * 8L + menuI * 1000000L); } else if (menuP.Visible) menuP.Visible = false;
        if (money != moneyWas) { moneyWas = money; moneySeen = ui; moneyP.QueueRedraw(); } moneyP.Visible = !purseP.Visible && (inRoom != null || menuOpen || ui - moneySeen < 5); moneyP.Position = new Vector2(page.X - Edge, Edge + 112); moneyP.Say(t - moneyT < 3 ? 1 : 0); robP.Visible = robT > .05 && !menuOpen; if (robP.Visible) { robP.Position = new Vector2(page.X / 2, page.Y - 250); robP.Say((long)(robT / robFor * 200)); } bool on = play != null && !menuOpen; playP.Visible = on; if (on) { playP.Position = Vector2.Zero; playP.Say(play.Seen()); } if (inRoom != null || chats.Count > 0 || chatUp) Chats(menuOpen || paused || bigOpen ? 0 : dt);
    }
    void MenuDraw(Piece p)
    {
        const float W = 660, row = 56; int n = Math.Min(MenuRows, menuL.Count); float h = 172 + n * row, y = -h / 2; p.DrawRect(new Rect2(-400, -page.Y, page.X * 2, page.Y * 2), new Color(0, 0, 0, .28f)); p.Plate(new Rect2(7, y + 10, W, h), new Color(0, 0, 0, .4f), 18); p.Plate(new Rect2(0, y, W, h), Colors.White, 18); p.Plate(new Rect2(6, y + 6, W - 12, h - 12), Stamp.Green, 13); int z = 58; while (z > 26 && Piece.Wide(Piece.Tight, menuTitle, z) > W - 60) z -= 2; p.Text(Piece.Tight, menuTitle, 30, y + 40 + z * .42f, z, Colors.White); p.DrawRect(new Rect2(30, y + 82, W - 60, 4), Stamp.Whin); y += 96;
        for (int i = 0; i < n; i++) { int k = menuFrom + i; var (words, price, _) = menuL[k]; bool on = k == menuI, can = price <= money; float at = y + i * row; if (on) { p.Plate(new Rect2(18, at + 3, W - 36, row - 6), ui - menuNo < .5 && !can ? Stamp.Red : Stamp.Whin, 9); } var c = on ? Stamp.Ink : can ? Colors.White : new Color(1, 1, 1, .5f); int s = 30; while (s > 16 && Piece.Wide(Piece.Bold, words, s) > W - 170) s--; p.Text(Piece.Bold, words, 36, at + 38, s, c); if (price != 0) p.Text(Piece.Bold, "€" + price, W - 36, at + 38, 30, on ? Stamp.Ink : can ? Stamp.Whin : new Color(1, .7f, .6f, .7f), 1); }
        if (menuFrom > 0) p.DrawColoredPolygon(new Vector2[] { new(W - 24, y + 14), new(W - 8, y + 14), new(W - 16, y + 2) }, Stamp.Whin); if (menuFrom + n < menuL.Count) p.DrawColoredPolygon(new Vector2[] { new(W - 24, y + n * row - 14), new(W - 8, y + n * row - 14), new(W - 16, y + n * row - 2) }, Stamp.Whin); y += n * row + 38; float x = 30; void K(string k, string s) { x += p.Key(k, x, y, 36) + 10; x += p.Text(Piece.Bold, s, x, y + 8, 22, Colors.White) + 26; } if (byPad) { K(bottom, "Aye"); K(right, "Never mind"); } else { K("E", "Aye"); K("Esc", "Never mind"); } p.Text(Piece.Bold, "Ye have €" + money, W - 30, y + 8, 24, ui - menuNo < .5 ? Stamp.Red : Stamp.Whin, 1);
    }
    void RobDraw(Piece p) { const float W = 380; float k = (float)Math.Clamp(robT / robFor, 0, 1); p.Plate(new Rect2(-W / 2, -48, W, 78), Stamp.Ink, 10, 2, Stamp.Cream); p.Text(Piece.Bold, "KEEP IT ON THEM: FILLIN' THE BAG", 0, -20, 21, Stamp.Cream, .5f); p.Plate(new Rect2(-W / 2 + 16, -4, W - 32, 20), new Color(1, 1, 1, .18f), 6); if (k > .03f) p.Plate(new Rect2(-W / 2 + 16, -4, (W - 32) * k, 20), Stamp.Whin, 6); }
}
public partial class Main { static readonly string[] PlacePic = Array.ConvertAll(Stamp.Kinds, k => "at_" + k); }
