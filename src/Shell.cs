using Godot;
using System;

/// The racing single: yellow, 8 metres long and no wider than himself, at a low stage of its own near St Johnston. He sits in it with his back to where he's going and rows: legs, then back, then arms, and the other way about coming forward again. Built by tools/shell-parts.py
public partial class Main
{
    Craft shell; static float PinY(int s) => s < 0 ? 5.7f : 5.0f; /* one a wee bit over the other, for his hands to pass */ const float PinZ = 11.9f, Inboard = 12.3f, Blade = 26; const float Parked = .10f; const double PullPart = .36, Rest = .55;
    /// what of it moves: the seat, and a gate and a scull each side (0 on his boat's left)
    sealed class Oars { public Node3D Seat; public readonly Node3D[] Gate = new Node3D[2], Scull = new Node3D[2]; public readonly float[] Low = new float[2]; public double Ph = Rest, Rate; public float Turn = Parked, Miss, Clear = 99; public bool Wet; public double Kick = -1, Lift; public int Side; public Vector3 Planted, From; public float Slip; }

    /// a stage beside the jetty nearest St Johnston, and it tied along it
    void ShellStage()
    {
        if (jetties.Count == 0) return; var v = feel.Towns.Find(w => w.Name == "ST JOHNSTON") ?? feel.Towns[0]; var near = new System.Collections.Generic.List<(double x, double y, double a, double z)>(jetties); near.Sort((a, b) => Far(a.x, a.y, v.X, v.Y).CompareTo(Far(b.x, b.y, v.X, v.Y)));
        foreach (var j in near) foreach (double along in new double[] { 130, -130, 170, -170, 220, -220, 280, -280, 350, -350 })
        {
            double x = j.x - Math.Sin(j.a) * along, y = j.y + Math.Cos(j.a) * along; for (int i = 0; i < 6; i++) { var (hx, hy) = OffBank(x, y); double w = feel.Water(x, y, out _) - 26; x -= hx * w; y -= hy * w; } var (gx, gy) = OffBank(x, y); if (gx == 0 && gy == 0 || Math.Abs(feel.Water(x, y, out double z) - 26) > 6 || Math.Abs(z - j.z) > 1 || Math.Abs(feel.Ground(x, y) - z) > 40) continue;
            double at = 0; bool ok = true; for (double r = 0; r <= 330 && ok; r += 10) foreach (int s in new[] { -30, 0, 30 }) { double qx = x - gx * r - gy * s, qy = y - gy * r + gx * s; if (feel.Inside(qx, qy, 14) || feel.Deck(qx, qy) > -1e8 || feel.OnCars(qx, qy, 4)) ok = false; if (s == 0 && at == 0 && Depth(qx, qy, out _) > 8) at = r; } if (!ok || at is 0 or > 170) continue;
            double len = at + 76, mid = Math.Max(len, -8 + 5.4 * Math.Floor((len + 7.99) / 5.4) + 5) - 5.5;   /* the end of it's just past him, so he's soon clear of it */ foreach (int s in new[] { 1, -1 }) for (double r = at + 8; r < 330; r += 12) if (Depth(x - gx * r - gy * s * 15, y - gy * r + gx * s * 15, out _) < 3.5) ok = false; if (!ok) continue;
            Jetty(x, y, -gx, -gy, len, z, true); double side = 10.4; shell = Shell_(x - gx * mid - gy * side, y - gy * mid + gx * side, Math.Atan2(-gy, -gx), z); craft.Add(shell); spots.Add(new Spot { Id = "stage", Name = "The rowing boat", Kind = "boat", Town = North(x, y) ? "Derry" : "", X = x, Y = y }); return;
        }
    }
    Craft Shell_(double x, double y, double a, double z)
    {
        var c = new Craft { X = x, Y = y, A = a, Z = z, HomeX = x, HomeY = y, HomeA = a, Root = new Node3D(), Helm = new Node3D(), Len = 124, Wid = 12, Deck = 0, Foot = 4, Row = new Oars() }; root.AddChild(c.Root); c.Root.AddChild(c.Helm); var o = c.Row; var coat = Ski.Shine(world); MeshInstance3D On(Node3D n, int i, float far) { var m = new MeshInstance3D { Mesh = Ski.Shell(i), MaterialOverride = coat, VisibilityRangeEnd = far }; n.AddChild(m); return m; }
        On(c.Root, 0, 900); c.Root.AddChild(o.Seat = new Node3D()); On(o.Seat, 1, 200); for (int i = 0; i < 2; i++) { c.Root.AddChild(o.Gate[i] = new Node3D { Position = new(0, PinY(i == 0 ? -1 : 1), (i == 0 ? -1 : 1) * PinZ) }); On(o.Gate[i], 2, 300); o.Gate[i].AddChild(o.Scull[i] = new Node3D()); On(o.Scull[i], 3 + i, 900); } o.Seat.Position = new(6, 0, 0); c.Root.Transform = Rides(c, 0); Sculls(c, Parked, 1, 0, 0); return c;
    }
    /// getting in off the stage: one foot in the boat and the other still on the boards, to shove off with. No boards within reach, and he's just in it
    const double KickEnds = 2.45; void KickOff(Craft c)
    {
        var o = c.Row; o.Kick = -1; o.Ph = Rest; o.Rate = 0; o.Slip = 0; o.Clear = 99; var T = c.Root.Transform; foreach (int s in new[] { -1, 1 }) for (float d = 3.2f; d < 9; d += .4f) { var q = T * new Vector3(2.5f, 0, s * d); double g = feel.Ground(q.X, q.Z); if (g < c.Z + .8 || g > c.Z + 6) continue; q = T * new Vector3(2.5f, 0, s * (d + 1.3f)); o.Side = s; o.Planted = new(q.X, (float)feel.Ground(q.X, q.Z) + 1.25f, q.Z); o.Kick = 0; o.Lift = -1; return; }
    }
    static float Easy(double a, double b, double x) { double k = Math.Clamp((x - a) / (b - a), 0, 1); return (float)(k * k * (3 - 2 * k)); }

    /// how it goes: a shove while the blades are in, and it runs on by itself between. Hard over with nothing else pressed, he turns it where it is
    void Rowed(Craft c, Pedals p, double dt)
    {
        var o = c.Row; bool on = c == boat, hard = on && p.Boost && p.Up && wind > .02, turns = on && Math.Abs(p.Steer) > .15; if (hard) wind = Math.Max(0, wind - dt * .06); double rate = !on ? 0 : p.Up ? (hard ? 41 : 32) * (.6 + .4 * p.UpAmt) : p.Down ? -24 : turns ? 24 : 0, was = o.Ph; o.Rate += (rate - o.Rate) * Math.Min(1, dt * 4);
        if (rate != 0) o.Ph += o.Rate / 60 * dt; else { double to = Rest - o.Ph; if (to < -.02) to += 1; o.Ph += Math.Min(to, dt * .55); if (to < 0) o.Ph = Rest; } o.Ph -= Math.Floor(o.Ph); double u = o.Ph / PullPart, shove = u < 1 && rate != 0 ? Math.Sin(u * Math.PI) : 0;
        c.V += shove * (p.Up ? (hard ? 205 : 150) * (.4 + .6 * p.UpAmt) : p.Down ? -95 : 26) * dt; c.V -= c.V * (.34 + (p.Down && c.V > 0 ? .7 : 0)) * dt; if (rate == 0 && Math.Abs(c.V) < .4) c.V = 0; c.Steer += ((on ? p.Steer : 0) - c.Steer) * Math.Min(1, dt * 3); c.A += c.Steer * (rate != 0 ? .42 : .3 * Math.Min(1, Math.Abs(c.V) / 60)) * (p.Down ? -1 : 1) * dt;
    }

    /// the sculls put at so many radians from square off (over nought: his hands to the stern), feathered so far, in the water so far
    void Sculls(Craft c, float turn, float feather, float inn, double dt)
    {
        var o = c.Row; o.Turn = turn; for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1; float want = Mathf.Lerp(1.2f, -.95f, inn); if (c != boat || Math.Abs(o.Rate) < 3) want = Mathf.Lerp(.25f, want, inn); var off = new Vector3(MathF.Sin(turn), 0, s * MathF.Cos(turn));
            foreach (float far in new[] { 6f, 13f, 20f, 23f, 26f, 29.5f }) { var q = c.Root.Transform * (new Vector3(0, 0, s * PinZ) + off * far); double g = feel.Ground(q.X, q.Z) - c.Z; if (g > -.3) want = Math.Max(want, PinY(s) - (PinY(s) - (float)g - (far > 21 ? .7f + 1.9f * (1 - feather) : .7f)) * Blade / far); }   // (up over the stage, or the bank)
            want = Math.Min(want, 7.5f); o.Low[i] = dt <= 0 ? want : o.Low[i] + (want - o.Low[i]) * (float)Math.Min(1, dt * 16); o.Gate[i].Rotation = new(0, s * turn, 0); o.Scull[i].Transform = new Transform3D(new Basis(Vector3.Right, s * MathF.Asin(Math.Clamp((PinY(s) - o.Low[i]) / Blade, -.5f, .5f))) * new Basis(Vector3.Back, -feather * MathF.PI / 2), Vector3.Zero);
            var G = c.Root.Transform * o.Gate[i].Transform * o.Scull[i].Transform; for (float far = -12; far <= 29.5f; far += 1.5f) { var q = G * new Vector3(0, 0, s * far); double g = feel.Ground(q.X, q.Z); if (g > c.Z + 1) o.Clear = Math.Min(o.Clear, q.Y - (float)g - (far > 22 ? .1f + 1.7f * (1 - feather) : .27f)); }   // (how near they've come to any boards)
        }
    }
    // where the wrist goes for a scull at that angle, in the boat's own way of counting; one hand rides over the other
    static Vector3 Wrist(int s, float turn, float low) { float dip = MathF.Asin(Math.Clamp((PinY(s) - low) / Blade, -.5f, .5f)), l = Inboard * MathF.Cos(dip); return new(-MathF.Sin(turn) * l + 1.0f, PinY(s) + Inboard * MathF.Sin(dip) + .3f, s * (PinZ - MathF.Cos(turn) * l)); }

    void Rower(double dt)
    {
        var c = boat; var o = c.Row; gun.Visible = dot.Visible = false; if (lmb) Say(One(new[] { "Ye've an oar in each hand", "Let go o' the oars and ye're in the river" }, rnd2)); lmb = false; PadLook(dt); var p = Hands(); double kt = o.Kick; bool kicks = kt >= 0; if (kicks)
        {
            if (kt < .6 && kt + dt >= .6) At("bump", o.Planted.X, o.Planted.Z, .3f, 1.5f); if (kt is > .6 and < 1.15) { double k = 34 * dt * Math.Sin((kt - .6) / .55 * Math.PI); c.Vx += Math.Sin(c.A) * o.Side * k; c.Vy -= Math.Cos(c.A) * o.Side * k; c.V += 82 * dt; } if (kt > .5 && kt - dt <= .5) c.V = Math.Max(c.V, .6); o.Kick += dt; if (o.Kick > KickEnds) o.Kick = -1; p = default;
        }
        Drift(c, p, dt); wind = p.Boost && p.Up ? wind : Math.Min(1, wind + dt * .05); c.Root.Transform = Rides(c, dt); px = c.X; py = c.Y; pvx = c.Vx; pvy = c.Vy; pface = c.A; if (Math.Abs(c.V) > 25 && t - lookT > 1.3) yaw += CarSim.WrapA(c.A - yaw) * Math.Min(1, dt * 1.8);
        // where he is in the stroke: how far up the slide, how far over, how far his arms are drawn in; and the blades
        double u = o.Ph / PullPart, w = (o.Ph - PullPart) / (1 - PullPart); bool pull = u < 1; float slide = pull ? 1 - Easy(0, .72, u) : Easy(.36, 1, w), over = pull ? Mathf.Lerp(.46f, -.40f, Easy(.28, .92, u)) : Mathf.Lerp(-.40f, .46f, Easy(.08, .42, w)), bent = pull ? Easy(.58, 1, u) : 1 - Easy(0, .2, w), inn = pull ? Easy(0, .1, u) * (1 - Easy(.94, 1, u)) : 0, feather = pull ? 0 : Easy(0, .09, w) * (1 - Easy(.74, .95, w));
        var T = c.Root.Transform; var f = -T.Basis.X.Normalized(); var r = -T.Basis.Z.Normalized(); var up = T.Basis.Y.Normalized(); var O = T.Origin; double face = c.A + Math.PI; var flat = new Vector3((float)Math.Cos(face), 0, (float)Math.Sin(face)); me.Root.Visible = true; me.Show(O.X, O.Z, O.Y, face, 0, dt); var m = me.Take(); Limbs.All(m, new Transform3D(new Basis(f, up, r) * new Basis(flat, Vector3.Up, new Vector3(-flat.Z, 0, flat.X)).Inverse(), Vector3.Zero), m);
        float hx = Mathf.Lerp(10.3f, 1.9f, slide); var B = T.Basis; var seat = new Vector3(hx, 4.0f, 0); float down = kicks ? Easy(1.30, 2.25, kt) : 1; if (kicks) { float low = Easy(0, .55, kt), shove = Easy(.6, 1.15, kt); var stood = new Vector3(4.2f, 12.2f, o.Side * 1.8f).Lerp(new Vector3(5.5f, 8.7f, o.Side * .7f), low) + new Vector3(0, -.4f, -o.Side * .9f) * shove; seat = stood.Lerp(seat, down); over = Mathf.Lerp(Mathf.Lerp(.35f, .85f, low), over, down); } var hip = B * seat; Limbs.Shift(m, hip - Limbs.Hip(m)); var axis = up.Cross(f); o.Seat.Position = new(hx, 0, 0); Limbs.Turn(m, Limbs.Top, hip, axis, over); Limbs.Turn(m, new[] { 0 }, hip, axis, over * .6f); Limbs.Turn(m, new[] { 32 }, hip, axis, -1.25f); Limbs.Turn(m, new[] { 33 }, hip, axis, -.5f); Limbs.Turn(m, Limbs.Skull, m[Rag.Neck] * new Vector3(-.02f, 1.475f, 0), axis, -over * .75f);
        foreach (bool right in new[] { false, true }) { int s = right ? 1 : -1; var shoe = new Vector3(-3.0f, 1.8f, -s * .95f); float flat_ = 1; if (kicks) { bool shoves = right == o.Side < 0; if (!shoves) { flat_ = Easy(1.45, 2.1, kt); shoe = new Vector3(2.5f, 2.1f, 0).Lerp(shoe, flat_) + Vector3.Up * (1.3f * MathF.Sin(flat_ * MathF.PI)); } else { var there = B.Inverse() * (o.Planted - O); var H = seat + new Vector3(0, 0, o.Side * 1.2f); if (o.Lift < 0 && kt > .8 && (there.DistanceTo(H) > 12.4f || kt > 1.35)) { o.Lift = kt; o.From = there; } if (o.Lift < 0) { flat_ = 0; shoe = there; } else { flat_ = Easy(o.Lift, o.Lift + 1.0, kt); shoe = o.From.Lerp(shoe, flat_) + Vector3.Up * (3.6f * MathF.Sin(flat_ * MathF.PI)); } } } var to = B * shoe; Rag.Leg(m, right, to, up + r * s * (kicks ? .1f + .5f * (1 - flat_) : .10f) + f * (1 - down)); if (kicks && o.Lift < 0 && right == o.Side < 0) o.Slip = Math.Max(o.Slip, Limbs.Ankle(m, right).DistanceTo(to)); Limbs.Turn(m, right ? new[] { 12, 27 } : new[] { 11, 26 }, Limbs.Ankle(m, right), axis, -.80f * flat_); }
        // the sculls go by his hands: turned till the handles are just as far off as his arms are long, or as they're bent
        var inv = B.Inverse(); float least = 9; var reach = new float[2]; for (int i = 0; i < 2; i++) { bool right = i == 0; var S = inv * Rag.Joint(m, right ? Rag.ArR : Rag.ArL, right ? Rag.SR : Rag.SL); int fo = right ? Rag.FoR : Rag.FoL; var E = inv * Rag.Joint(m, right ? Rag.ArR : Rag.ArL, right ? Rag.ER : Rag.EL); float arm = S.DistanceTo(E) + E.DistanceTo(inv * Rag.Joint(m, fo, right ? Rag.WR : Rag.WL)), l = Mathf.Lerp(arm * .97f, arm * .60f, bent), a = -.80f, b = 1.25f; reach[i] = arm; for (int k = 0; k < 14; k++) { float q = (a + b) / 2; if (S.DistanceTo(Wrist(i == 0 ? -1 : 1, q, o.Low[i])) > l) b = q; else a = q; } least = Math.Min(least, (a + b) / 2); }
        float turn = least; /* the nearer of the two, so neither hand's left short */ if (kicks) turn = Mathf.Lerp(Parked, turn, Easy(1.5, 2.3, kt)); if (c.Up < .995) { c.Up += Math.Min(1 - c.Up, dt * 1.4); turn = Mathf.Lerp(Parked, turn, Easy(0, 1, c.Up)); } Sculls(c, turn, feather, inn, dt); o.Miss = 0;
        for (int i = 0; i < 2; i++) { bool right = i == 0; int s = i == 0 ? -1 : 1; var h = B * Wrist(s, turn, o.Low[i]); if (kicks) { var S = Rag.Joint(m, right ? Rag.ArR : Rag.ArL, right ? Rag.SR : Rag.SL); h = (S - up * 6.6f + f * 2.2f + B * new Vector3(0, 0, s * 1.2f)).Lerp(h, Easy(.05, .45, kt)); } Rag.Reach(m, right, h, -up * .8f + B * new Vector3(0, 0, s * .7f)); Rag.Fist(m, right, .85f); o.Miss = Math.Max(o.Miss, h.DistanceTo(Rag.Joint(m, right ? Rag.FoR : Rag.FoL, right ? Rag.WR : Rag.WL))); } me.Lay(m, O.X, O.Y, O.Z);
        // in with them, and out: a wee splash each time, and a puddle left behind
        bool wet = inn > .5f; if (wet != o.Wet) { o.Wet = wet; At("splash", c.X, c.Y, wet ? .13f : .07f, wet ? 1.7f : 2.1f); for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; var q = T * new Vector3(MathF.Sin(turn) * Blade, 0, s * (PinZ + MathF.Cos(turn) * Blade)); q.Y = (float)c.Z; if (Depth(q.X, q.Z, out _) > 1) c.Wake?.Dip(q, f * (o.Rate < 0 ? -1 : 1), !wet); } }
        var eye = Limbs.Turned(m, B, hx, over); double ahead = Math.Cos(yaw - c.A); c.Foot = eye.X - 3.4f + (float)(ahead > 0 ? 4.2 * ahead : 1.2 * ahead); Over(dt, c.X, c.Y, c.Z, c.A, 165, 50, true, O.Y + eye.Y + 1.2 * Math.Max(0, ahead));   // (looking the way he's going, his own collar's kept out of it)
    }
}
