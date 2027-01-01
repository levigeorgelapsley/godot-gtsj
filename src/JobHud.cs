using Godot;
using System;
using System.Collections.Generic;

/// What the jobs show: what's to be done (a green road sign, top left), the clock and the count under it, who's saying what (at the foot), money, a job begun or done, what went wrong, the marks on the maps and the lights in the street, and the list of what he has done (J, or the left button, with the game stopped).
/// Each is drawn again only when what it says has changed, as in Hud.cs
public partial class Main
{
    Piece goalP, talkP, purseP, titleP, failCard, bookP, bookHint; readonly List<(string who, string words, double secs)> talk = new(); double talkT, titleT = -99, wordsT, shownMoney = -1; (string big, string small, bool good)? title; string words = "", wordsKm = "", bidNow = ""; List<string> wordsL = new(), talkL = new(); bool jobBook; int sure; double sureT; bool talkUp = false; readonly List<(double x, double y, int kind, bool always, string name)> jobMarks = new();
    void JobHudMake()
    {
        JobPieces(); front.MoveChild(loadCard, -1); starRow.Position = new(0, 62);
        JobMarksMake();
    }
    void JobPieces()
    {
        Piece P(Action<Piece> on, Control at) { var p = new Piece { On = on, Visible = false }; at.AddChild(p); return p; } goalP = P(GoalSign, face); purseP = P(Purse, face); talkP = P(TalkPlate, face); titleP = P(TitleSign, face); failCard = P(FailCard, front); bookHint = P(p => { float w = p.Key(byPad ? left : "J", 0, 0, 40); p.Text(Piece.Bold, "What ye've done so far", w + 14, 9, 26, Stamp.Cream); }, front); bookP = P(Book, front);
    }
    void JobMarksMake()
    {
        var sh = world.Sh("marker"); lampM = new ShaderMaterial { Shader = sh, RenderPriority = 3 }; var post = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 28, Rings = 1, CapTop = false, CapBottom = false }; var arrow = new CylinderMesh { TopRadius = 4.6f, BottomRadius = 0, Height = 8.5f, RadialSegments = 4, Rings = 1 };
        MeshInstance3D M(Mesh m) { var o = new MeshInstance3D { Mesh = m, MaterialOverride = lampM, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; root.AddChild(o); return o; } for (int i = 0; i < 8; i++) posts.Add((M(post), M(post))); for (int i = 0; i < 12; i++) arrows.Add(M(arrow)); GC.KeepAlive(post); GC.KeepAlive(arrow);
    }

    // ---------------------------------------------------------------- what's said
    /// somebody says something: their name and the words, one after another at the foot of the screen
    void Speak(string who, string words) { if (string.IsNullOrEmpty(words) || talk.Count > 14) return; talk.Add((who, words, Math.Max(2.4, 1.1 + words.Length * .058))); if (talk.Count == 1) { talkT = 0; talkP?.QueueRedraw(); } }
    void Speaks((string who, string words)[] l) { if (l != null) foreach (var (who, w) in l) Speak(Called2(who), w); } string Called2(string who) => People_.TryGetValue(who, out var q) ? q.name : who;
    /// on to the next thing said. False if nobody was saying anything
    bool Hush() { if (talk.Count == 0) return false; talk.RemoveAt(0); talkT = 0; talkP.QueueRedraw(); At("tick", Him().x, Him().y, .5f, 1.6f); return true; }
    void Title(string big, string small, bool good) { title = (big, small, good); titleT = ui; titleP?.QueueRedraw(); }
    static List<string> Wrap(Font f, string s, int size, float wide) { var o = new List<string>(); string l = ""; foreach (var w in s.Split(' ')) { string n = l == "" ? w : l + " " + w; if (l != "" && Piece.Wide(f, n, size) > wide) { o.Add(l); l = w; } else l = n; } if (l != "") o.Add(l); return o; }

    // ---------------------------------------------------------------- drawing
    const float GW = 470; static string Clock(double s) => $"{(int)Math.Ceiling(s) / 60}:{(int)Math.Ceiling(s) % 60:00}";
    void GoalSign(Piece p)
    {
        if (run is not { } r) return; float h = 66 + wordsL.Count * 35, km = wordsKm == "" ? 0 : Piece.Wide(Piece.Bold, wordsKm, 26) + 22; var b = new Rect2(0, 0, GW, h); p.Plate(new Rect2(5, 7, GW, h), new Color(0, 0, 0, .35f), 13); p.Plate(b, Stamp.Green, 13); p.Plate(b.Grow(-5), Stamp.Green, 9, 3, Colors.White); p.Text(Piece.Bold, r.J.Name, 22, 37, 21, Stamp.Whin); if (km > 0) p.Text(Piece.Bold, wordsKm, GW - 22, 38, 26, Colors.White, 1); float y = 72; foreach (var l in wordsL) { p.Text(Piece.Bold, l, 22, y, 29, Colors.White); y += 35; }
        y = h + 8; if (r.Clock > 0 || r.Count != "") { string c = r.Clock > 0 ? Clock(r.Clock) : ""; float x = 0; if (c != "") { bool hot = r.Clock < 15; p.Plate(new Rect2(x, y, 122, 50), hot ? Stamp.Red : Stamp.Whin, 8, 3, Stamp.Ink); p.Text(Piece.Bold, c, x + 61, y + 37, 35, hot ? Colors.White : Stamp.Ink, .5f); x += 130; } if (r.Count != "") { float w = Piece.Wide(Piece.Bold, r.Count, 26) + 34; p.Plate(new Rect2(x, y, w, 50), Colors.White, 8, 3, Stamp.Ink); p.Text(Piece.Bold, r.Count, x + w / 2, y + 34, 26, Stamp.Ink, .5f); } y += 58; }
        if (r.Bar >= 0) { p.Plate(new Rect2(0, y, 300, 46), Stamp.Ink, 8); p.Text(Piece.Bold, r.BarName, 12, y + 20, 17, Stamp.Cream); p.Plate(new Rect2(12, y + 27, 276, 11), new Color(1, 1, 1, .2f), 3); float w = 276 * (float)Math.Clamp(r.Bar, 0, 1); if (w > 6) p.Plate(new Rect2(12, y + 27, w, 11), r.BarGood ? r.Bar < .3 && r.Now?.Kind != Do.Stay ? Stamp.Red : Stamp.Leaf : r.Bar > .66 || r.Now?.Kind != Do.Tail ? Stamp.Red : Stamp.Whin, 3); y += 54; }
        if (bidNow != "") { float w = Piece.Wide(Piece.Bold, bidNow, 25) + 36; p.Plate(new Rect2(0, y, w, 44), Stamp.Whin, 8, 3, Stamp.Ink); p.Text(Piece.Bold, bidNow, 18, y + 31, 25, Stamp.Ink); }
    }
    void TalkPlate(Piece p)
    {
        if (talk.Count == 0) return; var (who, _, _) = talk[0]; const float w = 960; float h = 30 + talkL.Count * 37, y = -h; p.Plate(new Rect2(-w / 2 + 4, y + 6, w, h), new Color(0, 0, 0, .3f), 10); p.Plate(new Rect2(-w / 2, y, w, h), new Color(Stamp.Ink, .9f), 10); float at = y + 43; foreach (var l in talkL) { p.Text(Piece.Plain, l, 0, at, 30, Stamp.Cream, .5f); at += 37; }
        float n = Piece.Wide(Piece.Bold, who, 23) + 32; p.Plate(new Rect2(-w / 2 + 18, y - 26, n, 38), Stamp.Whin, 7, 3, Stamp.Ink); p.Text(Piece.Bold, who, -w / 2 + 34, y + 1, 23, Stamp.Ink); string k = byPad ? "L stick in" : "Enter"; float kw = Math.Max(28, Piece.Wide(Piece.Bold, k, 16) + 15); p.Key(k, w / 2 - kw - 10, y - 6, 28);
    }
    void Purse(Piece p) { string s = "€" + ((int)Math.Round(shownMoney)).ToString("N0", System.Globalization.CultureInfo.InvariantCulture); float w = Piece.Wide(Piece.Bold, s, 38) + 34; p.Plate(new Rect2(-w + 3, 4, w, 52), new Color(0, 0, 0, .3f), 9); p.Plate(new Rect2(-w, 0, w, 52), Stamp.Ink, 9, 2, Stamp.Cream); p.Text(Piece.Bold, s, -17, 39, 38, money < 0 ? Stamp.Red : new Color("8fe08a"), 1); if (t - moneyT < 3.5 && moneyLast != 0) p.Text(Piece.Bold, (moneyLast > 0 ? "+€" : "-€") + Math.Abs(moneyLast), -w - 14, 38, 30, moneyLast > 0 ? new Color("8fe08a") : new Color("ff8a72"), 1, 8); }
    void TitleSign(Piece p)
    {
        if (title is not { } q) return; int z = q.good ? 92 : 74; while (z > 40 && Piece.Wide(Piece.Tight, q.big, z) > page.X * .7f) z -= 6; float w = Math.Max(Piece.Wide(Piece.Tight, q.big, z), Piece.Wide(Piece.Bold, q.small, 27)) + 90, h = z + (q.small == "" ? 46 : 84); var bg = q.good ? Stamp.Green : Stamp.Whin; var fg = q.good ? Colors.White : Stamp.Ink; p.Plate(new Rect2(-w / 2 + 6, 8, w, h), new Color(0, 0, 0, .35f), 16); p.Plate(new Rect2(-w / 2, 0, w, h), bg, 16, 3, Stamp.Ink); p.Plate(new Rect2(-w / 2 + 8, 8, w - 16, h - 16), bg, 10, 4, fg); p.Text(Piece.Tight, q.big, 0, z * .82f + 24, z, fg, .5f); if (q.small != "") p.Text(Piece.Bold, q.small, 0, h - 30, 27, q.good ? Stamp.Whin : Stamp.Ink, .5f);
    }
    void FailCard(Piece p)
    {
        if (again == null) return; var l = Wrap(Piece.Bold, failWhy, 30, 620); float w = 720, h = 128 + l.Count * 38; p.Plate(new Rect2(-w / 2 + 5, 7, w, h), new Color(0, 0, 0, .35f), 14); p.Plate(new Rect2(-w / 2, 0, w, h), Colors.White, 14, 9, Stamp.Red); p.Text(Piece.Bold, again.Value.j.Name, 0, 44, 22, new Color("6a6452"), .5f); float y = 84; foreach (var s in l) { p.Text(Piece.Bold, s, 0, y, 30, Stamp.Ink, .5f); y += 38; } string a = byPad ? car != null ? "L stick in" : Piece.PadRight : "E"; y = h - 34; float x = -w / 2 + 60; x += p.Key(a, x, y, 38) + 12; x += p.Text(Piece.Bold, "Try it again", x, y + 9, 25, Stamp.Ink) + 70; x += p.Key(byPad ? view : "Backspace", x, y, 38) + 12; p.Text(Piece.Bold, "Leave it", x, y + 9, 25, Stamp.Ink);
    }
    // what he has done so far, with the game stopped
    void Book(Piece p)
    {
        float W = 1180, H = 860, x = page.X / 2 - W / 2, y = page.Y / 2 - H / 2; p.DrawRect(new Rect2(-4, -4, page.X + 8, page.Y + 8), new Color(0, 0, 0, .55f)); p.Plate(new Rect2(x + 6, y + 8, W, H), new Color(0, 0, 0, .4f), 14); p.Plate(new Rect2(x, y, W, H), Stamp.Paper, 14, 4, Stamp.Ink); p.Plate(new Rect2(x, y, W, 74), Stamp.Ink, 14); p.DrawRect(new Rect2(x, y + 50, W, 26), Stamp.Ink); p.Text(Piece.Bold, "WHAT YE'VE DONE SO FAR", x + 30, y + 51, 38, Stamp.Whin); int n = 0, all = 0; foreach (var j in jobs) if (!j.Side) { all++; if (Did(j.Id)) n++; } p.Text(Piece.Bold, $"{n} of {all}", x + W - 30, y + 51, 34, Stamp.Cream, 1);
        float a = y + 118, row = Math.Min(40, 604f / Math.Max(1, all)); foreach (var j in jobs) { if (j.Side) continue; bool d = Did(j.Id), o = OpenJob(j); p.Text(Piece.Bold, d ? j.Name : o ? j.Name : "? ? ?", x + 78, a, row < 36 ? 25 : 27, d ? Stamp.Ink : o ? Stamp.Green : new Color("a89f80")); if (d) { p.DrawLine(new(x + 34, a - 10), new(x + 43, a - 1), Stamp.Green, 6, true); p.DrawLine(new(x + 43, a - 1), new(x + 60, a - 22), Stamp.Green, 6, true); } p.Text(Piece.Plain, d ? Called(j.Who) + (j.Pay > 0 ? $", €{j.Pay}" : "") : o ? $"{Called(j.Who)} wants a word" : "", x + 560, a, row < 36 ? 23 : 25, d ? new Color("5b5340") : Stamp.Green); a += row; }
        a += 14; p.DrawRect(new Rect2(x + 30, a - 26, W - 60, 2), new Color(Stamp.Ink, .4f)); float sx = x + 34; foreach (var j in jobs) if (j.Side) { int k = done.GetValueOrDefault(j.Id); sx += p.Text(Piece.Bold, $"{j.Name}: {(k == 0 ? OpenJob(j) ? "not yet" : "?" : k == 1 ? "once" : k + " times")}", sx, a + 12, 22, new Color("4b4332")) + 46; }
        float f = y + H - 40; sx = x + 30; if (sure == 0) { sx += p.Key(byPad ? left : "J", sx, f, 42) + 12; sx += p.Text(Piece.Bold, "Back", sx, f + 10, 26, Stamp.Ink) + 60; sx += p.Key(byPad ? top : "Delete", sx, f, 42) + 12; p.Text(Piece.Bold, "Start the whole thing over", sx, f + 10, 26, Stamp.Red); }
        else { p.Plate(new Rect2(x + 12, f - 60, W - 24, 90), Stamp.Red, 10); p.Text(Piece.Bold, sure == 1 ? "Start over? Every job, every euro, everything ye have: GONE." : "Are ye SURE sure? There's no gettin' it back.", x + 30, f - 24, 27, Colors.White); sx += p.Key(byPad ? top : "Delete", sx, f + 6, 38) + 12; sx += p.Text(Piece.Bold, sure == 1 ? "Aye, start over" : "I said AYE", sx, f + 15, 25, Colors.White) + 50; sx += p.Key(byPad ? left : "J", sx, f + 6, 38) + 12; p.Text(Piece.Bold, "God, no", sx, f + 15, 25, Colors.White); }
    }
    /// the keys with the game stopped. True: it was for the list
    bool BookKey(Key k) { if (k == Key.J) { if (sure > 0) sure = 0; else jobBook = !jobBook; bookP.QueueRedraw(); return true; } if (!jobBook) return false; if (k == Key.Delete) { if (++sure == 3) { sure = 0; jobBook = false; StartOver(); } bookP.QueueRedraw(); return true; } if (k == Key.Escape) { sure = 0; jobBook = false; return true; } return false; }
    bool BookPad(JoyButton b) { if (b == JoyButton.X) return BookKey(Key.J); if (jobBook && b == JoyButton.Y) return BookKey(Key.Delete); if (jobBook && b is JoyButton.B or JoyButton.Back) { if (!jobBook) return false; return BookKey(Key.Escape); } return false; }

    // ---------------------------------------------------------------- every frame, whether the game's stopped or not (Hud.cs calls it before it shows its own)
    bool talkWas; string talkFor; void JobsShow(double dt)
    {
        bool on = hud.Visible, live = !paused && !bigOpen && !menuOpen; if (!paused) { jobBook = false; sure = 0; } bookP.Visible = on && !noKeys && paused && !bigOpen && jobBook; bookHint.Visible = on && !noKeys && paused && !bigOpen && !jobBook && !jobsOff; if (bookP.Visible) bookP.Say(done.Count * 100 + sure * 10 + (byPad ? 1 : 0) + (long)page.X * 100000); if (bookHint.Visible) { bookHint.Position = new(page.X / 2 - 705, page.Y - 92); bookHint.Say(byPad ? 1 + pad : 0); }
        failCard.Visible = on && !noKeys && live && again != null && meRag == null && liftT < 0; if (failCard.Visible) { failCard.Position = new(page.X / 2, page.Y * .5f + (ui - bannerAt < 4.5 ? 170 : -240)); failCard.Say((byPad ? 1 : 0) + (car != null ? 2 : 0)); }
        // money: counts up to what it is
        if (shownMoney < 0) shownMoney = money; else if (live || menuOpen) { shownMoney += (money - shownMoney) * Math.Min(1, dt * 6); if (Math.Abs(shownMoney - money) < .6) shownMoney = money; } purseP.Visible = on; purseP.Position = new(page.X - Edge, Edge - 14); purseP.Say((long)Math.Round(shownMoney) * 4 + (t - moneyT < 3.5 ? 1 + (moneyLast > 0 ? 1 : 0) : 0));
        // the talk goes on while the display can be seen
        if (!noKeys && talk.Count > 0 && (live || pal != null && !paused) && quietK > .5) { talkT += dt; if (talkT > talk[0].secs) { talk.RemoveAt(0); talkT = 0; talkP.QueueRedraw(); } } talkP.Visible = talk.Count > 0; if (talk.Count > 0) { if (talkFor != talk[0].words) { talkFor = talk[0].words; talkL = Wrap(Piece.Plain, talk[0].words, 30, 880); talkP.QueueRedraw(); } talkP.Position = new(page.X / 2 + (car != null ? 46 : 0), page.Y - 34); talkP.Say(byPad ? 1 : 0); }
        float lift = talk.Count > 0 ? 30 + talkL.Count * 37 + 34 : 0; if (lift > 0 || talkWas) { caption.Position = new(page.X / 2, page.Y - 64 - lift); prompt.Position = new(page.X / 2, page.Y - 138 - (lift > 0 ? lift : 0)); talkWas = lift > 0; }
        double age = ui - titleT; float k = Swell(age, title is { good: true } ? 5.5 : 3.8); titleP.Visible = k > 0 && title != null; if (titleP.Visible) { titleP.Say((long)(titleT * 1000)); titleP.Modulate = new Color(1, 1, 1, k); titleP.Position = new(page.X / 2 + (run != null && keyCard.Visible ? 200 : 0), page.Y * .19f - 40 * (1 - k)); }
        goalP.Visible = run != null; if (run is not { } r) return; bool aside = keyCard.Visible; goalP.Position = new(aside ? Edge + 414 : Edge, Edge - 10); if ((wordsT -= dt) > 0) return; wordsT = .1; var s = r.Now; if (s == null) return;
        string w = s.Words != null ? s.Words() : s.Text, km = ""; if (goal is { } g) { var h = Him(); double d = Far(g.x, g.y, h.x, h.y); if (d > 300) { if (goalPin && wayP != null && wayDone >= 0) d = Math.Max(d, wayRun[^1] - wayDone); km = d > 7500 ? $"{d / 7500:0.0} km" : $"{Math.Round(d / 75) * 10:0} m"; } } if (w != words || wordsL.Count == 0) { words = w; wordsL = Wrap(Piece.Bold, w, 29, GW - 44); goalP.QueueRedraw(); } if (km != wordsKm || bid != bidNow) { wordsKm = km; bidNow = bid; goalP.QueueRedraw(); } goalP.Say(HashCode.Combine((int)Math.Ceiling(r.Clock), r.Count, r.Bar < 0 ? -1 : (int)(r.Bar * 270), r.BarName, r.J.Id));
    }

    // ---------------------------------------------------------------- the way there. His own pin is put by while a job's on, and put back after it; if he puts one in himself meanwhile, that one goes first
    bool goalPin; double pinX, pinY, pinT; (double x, double y)? heldPin;
    void HoldPin() { heldPin = wayOn && !goalPin ? (wayX, wayY) : null; if (wayOn) Unmark(); goalPin = false; }
    void FreePin() { if (goalPin && wayOn && wayX == pinX && wayY == pinY) Unmark(); goalPin = false; if (!wayOn && heldPin is { } h) Mark(h.x, h.y); heldPin = null; }
    void PinOn(double dt)
    {
        pinT += dt; if (goalPin && (!wayOn || wayX != pinX || wayY != pinY)) { goalPin = false; if (wayOn) heldPin = null; } if (run == null || wayOn && !goalPin) return; var h = Him(); if (goal is not { } g || run.Now?.Kind is Do.Stop or Do.Catch or Do.Beat || Far(g.x, g.y, h.x, h.y) < 450) { if (goalPin) { Unmark(); goalPin = false; } return; }
        if (!goalPin || Far(pinX, pinY, g.x, g.y) > 900 && pinT > 4) { Mark(g.x, g.y); goalPin = true; pinX = g.x; pinY = g.y; pinT = 0; }
    }

    // ---------------------------------------------------------------- marks: on the maps, and lights in the street
    ShaderMaterial lampM; readonly List<(MeshInstance3D ring, MeshInstance3D post)> posts = new(); readonly List<MeshInstance3D> arrows = new(); int postN, arrowN; static readonly StringName kTint = "tint";
    static readonly Color[] MarkInk = { new(1f, .70f, .06f, 1), new(.25f, .75f, 1f, 1), new(1f, .85f, .1f, 1), new(1f, .16f, .08f, 2), new(1f, .72f, .05f, 2), new(.3f, .9f, .35f, 2) };
    static readonly string[] MarkPics = { "job", "side", "goal", "foe", "target", "mate" };
    void Post(double x, double y, double r, int ink, bool head = false) { if (postN >= posts.Count) return; var (a, b) = posts[postN++]; double g = feel.Ground(x, y), far = Far(x, y, cam.GlobalPosition.X * U, cam.GlobalPosition.Z * U), k = Math.Max(1, far / 2200); void Set(MeshInstance3D m, double rr, double low, double high) { m.Transform = new Transform3D(Basis.FromScale(new Vector3((float)rr, (float)(high - low), (float)rr)), new Vector3((float)x, (float)(g + (low + high) / 2), (float)y)); m.SetInstanceShaderParameter(kTint, MarkInk[ink]); m.Visible = true; } Set(a, r, -9, 11); Set(b, 5.5 * k, ink < 2 || head ? 40 : 20, 210 * Math.Min(3, k)); }
    void Arrow(double x, double y, double up, int ink, double size = 1) { if (arrowN >= arrows.Count) return; var m = arrows[arrowN++]; double k = Math.Clamp(Far(x, y, cam.GlobalPosition.X * U, cam.GlobalPosition.Z * U) / 700, 1, 5) * size; m.Transform = new Transform3D(new Basis(Vector3.Up, (float)(t * 1.6)).Scaled(Vector3.One * (float)k), new Vector3((float)x, (float)(feel.Ground(x, y) + up + 6 * k + Math.Sin(t * 3.4) * 2.5), (float)y)); m.SetInstanceShaderParameter(kTint, MarkInk[ink]); m.Visible = true; }
    double openedT; readonly List<(Walker w, bool side, string name)> openNow = new();
    void Marking()
    {
        postN = arrowN = 0; jobMarks.Clear(); TradeMarks(); if (check is { Done: false } ck && car?.Hold != null) jobMarks.Add((ck.X, ck.Y, 3, true, "CUSTOMS")); PinOn(1 / 60.0); if (run is not { } r)
        {
            if (t > openedT || openedT > t + 2) { openedT = t + .5; openNow.Clear(); foreach (var (id, w) in givers) if (Has(id) is { } j) openNow.Add((w, j.Side, j.Name)); } var h = Him(); foreach (var (w, side, name) in openNow) { if (!w.B.Root.Visible || w.Mood == Mood.Dead) continue; bool near = Far(w.StayX, w.StayY, h.x, h.y) < (side ? 1700 : 1e9); jobMarks.Add((w.StayX, w.StayY, side ? 1 : 0, !side && near, name)); Post(w.StayX, w.StayY, 27, side ? 1 : 0); }
        }
        else
        {
            var s = r.Now; if (goal is { } g) { if (goalCar) { int ink = s.Kind == Do.Stop ? 3 : 4; Arrow(g.x, g.y, 44, ink); jobMarks.Add((g.x, g.y, ink, true, "")); } else if (s.Kind == Do.Catch) { Arrow(g.x, g.y, 38, 3); jobMarks.Add((g.x, g.y, 3, true, "")); } else if (s.Kind == Do.Fetch) { Arrow(g.x, g.y, 38, 5); Post(g.x, g.y, 27, 2, true); jobMarks.Add((g.x, g.y, 5, true, "")); } else if (s.Kind != Do.Beat) { Post(g.x, g.y, s.Kind == Do.Use ? 24 : s.Kind == Do.Race ? 120 : Math.Min(70, s.R), 2, s.Kind == Do.Use); jobMarks.Add((g.x, g.y, 2, true, "")); if (s.Kind == Do.Race && r.N + 1 < r.Gates.Length) jobMarks.Add((r.Gates[r.N + 1].x, r.Gates[r.N + 1].y, 1, false, "")); } }
            foreach (var w in r.Foes) if (w.Foe is { Out: false }) { Arrow(w.X, w.Y, w.Rag != null ? 16 : 38, 3, .6); if (w.In == null) jobMarks.Add((w.X, w.Y, 3, true, "")); }
            foreach (var (k, q) in r.Cars) if (q.Mode != Drive.Parked && q.C != car && s.Kind != Do.Stop) { int ink = k == "tail" ? 4 : 3; Arrow(q.C.Sim.X, q.C.Sim.Y, 44, ink); jobMarks.Add((q.C.Sim.X, q.C.Sim.Y, ink, true, "")); }
        }
        for (int i = postN; i < posts.Count; i++) posts[i].ring.Visible = posts[i].post.Visible = false; for (int i = arrowN; i < arrows.Count; i++) arrows[i].Visible = false; if (shotAt >= 0 && args.ContainsKey("nomarks")) { foreach (var (a, b) in posts) a.Visible = b.Visible = false; foreach (var m in arrows) m.Visible = false; }
    }
    /// the same on the big map, with their names
    void BigJobs(Piece p) { foreach (var (x, y, kind, _, name) in jobMarks) { var q = bigMap.On(x, y); if (kind == 2 && goalPin) continue; p.Pic(MarkPics[kind], q.X, q.Y, kind < 2 ? 21 : 17); if (name != "" && bigZoom > .012) { float w = Piece.Wide(Piece.Bold, name, 21) + 20; p.Plate(new Rect2(q.X + 24, q.Y - 16, w, 32), kind == 1 ? Stamp.Blue : Stamp.Ink, 7); p.Text(Piece.Bold, name, q.X + 34, q.Y + 8, 21, Stamp.Cream); } } }
}
