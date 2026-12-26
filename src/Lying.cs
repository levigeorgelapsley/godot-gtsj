using Godot;
using System;
using System.Collections.Generic;

/// What's lying about for him to find: guns and rounds at the same spots every time, by the roads of every town and out the country, and whatever an armed guard lets fall. They turn in the air and shine a bit; walk over one and it's his. Three minutes later there's another
public partial class Main
{
    class Lie { public int Gun; public double X, Y, Gone = -1e9, Drops; public int Rounds = -1; public bool Theirs; } readonly List<Lie> lies = new(); int fixedLies; double lieT, fullT = -9; const double Back = 180;
    class Shelf { public Lie On; public MeshInstance3D M, Part; } readonly Shelf[] shelves = new Shelf[10]; readonly List<(double d, Lie l)> nearLies = new();
    static readonly StringName gGlint = "glint";

    void LyingMake()
    {
        var r = new Random(71); int[] town = { Gid.Bomb, Gid.Pistol, Gid.Tin, Gid.Hurl, Gid.Sawn, Gid.Revolver, Gid.Smg, Gid.Tin }, land = { Gid.Tin, Gid.Pump, Gid.Hook, Gid.Hunting, Gid.Shotgun, Gid.Tin, Gid.Rifle, Gid.Bomb, Gid.Hurl, Gid.Revolver }; int ti = 0, li = 0;
        // beside a road, where a man can walk to it, and seen from it
        bool Put(List<int> by, int gun, bool country) { for (int go = 0; go < 60 && by.Count > 0; go++) { var n = traffic.ND[by[r.Next(by.Count)]]; if (n.To.Length == 0) continue; var m = traffic.ND[n.To[r.Next(n.To.Length)]]; double a = Math.Atan2(m.Y - n.Y, m.X - n.X), s = r.Next(2) * 2 - 1, o = n.Hw + 16 + r.NextDouble() * 26, k = r.NextDouble() * .8, x = n.X + (m.X - n.X) * k - Math.Sin(a) * s * o, y = n.Y + (m.Y - n.Y) * k + Math.Cos(a) * s * o; if (feel.Inside(x, y, 9) || feel.Wet(x, y, 25) || feel.Under(x, y, 0) || feel.OnTar(x, y, 4) || Tree(x, y) || !Open(n.X + (m.X - n.X) * k, n.Y + (m.Y - n.Y) * k, x, y, true) || lies.Exists(l => Far(l.X, l.Y, x, y) < (country ? 1500 : 500))) continue; lies.Add(new Lie { Gun = gun, X = x, Y = y }); return true; } return false; }
        bool Tree(double x, double y) { foreach (var q in feel.TreesBy(x, y)) if (Far(q.X, q.Y, x, y) < q.Trunk + 12) return true; return false; }
        var by = new List<int>(); foreach (var v in feel.Towns) { by.Clear(); for (int i = 0; i < traffic.ND.Count; i++) if (Far(traffic.ND[i].X, traffic.ND[i].Y, v.X, v.Y) < Math.Max(1100, v.R)) by.Add(i); for (int k = 0; k < 5; k++) if (Put(by, town[ti % town.Length], false)) ti++; } by.Clear(); for (int i = 0; i < traffic.ND.Count; i++) if (!feel.InTown(traffic.ND[i].X, traffic.ND[i].Y)) by.Add(i); for (int k = 0; k < 45; k++) if (Put(by, land[li % land.Length], true)) li++; fixedLies = lies.Count;
        for (int i = 0; i < shelves.Length; i++) { MeshInstance3D M() { var o = new MeshInstance3D { MaterialOverride = gunMat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; root.AddChild(o); o.SetInstanceShaderParameter(gGlint, 1f); return o; } shelves[i] = new Shelf { M = M(), Part = M() }; }
        GD.Print($"{fixedLies} guns and tins of rounds lying about");
    }
    /// an armed guard lets go of what he had
    void Dropped(Walker w) { var m = w.Rag?.Mid ?? Vector3.Zero; double x = (w.Rag?.Ax ?? w.X) + m.X, y = (w.Rag?.Ay ?? w.Y) + m.Z; LetFall("smg", 30, x + Rn(-9, 9), y + Rn(-9, 9)); }
    /// for anybody: something left on the ground for him to find, for a while
    void LetFall(string id, int rounds, double x, double y, double secs = 75) { int g = id == "rounds" ? Gid.Tin : GunNo(id); if (g <= 0) return; lies.Add(new Lie { Gun = g, X = x, Y = y, Drops = t + secs, Rounds = rounds, Theirs = true }); lieT = 0; }
    void LyingOn(double dt)
    {
        var h = inRoom != null ? (x: px, y: py, vx: 0.0, vy: 0.0, v: 0.0) : Him(); if ((lieT -= dt) < 0) { lieT = .4; for (int i = lies.Count - 1; i >= fixedLies; i--) if (lies[i].Drops < t) lies.RemoveAt(i); nearLies.Clear(); foreach (var l in lies) if (t - l.Gone > Back && Math.Abs(l.X - h.x) < 2400 && Math.Abs(l.Y - h.y) < 2400) nearLies.Add((Far(l.X, l.Y, h.x, h.y), l)); nearLies.Sort(static (a, b) => a.d.CompareTo(b.d)); }
        for (int i = 0; i < shelves.Length; i++)
        {
            var s = shelves[i]; var l = i < nearLies.Count && t - nearLies[i].l.Gone > Back ? nearLies[i].l : null; if (l != s.On) { s.On = l; s.M.Visible = l != null; s.Part.Visible = l != null && l.Gun != Gid.Tin && arms[l.Gun].Part != null; if (l != null) { s.M.Mesh = l.Gun == Gid.Tin ? tinMesh : arms[l.Gun].Mesh; if (s.Part.Visible) s.Part.Mesh = arms[l.Gun].Part; } } if (l == null) continue;
            float k = l.Gun == Gid.Tin ? 1.5f : arms[l.Gun].Grip is Grip.Short or Grip.Throw ? 1.7f : 1.15f, g = (float)feel.Ground(l.X, l.Y), turn = (float)((l.X + l.Y * .37) % 6.283), a = (float)(t * 1.7) + turn; var at = new Vector3((float)l.X, g + 11 + 1.6f * (float)Math.Sin(t * 2.3 + turn), (float)l.Y); var off = l.Gun is Gid.Hurl or Gid.Hook ? 6f : l.Gun == Gid.Hunting ? 4 : l.Gun is Gid.Shotgun or Gid.Pump or Gid.Rifle ? 2.6f : l.Gun is Gid.Pistol or Gid.Revolver or Gid.Sawn ? 1.6f : 0; var B = new Basis(Vector3.Up, a) * new Basis(Vector3.Back, l.Gun is Gid.Tin or Gid.Bomb ? 0 : .3f); B = B.Scaled(Vector3.One * k); var T = new Transform3D(B, at - B * new Vector3(off, .5f, 0)); s.M.Transform = T; if (s.Part.Visible) s.Part.Transform = T * new Transform3D(Basis.Identity, arms[l.Gun].Hinge); double d = Far(l.X, l.Y, h.x, h.y); if (d < 1500) reek.Shine(at, 26, new Color(1.1f, .75f, .22f, night > .4f ? .16f : .30f));
            if (car == null && d < 17 && meRag == null && liftT < 0) Pick(l);
        }
    }
    void Pick(Lie l)
    {
        if (l.Gun == Gid.Tin) { bool any = false; int most = 0; for (int i = 1; i < Gid.All; i++) if (has[i] && arms[i].Clip > 0 && arms[i].Grip != Grip.Throw && spare[i] < arms[i].Most) { any = true; most++; spare[i] = Math.Min(arms[i].Most, spare[i] + arms[i].Fill); } if (!any) { Full("Ye couldn't carry another round"); return; } Say(most > 1 ? "Rounds for the whole lot" : "A tin o' cartridges"); }
        else { var a = arms[l.Gun]; if (has[l.Gun] && (a.Clip == 0 || spare[l.Gun] >= a.Most)) { Full(a.Clip == 0 ? "Ye've one o' them already" : "Ye couldn't carry any more o' them"); return; } bool had = has[l.Gun]; GiveGun(a.Id, l.Rounds >= 0 ? l.Rounds : a.With); Say(had ? a.Grip == Grip.Throw ? "More petrol bombs" : $"More for {(a.Name.StartsWith("The") ? "t" + a.Name[1..] : a.Name)}" : a.Got); if (!had && weapon == 0 && car == null) { weapon = l.Gun; aimK = 0; } }
        l.Gone = t; if (l.Theirs) l.Drops = 0; lieT = 0; Click(900, 0, .2f); Click(1250, .09, .2f); Synth(Sound.Wave.Sine, 660, 660, .09f, .1f, px, py); Synth(Sound.Wave.Sine, 990, 990, .16f, .1f, px, py, .09); reek.Sparks(new((float)l.X, (float)feel.Ground(l.X, l.Y) + 11, (float)l.Y), Vector3.Up, 9, 90, new Color(3, 2, .6f), .35f);
    }
    void Full(string s) { if (t - fullT > 4) Say(s); fullT = t; }
}
