using Godot;
using System;
using System.Collections.Generic;

/// What he has with him, picking it, firing it, loading it, and how he holds it. Armoury.cs has the numbers and the shapes, Burn.cs what happens where it lands, GunWheel.cs what the display shows, Lying.cs what's lying about to be picked up
/// Q or RB: the next one; held, the wheel. The mouse wheel goes round them, 1 to 9 pick a sort, R or the right button loads. In a car: the mouse or right stick looks round, left click or RB fires out the window
public partial class Main
{
    readonly bool[] has = new bool[Gid.All]; readonly int[] loaded = new int[Gid.All], spare = new int[Gid.All]; int weapon;
    /// what's in the one in his hands
    int shells { get => loaded[weapon]; set { if (weapon != 0) loaded[weapon] = value; } }
    Tool Now => arms[weapon]; bool Ranged => Now.Grip is Grip.Long or Grip.Short or Grip.Throw;
    double hot, clickT, throwT = -1, hitT = -9, rackT = -9, scopeK, zoom = 9, sightK, letT = -9; bool aimWas, carAim, hitDead, threw, trigOn, wasOne; int shownArm = -1; Vector3 throwTo;
    /// how many he has fired, for whoever wants to know
    int fired; event Action<string> GotGun;

    // ---------------------------------------------------------------- for the shop
    /// what there is to buy: id, name, price, and what a fill of cartridges costs and holds
    IEnumerable<(string id, string name, int price, int fillPrice, int fill)> GunList() { foreach (int i in RoundThem) if (i != Gid.Fists) { var a = arms[i]; yield return (a.Id, a.Name, a.Price, a.FillPrice, a.Fill); } }
    int GunNo(string id) => Array.FindIndex(arms, a => a.Id == id);
    /// a gun in his hands, that would put the fear in somebody (not a hurl, nor a bottle)
    bool GunOut => arms[weapon].Grip is Grip.Long or Grip.Short;
    bool HasGun(string id) { int i = GunNo(id); return i >= 0 && has[i]; }
    /// has he room for no more rounds for it?
    bool GunFull(string id) { int i = GunNo(id); return i >= 0 && has[i] && spare[i] >= arms[i].Most; }
    /// gives him it, with so many rounds (or more rounds for one he has). rounds under 0: as many as come with it
    void GiveGun(string id, int rounds)
    {
        int i = GunNo(id); if (i <= 0) return; var a = arms[i]; bool had = has[i]; has[i] = true; if (rounds < 0) rounds = a.With; if (!had && a.Clip > 0) { int n = Math.Min(a.Clip, rounds); loaded[i] = n; rounds -= n; } if (a.Clip > 0) spare[i] = Math.Min(a.Most, spare[i] + rounds); if (loaded[i] == 0 && spare[i] > 0 && a.Grip == Grip.Throw) { loaded[i]++; spare[i]--; } if (!had) GotGun?.Invoke(id);
    }

    void GunsMake()
    {
        has[0] = has[Gid.Shotgun] = true; loaded[Gid.Shotgun] = 2; spare[Gid.Shotgun] = 22;
        keeps["guns"] = (() => { var l = new List<string> { arms[weapon].Id }; for (int i = 1; i < Gid.All; i++) if (has[i]) l.Add($"{arms[i].Id}:{loaded[i]}:{spare[i]}"); return string.Join(" ", l); }, s => { var l = s.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (l.Length == 0) return; for (int i = 1; i < Gid.All; i++) { has[i] = false; loaded[i] = spare[i] = 0; } for (int k = 1; k < l.Length; k++) { var q = l[k].Split(':'); int i = GunNo(q[0]); if (i < 1 || q.Length < 3) continue; has[i] = true; loaded[i] = Math.Clamp(int.Parse(q[1]), 0, arms[i].Clip); spare[i] = Math.Clamp(int.Parse(q[2]), 0, arms[i].Most); } int w = GunNo(l[0]); weapon = w >= 0 && has[w] ? w : 0; loadT = 0; }); LyingMake(); GunArgs();
    }
    void GunsOn(double dt) { HisGuns(dt); Posed(); Flying((float)dt); LyingOn(dt); BurnOn((float)dt); if (args.ContainsKey("guns")) GunTest(dt); }
    /// the ones he has himself
    void HisGuns(double dt) { hot = Math.Max(0, hot - dt * 1.7); if (scopeK > 0 && (car != null || meRag != null || liftT >= 0 || jack != null)) { scopeK = 0; me.Root.Visible = car == null; } if (throwT >= 0 && (car != null || meRag != null || liftT >= 0 || jack != null)) throwT = -1; if (car == null && ride == null && outK > 0) { outK = outT = 0; if (sleeve != null) sleeve.Visible = false; } Loadin(dt); }

    // ---------------------------------------------------------------- picking one
    void Take(int i) { if (!has[i] || i == weapon) return; weapon = i; loadT = 0; throwT = -1; aimK = sightK = 0; hot = 0; fireT = Math.Min(fireT, t - .25); At("tick", px, py, 1); if (Now.Grip is Grip.Long or Grip.Short) Click(700, .03, .1f); Say(Now.Name); if (shells == 0 && Now.Clip > 0) Load(); }
    void Change(int by = 1) { int n = RoundThem.Length, at = Array.IndexOf(RoundThem, weapon); for (int k = 1; k < n; k++) { int i = RoundThem[((at + by * k) % n + n) % n]; if (Fits(i)) { Take(i); return; } } }
    void PickKey(int key) { int n = RoundThem.Length, at = Array.IndexOf(RoundThem, weapon); for (int k = Now.Key == key ? 1 : 0; k < n; k++) { int i = RoundThem[(Now.Key == key ? at + k : k) % n]; if (arms[i].Key == key && Fits(i)) { if (i != weapon) Take(i); return; } } if (Now.Key != key) { foreach (var a in arms) if (a.Key == key && !has[Array.IndexOf(arms, a)]) { Say(car != null && has[Array.IndexOf(arms, a)] ? "Ye'd never work that out a car window" : $"Ye haven't got {(a.Id == "bomb" ? "any petrol bombs" : a.Name.StartsWith("The") ? "t" + a.Name[1..] : a.Name)}"); return; } } }
    bool GunsKey(Key k)
    {
        if (play != null) return false; if (meRag != null || liftT >= 0) return k == Key.Q; if (k == Key.Q) { qHeld = true; qPad = false; qFor = 0; return true; } if (k is >= Key.Key1 and <= Key.Key9) { PickKey((int)(k - Key.Key0)); return true; } if (k == Key.R) { Load(true); return true; } return false;
    }
    bool GunsPad(JoyButton b) { if (play != null || meRag != null || liftT >= 0) return false; if (b == JoyButton.RightShoulder && car == null && ride == null && boat is null or { Row: not null }) { qHeld = qPad = true; qFor = 0; return true; } if (b == JoyButton.RightShoulder) { lmb = true; return true; } if (boat != null && boatT > 0 && b is JoyButton.DpadUp or JoyButton.DpadDown) { Change(b == JoyButton.DpadUp ? 1 : -1); boatT = 2.5; return true; } if ((car ?? ride) != null && outT > 0 && b is JoyButton.DpadUp or JoyButton.DpadDown) { Change(b == JoyButton.DpadUp ? 1 : -1); outT = 2.5; return true; } if (scopeK > .5 && b is JoyButton.DpadUp or JoyButton.DpadDown) { Zoom(b == JoyButton.DpadUp); return true; } if (b == JoyButton.B && car == null) { Load(true); return true; } return false; }
    /// the mouse, before anybody else has it. True: it's been used up
    bool GunsMouse(InputEvent e)
    {
        if (e is InputEventMouseMotion m) { if (wheelOpen) { WheelMove(m.Relative); return true; } if (car != null && !first && Input.MouseMode == Input.MouseModeEnum.Captured) { LookRound(m.Relative.X * .0026, m.Relative.Y * .002); return true; } return false; }
        if (e is not InputEventMouseButton { Pressed: true } b) return false; if (b.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown)) return wheelOpen; int by = b.ButtonIndex == MouseButton.WheelUp ? -1 : 1; if (play != null || MeDown || liftT >= 0) return true; if (wheelOpen) WheelStep(by); else if (scopeK > .5) Zoom(by < 0); else Change(by); return true;
    }
    /// the scope, nearer or further: the mouse wheel, or up and down on the cross
    void Zoom(bool near) { zoom = Math.Clamp(zoom * (near ? .72 : 1.39), 4.2, 14); Click(1900, 0, .04f); }

    // ---------------------------------------------------------------- loading
    void Load(bool asked = false)
    {
        var a = Now; if (a.Clip == 0 || loadT > 0 || shells >= a.Clip) return; if (spare[weapon] <= 0) { if (asked) Say(a.Grip == Grip.Throw ? "Ye've no more bottles" : "Ye've nothin' to put in it"); return; } loadT = a.Load; if (asked) { if (a.Hinge != default) Break(true); else if (!a.Single) Click(900, 0, .12f); }
    }
    void Loadin(double dt)
    {
        if (loadT <= 0) return; if (meRag != null || liftT >= 0) { loadT = 0; return; } var a = Now; double was = loadT; loadT -= dt; bool Past(double q) => was > q && loadT <= q; if (a.Hinge != default && weapon is Gid.Shotgun or Gid.Sawn) { if (Past(1.15)) Break(false); } else if (weapon == Gid.Revolver) { if (Past(1.75)) { Click(1400, 0, .1f); for (int i = 0; i < 6; i++) Synth(Sound.Wave.Sine, Rn(3600, 4800), 3300, .05f, .05f, px, py, .1 + i * .03); Cases(6); } for (int i = 0; i < 6; i++) if (Past(1.3 - i * .16)) Click(1900, 0, .05f); } else if (!a.Single && a.Grip != Grip.Throw) { if (Past(a.Load * .72)) Click(520, 0, .14f); if (Past(a.Load * .34)) { Click(760, 0, .16f); Synth(Sound.Wave.Sine, 220, 120, .05f, .14f, px, py); } }
        if (loadT > 0) return; if (a.Single) { shells++; spare[weapon]--; Click(620, 0, .13f); Synth(Sound.Wave.Hiss, 2400, 900, .05f, .1f, px, py); if (shells < a.Clip && spare[weapon] > 0) loadT = a.Load; else if (wasOne) { wasOne = false; Rack(); } return; } int n = Math.Min(a.Clip - shells, spare[weapon]); shells += n; spare[weapon] -= n; if (weapon is Gid.Shotgun or Gid.Sawn) Break(true); else if (a.Grip != Grip.Throw) { Click(1100, 0, .16f); Click(640, .07, .18f); }
    }
    void Rack() { rackT = t; Click(520, .05, .26f); Synth(Sound.Wave.Band, 2300, 1100, .07f, .22f, px, py, .05); Click(780, .21, .3f); Synth(Sound.Wave.Band, 1700, 2600, .06f, .22f, px, py, .2); }
    void Click(float f, double wait, float g) { double x = car?.Sim.X ?? px, y = car?.Sim.Y ?? py; Synth(Sound.Wave.Square, f, f * .6f, .035f, g, x, y, wait); Synth(Sound.Wave.Band, 4200, 2600, .03f, g * .9f, x, y, wait); }
    void Cases(int n) { var at = GunAt * new Vector3(1.5f, 1.5f, .8f); var side = GunAt.Basis.Z.Normalized(); for (int i = 0; i < n; i++) Case(at, side, -Vector3.Up * .4f, Now); }
    void Case(Vector3 at, Vector3 side, Vector3 up, Tool a) => reek.Chunk(at, (side + up) * Rn(35, 70) + new Vector3(Rn(-12, 12), Rn(10, 30), Rn(-12, 12)), (a.N > 1 ? new Vector3(1.4f, .5f, .5f) : a.Grip == Grip.Long ? new Vector3(1.25f, .3f, .3f) : new Vector3(.7f, .28f, .28f)) * (SeenOn ? .38f : 1), a.N > 1 ? new Color(.42f, .03f, .02f, .2f) : new Color(.55f, .33f, .08f, .8f), 14);

    /// the noise of it going off: a crack, a thump, and a tail off the houses or the hills
    void Report(Tool a, double x, double y)
    {
        // the recording of one like it, with the made-up crack and thump (half of what they were) under it to tell them apart
        At(a.N > 1 ? "shotgun" : a.Id is "smg" ? "rattle" : a.Grip == Grip.Long ? "rifle" : "pistol", x, y, a.Nl * .9f, a.Id == "revolver" ? .86f : a.Id == "hunting" ? .8f : a.Id == "sawn" ? .92f : 1); float g = a.Nl * .5f, w = Rn(.95, 1.05); Synth(Sound.Wave.Hiss, a.Nc * w, a.Nc * .06f, .06f + a.Ns * .06f, g, x, y); Synth(Sound.Wave.Hiss, a.Nc * .29f, 120, a.Ns, g * .74f, x, y); Synth(Sound.Wave.Sine, a.Nt * w, a.Nt * .25f, a.Ns * .84f, g * .82f, x, y); if (a.Auto && t - tailT < .3) return; tailT = t; Synth(Sound.Wave.Hiss, 700, 90, inTownNow ? 1.5f : .9f, g * (inTownNow ? .15f : .07f), x, y, .12); if (a.Dmg > 100) { Synth(Sound.Wave.Hiss, 520, 60, 2.8f, .13f, x, y, .35); Synth(Sound.Wave.Hiss, 380, 50, 2.6f, .07f, x, y, .9); }
    }
    double tailT = -9;

    // ---------------------------------------------------------------- pulling the trigger
    Vector3 Look3() { if (aimAt is { } a) return a; return -cam.GlobalTransform.Basis.Z.Normalized(); }
    /// every frame: was it pulled just now, is it still held?
    void Pull(bool now, bool held) { if (deaf || !held && !now) { trigOn = false; return; } if (wheelOpen) return; if (now) { trigOn = true; Trigger(); } else if (trigOn && Now.Auto) Trigger(); }
    void Trigger()
    {
        if (car != null || meRag != null || liftT >= 0) return; var a = Now; if (a.Grip is Grip.Fists or Grip.Swing) { if (swingT > a.Rate) { swingT = 0; swung = false; swingSide ^= 1; if (a.Grip == Grip.Fists) Whoosh(px, py); else { Synth(Sound.Wave.Band, 300, 1300, .26f, .3f, px, py, .08); At("bump", px, py, .14f, 1.3f); } } return; }
        if (!Ready(a)) return; if (a.Grip == Grip.Throw) { throwT = 0; threw = false; fireT = t; return; }
        var way = Look3(); var from = cam.GlobalPosition * U; if (aimAt != null) from = new Vector3((float)px, (float)Footing(px, py) + 24, (float)py); way = Helped(from, way); float skip = Math.Max(0, new Vector3((float)px - from.X, 0, (float)py - from.Z).Dot(way)) + 4; var end = gun.Visible && shownArm == weapon ? GunAt * a.End : from + way * 14; Shoot(a, from, way, skip, end, null);
        yaw += Rn(-.012, .012) * a.Kick; double up = (a.Auto ? .017 : .021) * a.Kick * (scopeK > .5 ? .45 : 1); if (first) gaze = Math.Clamp(gaze - up * 2.2, -1.4, 1.35); else pitch = Math.Clamp(pitch - up, -.5, .9);
    }
    // is it ready to go off? If it's empty, he sets about loading it
    bool Ready(Tool a)
    {
        if (loadT > 0) { if (!a.Single || shells == 0) return false; loadT = 0; wasOne = false; } if (t - fireT < a.Rate - 1e-4 || throwT >= 0) return false; if (shells > 0) return true; if (t < clickT) return false; clickT = t + .3; Click(1500, 0, .16f); if (spare[weapon] > 0) Load(); else if (a.Clip > 0) Say(a.Grip == Grip.Throw ? "Ye've no more bottles" : "Not a round left"); return false;
    }
    /// off it goes. from, way: the line it's aimed along; end: where the end of the barrel is seen to be; not: a car to fire over
    void Shoot(Tool a, Vector3 from, Vector3 way, float skip, Vector3 end, Car not)
    {
        shells--; fireT = t; fired++; double x = end.X, y = end.Z; Report(a, x, y); if (a.Single) Rack(); wasOne = a.Single && shells == 0; if (shells == 0 && spare[weapon] > 0) loadT = a.Load + (a.Single ? .4 : .2); if (weapon == Gid.Hunting && shells > 0) { rackT = t + .3; Click(560, .4, .2f); Click(820, .68, .22f); }
        float wide = a.Spread * (a.N > 1 ? 1 : (scopeK > .5 ? 1 : aiming ? 1.1f : weapon == Gid.Hunting ? 26 : 2) * (1 + (float)hot)); if (a.Auto) hot = Math.Min(1.6, hot + .16); var got = new Dictionary<Walker, (double n, int[] zones, List<(Vector3 at, int zone)> hits, double far)>();
        for (int i = 0; i < a.N; i++)
        {
            var d = (way + new Vector3(Rn(-1, 1), Rn(-1, 1), Rn(-1, 1)) * wide).Normalized(); var h = Cast(from + d * skip, d, a.Reach, not); if (a.N > 1 ? i % 3 == 0 : !a.Auto || (fired & 1) == 0) reek.Streak(end, h.At, a.Dmg > 100 ? .5f : .3f, a.Auto ? cHot : new Color(2.6f, 1.8f, 1, .6f), a.Dmg > 100 ? .12f : .06f); if (h.Is == What.Car) { double q = Math.Clamp(1.25 - h.Far / a.Tires, .15, 1); int was = killed; HitRider(h.C, from + d * skip, d, a.Dmg * Math.Clamp(1.25 - h.Far / a.Tires, .12, 1)); CarShot(h.C, h.At, a.Car * q); hitT = t; hitDead = killed > was; } if (h.Is != What.Body) { Lands(h, d, a, i); continue; }
            if (!got.TryGetValue(h.Who, out var g)) got[h.Who] = g = (0, new int[9], new(), h.Far); double fall = Math.Clamp(1.25 - h.Far / a.Tires, .12, 1); g.n += a.Dmg * fall * (h.Zone == 0 ? 3.2 : h.Zone == 1 ? 1 : .6); g.zones[h.Zone]++; g.hits.Add((h.At, h.Zone)); got[h.Who] = g;
        }
        foreach (var (w, g) in got)
        {
            int z = 0; for (int i = 1; i < 9; i++) if (g.zones[i] > g.zones[z]) z = i; int off = a.N > 1 ? z == 0 && g.zones[0] >= 4 && g.far < 110 || z > 1 && g.zones[z] >= 3 && g.far < 150 ? z : -1 : a.Dmg > 100 ? z is 0 or 2 or 3 or 4 or 5 or 7 or 8 ? z : -1 : z == 0 && a.Dmg > 28 && g.n >= w.Life && rnd2.NextDouble() < .35 ? 0 : -1; bool was = w.Mood == Mood.Dead; Harm(w, g.n, way, a.N > 1 ? 167 : a.Dmg > 100 ? 190 : 45 + a.Dmg * 1.2f, g.hits, off, true); hitT = t; hitDead = !was && w.Mood == Mood.Dead;
        }
        Fright(x, y, a.Loud, 1); Crime(x, y, a.Crime); if (!(scopeK > .5 && not == null)) Flash(end, (from + way * 900 - end).Normalized(), a.N > 1 ? 1.35f : a.Dmg > 100 ? 1.3f : a.Grip == Grip.Long ? 1 : .8f); if (weapon is not (Gid.Shotgun or Gid.Sawn or Gid.Revolver or Gid.Hunting) && not == null && gun.Visible) Case(GunAt * new Vector3(1.4f, 1.6f, .7f), GunAt.Basis.Z.Normalized(), Vector3.Up * .7f, a);
    }
    // a thumb on a stick is a coarse thing: near enough to somebody is let count as on him
    Vector3 Helped(Vector3 from, Vector3 way)
    {
        if (aimAt != null || scopeK > .5 || (!byPad || !aimHelp) && car == null) return way; float best = car != null ? .075f : aiming ? .035f : .05f; var to = way; void Try(Vector3 at) { var d = at - from; float l = d.Length(); if (l < 25 || l > 1300) return; d /= l; float a = d.DistanceTo(way); if (a < best) { best = a; to = d; } } foreach (var w in folk) if (w.B.Root.Visible && !Charmed(w) && w.Mood != Mood.Dead) Try(Base(w) + (w.Rag?.Mid ?? Vector3.Up * 16)); if (car != null) foreach (var c in cars) if (c != car && c.Root.Visible && !Burnt(c)) Try(c.Root.Position + Vector3.Up * 12); return to;
    }

    // ---------------------------------------------------------------- bottles in the air
    class Bottle { public MeshInstance3D M; public Vector3 X, V, Axis; public float T; public bool On, His, Pal; } readonly Bottle[] bottles = new Bottle[6]; int nBottle; const float BGrav = 400;
    /// thrown from there, to land where he's looking
    void Hurl(Vector3 at, Vector3 to, Vector3 also) { var b = bottles[nBottle = (nBottle + 1) % bottles.Length]; var d = to - at; float l = d.Length(), most = 720; if (l > most) { d *= most / l; l = most; } float T = Math.Clamp(l / 380, .28f, 1.75f); b.V = d / T + Vector3.Up * (BGrav * T / 2) + also; b.X = at; b.T = 0; b.On = b.His = true; b.Pal = noKeys; b.Axis = new Vector3(b.V.Z, 0, -b.V.X).Normalized(); b.M.Visible = true; shells--; fired++; fireT = t; if (shells == 0 && spare[weapon] > 0) loadT = Now.Load; Synth(Sound.Wave.Band, 400, 1500, .22f, .22f, at.X, at.Z); Crime(at.X, at.Z, Now.Crime); }
    void Flying(float dt)
    {
        if (bottles[0] == null) for (int i = 0; i < bottles.Length; i++) { bottles[i] = new Bottle { M = new MeshInstance3D { Mesh = bottleMesh, MaterialOverride = gunMat, Visible = false } }; root.AddChild(bottles[i].M); }
        foreach (var b in bottles)
        {
            if (!b.On) continue; b.T += dt; var was = b.X; b.V.Y -= BGrav * dt; b.X += b.V * dt; var way = b.X - was; float l = way.Length(); var tr = new Transform3D(new Basis(b.Axis.LengthSquared() < .5f ? Vector3.Right : b.Axis, b.T * 9), b.X); b.M.Transform = tr; var neck = tr * new Vector3(.5f, 3.5f, 0); reek.Glow(neck, b.V * .2f, 6, .12f, cFire, 0, -20, 0, .5f); if (rnd2.NextDouble() < .5) reek.Smoke(neck, b.V * .1f, 1.5f, 7, .6f, cGrey);
            if (l < .01f) continue; way /= l; var h = Cast(was, way, l + 1.5f, b.T < .25 ? car : null); if (h.Is == What.Air && b.T < 5) continue; b.On = false; b.M.Visible = false; void Broke() { if (h.Is == What.Body && h.Who.Mood != Mood.Dead) { Harm(h.Who, 9, way, 50, new() { (h.At, h.Zone) }, -1, false); hitT = t; hitDead = false; } Splash(h.At + h.N * 2, true); } if (b.Pal && pal != null) AsHim(Broke); else Broke();
        }
    }

    // ---------------------------------------------------------------- in his hands
    // Aiming lasts as long as the button is held (Levi, 28 December 2026). sightK: the sights at his eye, and only the button does that. aimK: his arms up, which a shot from the hip does as well, for a moment
    void Hands(double dt)
    {
        bool pull = Axis(JoyAxis.TriggerRight) > .4, aim = Axis(JoyAxis.TriggerLeft) > .4 || rmb || aimAt != null; bool held = pull || Btn(JoyButton.X) || MouseHeld; Pull(pull && !trig || lmb, held || forced); trig = pull; lmb = false; var a = Now; aiming = aim && Ranged && !wheelOpen; if (aimWas && !aim) letT = t; aimWas = aim; sightK += ((aiming ? 1 : 0) - sightK) * Math.Min(1, dt * 13); double g = feel.Ground(px, py) + overUp; bool armed = weapon != 0, up = Ranged && (aiming || t - fireT < (a.Grip == Grip.Throw ? .3 : 1.1) && fireT > 0 && fireT >= letT); aimK += ((up ? 1 : 0) - aimK) * Math.Min(1, dt * 13); swingT += dt * FistK;
        dot.Visible = Ranged && !args.ContainsKey("shot"); gun.Visible = armed && (scopeK < .5 || pal != null); if (gun.Visible) Out(weapon);
        // wet shoes
        if (blood.Wet(px, py)) soles = 9; if (soles > 0 && Math.Sqrt(pvx * pvx + pvy * pvy) > 8) { stepT += Math.Sqrt(pvx * pvx + pvy * pvy) * dt; if (stepT > 15) { stepT = 0; soles--; int s = (int)soles % 2 * 2 - 1; blood.Ground(Blood.Sole, px - Math.Sin(pface) * s * 1.8, py + Math.Cos(pface) * s * 1.8, 2.5f, pface, 1, 120, cut: (float)(.5 - soles * .04)); } }
        if (!armed && (swingT > .9 || overU > 0)) return; var m = me.Take(); if (overU > 0 && !first) Clamber(m);
        if (!armed) { var low = folk.Find(w => w.Rag != null && Math.Abs(w.X - px) < 20 && Math.Abs(w.Y - py) < 20); Boxing(m, pface, swingT / .34, swingSide == 1, low != null ? 1 : 0, first ? 2.6f : 0); if (!swung && swingT > .11) { swung = true; Land(); } } else Held(m, a, new Vector3((float)px, (float)g, (float)py), dt); me.Lay(m, px, g, py);
    }
    bool trig, forced;
    /// that one, and no other, is what's seen
    void Out(int i) { if (shownArm == i) return; if (shownArm > 0) { arms[shownArm].Shown.Visible = false; if (arms[shownArm].ShownPart != null) arms[shownArm].ShownPart.Visible = false; } shownArm = i; if (i > 0) { arms[i].Shown.Visible = true; if (arms[i].ShownPart != null) arms[i].ShownPart.Visible = true; } }
    // the bit that moves
    void Works(int i)
    {
        var a = arms[i]; if (a.ShownPart == null) return; float x = 0, turn = 0; double s = t - fireT, r = t - rackT; if (i == Gid.Pistol) x = loaded[i] == 0 ? -1.1f : -1.2f * (float)Math.Exp(-s * 26); else if (i == Gid.Pump) x = r is > .04 and < .34 ? -2.6f * (float)Math.Sin(Math.PI * (r - .04) / .3) : 0; else if (i == Gid.Hunting) x = r is > .1 and < .5 ? -1.5f * (float)Math.Sin(Math.PI * (r - .1) / .4) : 0; else if (loadT > 0 && i == weapon) turn = -.62f * (float)Math.Clamp(Math.Min((a.Load + .1 - loadT) * 6, loadT * 7), 0, 1); a.ShownPart.Transform = new Transform3D(new Basis(Vector3.Back, turn), a.Hinge + new Vector3(x, 0, 0));
    }
    static Vector3 Along(Vector3 a, Vector3 b, float k) { a = a.Normalized(); b = b.Normalized(); return a.Dot(b) < -.98f ? a.Lerp(b, k).Normalized() : a.Slerp(b, k).Normalized(); }
    static float Ease(double k) { k = Math.Clamp(k, 0, 1); return (float)(k * k * (3 - 2 * k)); }
    void Held(Transform3D[] m, Tool a, Vector3 b, double dt)
    {
        var look = Look3(); var f = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); var r = new Vector3(-f.Z, 0, f.X); var up = Vector3.Up; var top = (Rag.Joint(m, Rag.ArL, Rag.SL) + Rag.Joint(m, Rag.ArR, Rag.SR)) / 2; float k = (float)aimK, kick = (float)Math.Exp(-(t - fireT) * (a.Auto ? 24 : 11)) * 1.6f * a.Kick * .62f; if (fireT < 0) kick = 0; double lo = loadT > 0 ? Math.Sin(Math.Min(1, loadT / a.Load) * Math.PI) : 0; Vector3 at, way, n, side; Vector3? left = null; var pole = -up;
        if (a.Grip == Grip.Long || weapon == Gid.Smg)
        {
            var rest = first ? (f * .9f - r * .38f + up * .10f).Normalized() : (f * .55f - r * .75f - up * .6f).Normalized(); way = rest.Lerp(look, k).Normalized(); side = way.Cross(up).Normalized(); at = top + way * ((4.6f - kick + k) * k) + f * (4.4f * (1 - k)) + side * (2.3f * k) + r * (2.6f * (1 - k)) + up * (-5.5f + 5.6f * k); if (weapon == Gid.Smg) at += way * (1.6f * k) - up * (.9f * k); if (first) at += way * (2.6f * k) + side * (1.1f * k) - up * (2.3f * k) + (f * 3.4f + r * .9f + up * 1.9f) * (1 - k); way = (way + up * (kick * .035f)).Normalized(); if (lo > 0) way = (way - up * ((float)lo * (a.Single ? .3f : .55f))).Normalized(); n = side.Cross(way).Normalized();
            // the left hand: on the wood, on the pump as it goes back, or down at whatever's being loaded
            var off = a.Off; if (weapon == Gid.Pump) off.X += Math.Clamp(PartX(), -2.6f, 0); left = at + way * off.X + n * (off.Y - .5f); if (lo > 0) left = left.Value.Lerp(at + way * (a.Single ? 1.4f : 3) - n * 2.6f - side * .6f, Ease(lo * 1.5));
        }
        else if (a.Grip == Grip.Short)
        {
            var hang = top + r * 3.9f + f * 2.1f - up * 8.4f; var rest = (f * .72f - up * .7f).Normalized(); if (first) { hang = top + r * 3.6f + f * 7.6f - up * 3.9f; rest = (f + up * .12f - r * .12f).Normalized(); } way = Along(rest, look, k); var s0 = look.Cross(up).Normalized(); var hold = top + look * ((weapon == Gid.Sawn ? 6.4f : 8) - kick * .8f) + s0 * (first ? 1.8f : 1.1f) - up * (first ? 2.6f : .3f); at = hang.Lerp(hold, k); if (lo > 0) { at = at.Lerp(top + f * 5.6f + r * 1.2f - up * 4.2f, Ease(lo * 1.3)); way = Along(way, (f + up * .35f - r * .5f).Normalized(), Ease(lo * 1.2)); } way = (way + up * (kick * .11f)).Normalized(); side = way.Cross(up).Normalized(); n = side.Cross(way).Normalized(); float j = Math.Max(Ease((k - .35) * 2), Ease(lo * 1.4)); if (j > .01f) { var hand = Rag.Joint(m, Rag.FoL, Rag.WL); left = hand.Lerp(weapon == Gid.Sawn && lo <= 0 ? at + way * 3.4f - n * .2f - side * .4f : at - way * .9f - n * .9f - side * 1f, j); }
        }
        else if (a.Grip == Grip.Throw)
        {
            float back = Ease(k), go = throwT >= 0 ? Ease(throwT / .2) : 0; if (throwT >= 0) { throwT += dt; if (!threw && throwT > .16) { threw = true; ThrowIt(b + top + f * 5 + r * 2.4f + up * 4); } if (throwT > .42) throwT = -1; } at = (top + r * 3.6f + f * 3.4f - up * 6).Lerp(top + r * 4.2f - f * 3.2f + up * 4.4f, Math.Max(back, throwT >= 0 ? 1 : 0)); way = f; if (throwT >= 0) { at = at.Lerp(top + r * 1.2f + f * 8.4f + up * 1.5f, go); } if (first && throwT < 0) at += f * (10.4f * back) - up * (5.2f * back) - r * (.6f * back) + (f * 4.2f + up * 1.9f) * (1 - back); side = r; n = (up - f * (.5f * back)).Normalized(); way = n.Cross(-side).Normalized(); way = side.Cross(-n).Normalized(); pole = r * .6f - up * .5f; arms[weapon].Shown.Visible = shells > 0 && !(throwT >= 0 && threw);
            if (shells > 0 && (k > .3f || throwT >= 0) && !threwNow && !SeenOn) { var neck = b + at + n * 3.6f + way * .5f; reek.Flame(neck, 2.6f, 4.2f, 1, .3f); if (rnd2.NextDouble() < dt * 14) reek.Smoke(neck + up * 3, up * 22, .8f, 4, .7f, cGrey); }
        }
        else
        {
            // on the shoulder till it's wanted; then back, across in front of him, and round
            double u = swingT / Math.Min(.62, a.Rate); int s = swingSide == 1 ? 1 : -1; var c = first ? (up * .62f + f * .62f + r * .22f).Normalized() : (up * .86f - f * .52f + r * .08f).Normalized(); at = top + r * 2.5f + f * 3.9f - up * 4.6f; way = c; if (u < 1.25)
            {
                var w0 = (up * .95f - f * .45f + r * (.62f * s)).Normalized(); var w1 = (f * .95f - up * .12f + r * (.35f * s)).Normalized(); var w2 = (f * .25f - r * (.95f * s) - up * .38f).Normalized(); var a0 = top + r * (1.6f * s + .6f) + f * 2.2f + up * .6f; var a1 = top + f * 7.2f + r * (.6f * s) - up * 2.4f; var a2 = top + f * 4.6f - r * (3.4f * s) - up * 4.4f;
                if (u < .28) { float q = Ease(u / .28); way = Along(c, w0, q); at = at.Lerp(a0, q); } else if (u < .5) { float q = (float)((u - .28) / .22); way = Along(w0, w1, q); at = a0.Lerp(a1, q); } else if (u < .72) { float q = (float)((u - .5) / .22); way = Along(w1, w2, q); at = a1.Lerp(a2, q); } else { float q = Ease((u - .72) / .53); way = Along(w2, c, q); at = a2.Lerp(at, q); } if (!swung && u > .46) { swung = true; Land(); }
            }
            else if (first) at += f * 2.4f + r * .9f; if (first) at += f * 1.6f - up * 1.2f; var plane = f.Cross(way); side = way.Cross(up); side = side.LengthSquared() < .02f ? r : side.Normalized(); if (u < 1.25) side = -up * s; n = side.Cross(way).Normalized(); if (n.LengthSquared() < .5f) n = f; side = way.Cross(n).Normalized(); left = at + way * a.Off.X;
        }
        side = way.Cross(n).Normalized(); n = side.Cross(way).Normalized(); var elbow = (at - top).Normalized(); Rag.Reach(m, true, at - way * (a.Grip is Grip.Long ? .8f : a.Grip == Grip.Short ? 1.1f : 0) - (a.Grip is Grip.Swing or Grip.Throw ? elbow * 1.1f : n * .5f), pole + r * .8f); if (left is { } to) Rag.Reach(m, false, to, -up - r * .5f); Rag.Fist(m, true, a.Grip is Grip.Swing or Grip.Throw ? 1 : .85f); if (left != null) Rag.Fist(m, false, a.Grip == Grip.Swing ? 1 : .62f); gun.Transform = new Transform3D(new Basis(way, n, side), b + at); Works(weapon);
    }
    bool threwNow => threw && throwT >= 0; float PartX() { double r = t - rackT; return r is > .04 and < .34 ? -2.6f * (float)Math.Sin(Math.PI * (r - .04) / .3) : 0; }
    void ThrowIt(Vector3 from) { var way = Look3(); var o = aimAt != null ? from : cam.GlobalPosition * U; float skip = Math.Max(0, new Vector3((float)px - o.X, 0, (float)py - o.Z).Dot(way)) + 12; var h = Cast(o + way * skip, way, 760); Hurl(from, h.Is == What.Air ? h.At - Vector3.Up * 20 : h.At, new Vector3((float)pvx, 0, (float)pvy) * .3f); }

    /// a dig, a pull of the hurl, or the slash hook: whoever is nearest in front, and with the big ones whoever's beside him too; or a car
    void Land()
    {
        var a = Now; bool big = a.Grip == Grip.Swing; double reach = big ? a.Reach : 24; var way = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); var across = way.Cross(Vector3.Up) * (swingSide == 1 ? -.7f : .7f); int struck = 0; bool scared = false;
        for (int go = 0; go < (big ? 2 : 1); go++)
        {
            Walker best = null; double bd = reach; foreach (var w in folk) { if (!w.B.Root.Visible || Charmed(w) || w == lastHit && go > 0) continue; double dx = w.X - px, dy = w.Y - py, d = Math.Sqrt(dx * dx + dy * dy); if (d < bd && (d < 7 || Math.Abs(CarSim.WrapA(Math.Atan2(dy, dx) - pface)) < (big ? 1.05 : .8))) { bd = d; best = w; } } if (best == null) break; lastHit = best; struck++; if (!scared) { scared = true; Fright(px, py, big ? 420 : Fists, big ? .85 : .6, "punch"); }
            bool down = best.Rag != null, headless = (best.B.Gone & 4) != 0; int zone = headless || rnd.NextDouble() < .3 ? 1 : 0; var b = Base(best); var m = Bones(best); Rag.Points(m, pts); var at = b + (zone == 0 ? pts[Rag.HD] - (down ? Vector3.Zero : way * 1.6f) : (pts[0] + pts[1] + pts[2] + pts[3]) / 4 - (down ? Vector3.Zero : way * 2)); if (!big) { Harm(best, down ? 11 : 9 + rnd.NextDouble() * 6, down ? (way + Vector3.Up * .5f).Normalized() : way, down ? 45 : 75, new() { (at, zone) }, -1, false); break; }
            double n = a.Dmg * Rn(.85, 1.2) * (zone == 0 ? 1.25 : 1); bool kills = best.Life - n <= 0; int off = weapon == Gid.Hook && kills && rnd2.NextDouble() < .75 ? headless ? 2 + rnd2.Next(2) : new[] { 0, 0, 2, 3, 4, 5 }[rnd2.Next(6)] : -1; bool was = best.Mood == Mood.Dead; Harm(best, n, down ? (way + Vector3.Up * .5f).Normalized() : (way + across).Normalized(), down ? 60 : 135, new() { (at, zone) }, off, false); if (best.Mood is Mood.Calm or Mood.Fight && n > 30) { best.Mood = Mood.Flee; best.T = 10; } hitT = t; hitDead = !was && best.Mood == Mood.Dead;
            if (weapon == Gid.Hook) { Synth(Sound.Wave.Hiss, 2400, 220, .1f, .5f, best.X, best.Y); Synth(Sound.Wave.Square, 160, 60, .06f, .25f, best.X, best.Y); blood.Burst(at.X, at.Y, at.Z, (way + across).Normalized(), 14, 170, 50, 1.2f); } else { Synth(Sound.Wave.Square, 900, 380, .05f, .3f, best.X, best.Y); Synth(Sound.Wave.Sine, 240, 90, .1f, .5f, best.X, best.Y); }
        }
        if (struck > 0 || !big) return; var from = new Vector3((float)px, (float)feel.Ground(px, py) + 14, (float)py); var h = Cast(from, way, (float)reach + 4, null, false); if (h.Is == What.Air) return; if (h.Is == What.Car) { CarShot(h.C, h.At, a.Car); reek.Sparks(h.At, h.N, 9, 170, cSpark); reek.Dent(Reek.Tin, h.At, h.N, 1.6f, 200, h.C); Synth(Sound.Wave.Square, 700, 420, .14f, .3f, px, py); At("bump", px, py, .9f, 1.2f); hitT = t; hitDead = false; } else { Lands(h, way, a, 0); Synth(Sound.Wave.Square, 1100, 500, .06f, .24f, px, py); At("thud", px, py, .5f, 1.5f); }
    }
    Walker lastHit;

    // ---------------------------------------------------------------- the deer rifle's scope
    bool Scoping => weapon == Gid.Hunting && aiming && sightK > .8 && car == null && meRag == null && liftT < 0 && loadT <= 0 && (shells > 0 || t - fireT < .5);
    /// how much slower the picture turns than it would: through the scope the least thing is a lot
    double Steady => scopeK > .5 ? zoom / 62 * 1.15 : aiming ? .75 : 1;
    void Scope(double dt)
    {
        bool on = Scoping; if (scopeK <= .5 && !on) { scopeK = 0; return; } var eye = new Vector3((float)px, (float)(Footing(px, py) + me.Eye), (float)py);
        if (on && scopeK <= .5) { scopeK = 1; Click(1300, 0, .05f); if (!first) { var o = cam.GlobalPosition * U; var d = -cam.GlobalTransform.Basis.Z.Normalized(); float skip = Math.Max(0, new Vector3((float)px - o.X, 0, (float)py - o.Z).Dot(d)) + 6; var to = Cast(o + d * skip, d, 5200).At - eye; scopeYaw = CarSim.WrapA(Math.Atan2(to.Z, to.X) - yaw); scopeUp = Math.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) + pitch; } else { scopeYaw = 0; scopeUp = 0; } } else if (!on) { if (!first) yaw += scopeYaw; scopeK = 0; me.Root.Visible = true; return; }
        me.Root.Visible = pal != null;   /* (the other one still sees him: Eyed) */ double go = Math.Sqrt(pvx * pvx + pvy * pvy) > 8 ? 3 : 1, w = t; double a = yaw + scopeYaw + (Math.Sin(w * 1.1) * .0011 + Math.Sin(w * 2.7) * .0004) * go, h = (first ? -gaze : scopeUp - pitch) + (Math.Sin(w * 1.6 + 1) * .0009 + Math.Sin(w * 3.3) * .0003) * go; var way = new Vector3((float)(Math.Cos(a) * Math.Cos(h)), (float)Math.Sin(h), (float)(Math.Sin(a) * Math.Cos(h))); cam.Position = (eye + way * 2) / U; cam.LookAt((eye + way * 500) / U); cam.Fov = (float)zoom; if (pal == null) gun.Visible = false;
    }
    double scopeYaw, scopeUp;

    // ---------------------------------------------------------------- out of the car window
    double roundY, roundP, roundT = -9, outT, outK; Node3D sleeve; MeshInstance3D wool, fist; Vector3 outWay = Vector3.Right; bool toldLong;
    void LookRound(double x, double y) { roundY = CarSim.WrapA(roundY + x); roundP = Math.Clamp(roundP + y, -.42, .55); roundT = t; }
    /// is he hanging out of the window with something?
    bool Leaning => car != null && outK > .3;
    /// after the camera has been put behind the car: turned the way he's looking
    void RoundCar(double dt)
    {
        double lx = Curve(Axis(JoyAxis.RightX), .2, 1), ly = Curve(Axis(JoyAxis.RightY), .2, 1); if ((lx != 0 || ly != 0) && !wheelOpen) LookRound(lx * 3 * dt, ly * 1.5 * dt); if (t - roundT > (outT > 0 ? 2.4 : 1.1) && !rmb) { double q = Math.Min(1, dt * 3.4); roundY -= roundY * q; roundP -= roundP * q; } if (Math.Abs(roundY) < .002 && Math.Abs(roundP) < .002) return;
        var c = new Vector3((float)car.Sim.X, (float)feel.Ground(car.Sim.X, car.Sim.Y) + 18, (float)car.Sim.Y) / U; var T = cam.GlobalTransform; var turn = new Basis(Vector3.Up, (float)-roundY); T = new Transform3D(turn * T.Basis, c + turn * (T.Origin - c)); T.Basis = T.Basis * new Basis(Vector3.Right, (float)-roundP); T.Origin += Vector3.Up * (float)(roundP * 6); var at = T.Origin * U;
        // (and not through the houses: as near as it has to be)
        { var o = c * U; float k = .22f; for (; k < 1; k += .06f) { var q = o.Lerp(at, k + .06f); if (feel.Inside(q.X, q.Z, 9)) break; } if (k < 1) { at = o.Lerp(at, k); T.Origin = at / U; } }
         float low = (float)feel.Ground(at.X, at.Z) + 12; low = Math.Min(low, (float)feel.Roof(at.X, at.Z) - 6); if (at.Y < low) T.Origin = new Vector3(T.Origin.X, low / U, T.Origin.Z); else if (at.Y > feel.Roof(at.X, at.Z) - 4) T.Origin = new Vector3(T.Origin.X, (float)(feel.Roof(at.X, at.Z) - 4) / U, T.Origin.Z); cam.GlobalTransform = T;
    }
    void CarGun(double dt)
    {
        if (sleeve == null) { ShaderMaterial Mat(float r, float g, float b) { var m = new ShaderMaterial { Shader = world.Sh("plain") }; m.SetShaderParameter("col", new Vector4(r, g, b, 1)); m.SetShaderParameter("grain", 0f); return m; } sleeve = new Node3D(); root.AddChild(sleeve); wool = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .75f, BottomRadius = 1.15f, Height = 1, RadialSegments = 12 }, MaterialOverride = Mat(.035f, .032f, .095f) }; fist = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = .75f, Height = 2.3f }, MaterialOverride = Mat(.52f, .29f, .2f) }; sleeve.AddChild(wool); sleeve.AddChild(fist); }
        bool now = lmb, held = Btn(JoyButton.RightShoulder) || MouseHeld || forced; lmb = false; dot.Visible = false; bool wants = (now || held && trigOn || rmb) && !wheelOpen; if (!held && !now) trigOn = false;
        if (wants && !Now.Window) { int b = -1; foreach (int i in new[] { Gid.Smg, Gid.Pistol, Gid.Revolver, Gid.Sawn, Gid.Bomb }) if (has[i] && loaded[i] + spare[i] > 0) { b = i; break; } if (b < 0) { if (now) Say((toldLong = !toldLong) ? "Ye'd need somethin' ye can hold in the one hand" : "Nothin' ye have would go out a car window"); outK = 0; gun.Visible = sleeve.Visible = false; return; } Take(b); }
        if (wants && Now.Window) outT = 2.2; else outT -= dt; if (carAim && !rmb && !wants) outT = Math.Min(outT, .1); carAim = rmb; bool on = outT > 0 && Now.Window && liftT < 0; outK += ((on ? 1 : 0) - outK) * Math.Min(1, dt * 14); if (cabin != null) cabin.OneHand = outK > .3; if (outK < .05) { gun.Visible = sleeve.Visible = false; return; }
        var a = Now; var T = car.Root.Transform * car.Body.Transform; var B = T.Basis.Orthonormalized(); var eye = Cabin.Eyes.GetValueOrDefault(car.Kind.Name, Showroom.Of(car.Kind.Name)?.Eye ?? new Vector3(-9, 23, 7)); var from = cam.GlobalPosition * U; var look = Helped(from, Look3()); float skip = first ? 6 : Math.Max(0, new Vector3((float)car.Sim.X - from.X, 0, (float)car.Sim.Y - from.Z).Dot(look)); var aimed = Cast(from + look * skip, look, a.Grip == Grip.Throw ? 760 : a.Reach, car).At;
        // out of his own window; or over the roof, if it's the other side he wants
        float half = car.Kind.Wid / 2, at_ = ride != null ? -1 : 1, left = Ease(-(B.Z.Dot(look)) * at_ * 3 + .1);   /* (or the other window, if he's only a passenger) */ var shoulder = T * (eye + new Vector3(2.5f, -3.2f, at_ * (half - 5) - eye.Z)); var hand = T * new Vector3(eye.X + 9, Mathf.Lerp(eye.Y - 1.6f, eye.Y + 7.5f, left), at_ * (half + Mathf.Lerp(3.6f, .5f, left))); if (car.Kind.Name == "tractor") { shoulder = T * (eye + new Vector3(0, -4, 3.4f)); hand = shoulder + look * 7 + Vector3.Up * 1.5f; } bool near1 = first && (pal == null || seenOff || !inHand.ContainsKey(weapon));   /* (split, it's where the other one sees it) */ if (near1) hand = from + look * 9.5f + cam.GlobalTransform.Basis.X.Normalized() * 3.4f - cam.GlobalTransform.Basis.Y.Normalized() * 2.7f;
        var way = (aimed - hand).Normalized(); outWay = Along(outWay, way, (float)Math.Min(1, dt * 22)); float kick = fireT < 0 ? 0 : (float)Math.Exp(-(t - fireT) * 16) * a.Kick; var to = hand - outWay * kick * .9f; if (near1) shoulder = to - outWay * 5 - cam.GlobalTransform.Basis.Y.Normalized() * 5.5f + cam.GlobalTransform.Basis.X.Normalized() * 2.5f; to = shoulder.Lerp(to, (float)outK); way = (outWay + Vector3.Up * kick * .09f).Normalized(); var side = way.Cross(Vector3.Up).Normalized(); var n = side.Cross(way); if (a.Grip == Grip.Throw) (way, n) = (side.Cross(-Vector3.Up).Normalized(), Vector3.Up);
        gun.Transform = new Transform3D(new Basis(way, n, way.Cross(n).Normalized()), to); gun.Visible = sleeve.Visible = true; Out(weapon); Works(weapon); a.Shown.Visible = a.Grip != Grip.Throw || shells > 0; if (a.Grip == Grip.Throw && shells > 0) reek.Flame(SeenOn ? GunAt * new Vector3(.2f, 3.9f, 0) : to + n * 3.6f, SeenOn ? 1.5f : 2.6f, SeenOn ? 2.4f : 4.2f, 1, .3f); var arm = to - shoulder; float l = Math.Max(.5f, arm.Length() - 1.4f); arm = arm.Normalized(); var x = arm.Cross(Vector3.Up).Normalized(); wool.Transform = new Transform3D(new Basis(x, arm * l, x.Cross(arm)), shoulder + arm * (l / 2)); fist.Transform = new Transform3D(new Basis(side, n, -way), to - n * .1f); if (SeenInCar(dt) && pal == null) sleeve.Visible = false;
        if (now) trigOn = true; if (outK < .55 && !now || !(now || held && trigOn && a.Auto) || wheelOpen || !Ready(a)) return; var also = new Vector3((float)car.Sim.Vx, 0, (float)car.Sim.Vy); if (a.Grip == Grip.Throw) { Hurl(to, aimed, also * .35f); return; } var end = GunAt * a.End; if (outK < .8) end = hand + outWay * a.End.X; Shoot(a, end, (aimed - end).Normalized(), 0, end, car);
    }

    // ---------------------------------------------------------------- the guards have them too
    /// one of theirs goes off: the noise, the flash and the streak, and where it lands
    void TheirShot(int which, Vector3 end, Vector3 to, bool lands)
    {
        var a = arms[which]; Report(a, end.X, end.Z); var way = (to - end).Normalized(); Flash(end, way, .8f); var h = lands ? default : Cast(end + way * 6, way, 1400); if (!lands) { if (h.Is == What.Car) { HitRider(h.C, end + way * 6, way, a.Dmg * .5, false); CarShot(h.C, h.At, a.Car * .5, false); } if (h.Is != What.Body) Lands(h, way, a, 0); to = h.At; } reek.Streak(end, to, .3f, cHot, .06f);
    }
}
