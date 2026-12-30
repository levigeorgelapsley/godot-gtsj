using System;

public struct Pedals { public bool Up, Down, Hand, Boost; public double Steer, UpAmt, DownAmt, Quick; }

/// updateCar from the browser game's index.html, in the same order and with the same numbers. Change it there and here together
public class CarSim
{
    public double Brakes = 1, Drain = 1; // (what has been done to it: Tune.cs)
    public double X, Y, Angle, Speed, Vx, Vy, Steer, Slope, Boost = 0.6, Turbo, DriftT, Shake, MaxSpeed = 625, Accel = 250, Turn = 2.05, Mass = 1, Len = 68, Wid = 34, R = 22, Off, Hold; public bool Player, Braking, Boosting, Gas, OffRoad; /// told of every knock: where, what sort, how loud, and how long till the next may be heard
    public static Action<double, double, string, double, double> Knock; public Feel F; /// told now and then while one is going through a hedge: where, how high it is, and who
    public static Action<double, double, double, CarSim> Brush; double stride, leafy;
    static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
    public static double WrapA(double a) { while (a > Math.PI) a -= Math.PI * 2; while (a < -Math.PI) a += Math.PI * 2; return a; }
    /// which level of the bridge it's on (Levels.cs)
    public readonly Feel.Hold Lev = new(); public double High => Lev.At(F, X, Y);
    public void Step(in Pedals p, double dt)
    {
        using var _ = Feel.From(High); bool onRoad = F.OnRoad(X, Y); OffRoad = !onRoad; Gas = p.Up || p.Down && Speed < 5; Boosting = p.Boost && Boost > 0.02 && p.Up; Braking = p.Down && Speed > 10; if (Boosting) Boost = Math.Max(0, Boost - 0.38 * Drain * dt); else Boost = Math.Min(1, Boost + 0.035 * dt); if (Turbo > 0) Turbo -= dt;
        if (Player) { bool sliding = p.Hand && Math.Abs(Speed) > 190 && Math.Abs(p.Steer) > 0.3; if (sliding) DriftT += dt; else if (!p.Hand) { if (DriftT > 0.7) Turbo = DriftT > 1.4 ? 1.1 : 0.6; DriftT = 0; } }
        double ca0 = Math.Cos(Angle), sa0 = Math.Sin(Angle), wb = Len * 0.32; Slope = (F.Ground(X + ca0 * wb, Y + sa0 * wb) - F.Ground(X - ca0 * wb, Y - sa0 * wb)) / (2 * wb);
        double maxSp = MaxSpeed * (onRoad ? 1 : Off > 0 ? Off : 0.5) * (Boosting ? 1.45 : 1) * (Turbo > 0 ? 1.2 : 1) * Clamp(1 - Slope * 1.4, 0.88, 1.1);
        if (Turbo > 0 && p.Up) Speed += 350 * dt;
        if (p.Up && (p.UpAmt >= 1 || Speed < maxSp * Math.Max(0.25, p.UpAmt))) Speed += Accel * (Boosting ? 1.8 : 1) * (0.35 + 0.65 * p.UpAmt) * dt;
        else if (p.Down) Speed -= (Speed > 0 ? 450 * Brakes : Accel * 0.6) * (0.25 + 0.75 * p.DownAmt) * dt;
        else Speed -= Math.Sign(Speed) * Math.Min(Math.Abs(Speed), 130 * dt);
        if (Math.Abs(Speed) > 5 || Math.Abs(Slope) > 0.06) Speed -= 260 * Slope * dt;
        if (Speed > maxSp) Speed += (maxSp - Speed) * Math.Min(1, 2.5 * dt); if (Speed < -maxSp * 0.35) Speed = -maxSp * 0.35;
        if (Player)
        {
            bool back = Math.Abs(p.Steer) < Math.Abs(Steer) || p.Steer * Steer < 0; double sp01 = Clamp(Math.Abs(Speed) / MaxSpeed, 0, 1), rate = back ? 4 : (1.5 - 0.45 * sp01) * (1 + p.Quick), want = Clamp(p.Steer - Steer, -rate * dt, rate * dt);
            Steer += want * (back ? 1 : 0.55 + 0.45 * (1 - Math.Abs(Steer)));
        }
        else Steer += (p.Steer - Steer) * Math.Min(1, 12 * dt);
        double turnF = Math.Min(1, Math.Abs(Speed) / 110) * (Speed < 0 ? -1 : 1), eff = Steer, soft = 1; if (Player) { double s = Clamp(Math.Abs(Speed) / MaxSpeed, 0, 1); soft = 1 - 0.45 * s * s; eff = Steer * (0.5 + 0.5 * Math.Abs(Steer)); }
        Angle += eff * Turn * turnF * soft * dt * (p.Hand ? Player ? 1.45 : 1.5 : 1);
        double hx = Math.Cos(Angle), hy = Math.Sin(Angle), grip = p.Hand ? Player ? 2.4 : 1.3 : (onRoad ? 7.5 : 3.5) * (Hold > 0 ? Hold : 1), g = Math.Min(1, grip * dt);
        Vx += (hx * Speed - Vx) * g; Vy += (hy * Speed - Vy) * g; if (p.Hand) Speed *= 1 - (Player ? 0.3 : 0.7) * dt; Shake = Math.Max(0, Shake - dt * 40);
        // (never further in one go than half the thickness of him: at a slow frame rate he'd be out the far side of a fence before it was looked at)
        int go = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(Vx * Vx + Vy * Vy) * dt / 12)); stride = Math.Sqrt(Vx * Vx + Vy * Vy) * dt / go; for (int k = 0; k < go; k++) { X += Vx * dt / go; Y += Vy * dt / go; if (Len > 90 && !OneRound) Along(); else Round(); }
    }
    void Round()
    {
        foreach (var b in F.BoxesBy(X, Y)) Hit(b); foreach (var t in F.TreesBy(X, Y)) { double dx = X - t.X, dy = Y - t.Y, d = Math.Sqrt(dx * dx + dy * dy), m = t.Trunk + R; if (d < m && d > 0.01) { X = t.X + dx / d * m; Y = t.Y + dy / d * m; Bounce(dx / d, dy / d); } } Low();
    }
    // a long one is three round ones in a row: each is put right by itself, and whichever end was pushed turns the whole of it
    public static bool OneRound;   // (--oneround: as if it were short, to see what the three are for)
    void Along()
    {
        double r = R; R = Math.Min(R, Wid / 2 + 2); double far = Len / 2 - R; foreach (double at in new[] { 0, far, -far })
        {
            double ca = Math.Cos(Angle), sa = Math.Sin(Angle), x0 = X, y0 = Y; X += ca * at; Y += sa * at; double x1 = X, y1 = Y; foreach (var b in F.BoxesBy(X, Y)) Hit(b); foreach (var t in F.TreesBy(X, Y)) { double dx = X - t.X, dy = Y - t.Y, d = Math.Sqrt(dx * dx + dy * dy), m = t.Trunk + R; if (d < m && d > 0.01) { X = t.X + dx / d * m; Y = t.Y + dy / d * m; Bounce(dx / d, dy / d); } } Low();
            double mx = X - x1, my = Y - y1; if (at != 0) { double side = -mx * sa + my * ca; Angle += Clamp(side / at, -.06, .06); } X = x0 + mx; Y = y0 + my;
        }
        R = r;
    }
    // a wall, a fence or a hedge. A hedge doesn't stop him: he goes through it, and it takes about a quarter off him, by how far he goes in it and not how long he's at it, so nobody is ever held in one
    void Low() { bool hedge = false; foreach (int i in F.LowsBy(X, Y)) { ref readonly var l = ref F.LowNo(i); double d = l.Far(X, Y, out double qx, out double qy), m = R + l.Half; if (d >= m) continue; if (l.T == 1) { if (!hedge) { hedge = true; Through(qx, qy, l.H); } continue; } double nx, ny; if (d > .01) { nx = (X - qx) / d; ny = (Y - qy) / d; } else { double v = Math.Sqrt(Vx * Vx + Vy * Vy); (nx, ny) = v > 1 ? (-Vx / v, -Vy / v) : (-Math.Cos(Angle), -Math.Sin(Angle)); } X = qx + nx * m; Y = qy + ny * m; Bounce(nx, ny); } }
    void Through(double x, double y, double h) { double k = Math.Exp(-stride * (Len > 90 && !OneRound ? .0018 : .0055)); Vx *= k; Vy *= k; Speed *= k; if ((leafy += stride) > 9) { leafy = 0; Brush?.Invoke(x, y, h, this); } }
    void Hit(in Feel.Box b)
    {
        double ddx = X - b.X, ddy = Y - b.Y, reach = (b.W + b.H) / 2 + 40; if (Math.Abs(ddx) > reach || Math.Abs(ddy) > reach) return; double ca = Math.Cos(b.A), sa = Math.Sin(b.A), hw = b.W / 2, hh = b.H / 2, lx = ddx * ca + ddy * sa, ly = -ddx * sa + ddy * ca, qx = Clamp(lx, -hw, hw), qy = Clamp(ly, -hh, hh), ux = lx - qx, uy = ly - qy, d = Math.Sqrt(ux * ux + uy * uy); if (d >= R) return;
        if (d < 0.01) { double a0 = lx + hw, a1 = hw - lx, a2 = ly + hh, a3 = hh - ly, m = Math.Min(Math.Min(a0, a1), Math.Min(a2, a3)); ux = m == a0 ? -1 : m == a1 ? 1 : 0; uy = ux != 0 ? 0 : m == a2 ? -1 : 1; if (ux != 0) lx = ux * hw; if (uy != 0) ly = uy * hh; } else { ux /= d; uy /= d; lx = qx; ly = qy; }
        lx += ux * R; ly += uy * R; X = b.X + lx * ca - ly * sa; Y = b.Y + lx * sa + ly * ca; Bounce(ux * ca - uy * sa, ux * sa + uy * ca);
    }
    void Bounce(double nx, double ny) { double vn = Vx * nx + Vy * ny; if (vn >= 0) return; if (-vn > 60) Knock?.Invoke(X, Y, -vn > 330 ? "crash" : "bump", Clamp(-vn / 420, 0.25, 1.1), 0.12); double k = 1.5; Vx -= k * vn * nx; Vy -= k * vn * ny; Speed = (Vx * Math.Cos(Angle) + Vy * Math.Sin(Angle)) * 0.5; if (-vn > 125 && Player) Shake = Math.Min(25, -vn / 12.5); }
    // how far out the car goes that way: as round as ever in front and behind, but only as wide as it's drawn at the sides, so two can pass without touching air
    double Out(double nx, double ny) { double on = nx * Math.Cos(Angle) + ny * Math.Sin(Angle), w = Math.Min(R, Wid / 2 + 1); return Math.Sqrt(R * R * on * on + w * w * (1 - on * on)); }
    // the nearest bit of a long one's middle line to there: that's the bit that is met
    (double x, double y) Nearest(double x, double y) { double ca = Math.Cos(Angle), sa = Math.Sin(Angle), far = Len / 2 - R, u = Clamp((x - X) * ca + (y - Y) * sa, -far, far); return (X + ca * u, Y + sa * u); }
    public static void Collide(CarSim a, CarSim b)
    {
        if (a.F.ByLevels(a.X, a.Y) && a.F.Apart(a.X, a.Y, a.Lev.Z, b.X, b.Y, b.Lev.Z)) return; double dx = b.X - a.X, dy = b.Y - a.Y, m = a.R + b.R; if (a.Len > 90 || b.Len > 90) { if (Math.Abs(dx) > m + 60 || Math.Abs(dy) > m + 60) return; var p = a.Len > 90 ? a.Nearest(b.X, b.Y) : (x: a.X, y: a.Y); var q = b.Len > 90 ? b.Nearest(p.x, p.y) : (x: b.X, y: b.Y); if (a.Len > 90) p = a.Nearest(q.x, q.y); dx = q.x - p.x; dy = q.y - p.y; } if (Math.Abs(dx) > m || Math.Abs(dy) > m) return; double d = Math.Sqrt(dx * dx + dy * dy); if (d >= m || d < 0.01) return; double nx = dx / d, ny = dy / d; m = a.Out(nx, ny) + b.Out(nx, ny); if (d >= m) return; double ov = m - d, tot = a.Mass + b.Mass;
        a.X -= nx * ov * b.Mass / tot; a.Y -= ny * ov * b.Mass / tot; b.X += nx * ov * a.Mass / tot; b.Y += ny * ov * a.Mass / tot; double rv = (b.Vx - a.Vx) * nx + (b.Vy - a.Vy) * ny; if (rv >= 0) return; if (-rv > 45) Knock?.Invoke((a.X + b.X) / 2, (a.Y + b.Y) / 2, -rv > 300 ? "crash" : Math.Abs((b.Vx - a.Vx) * ny - (b.Vy - a.Vy) * nx) > -rv * 1.5 ? "scrape" : "bump", Clamp(-rv / 300, 0.25, 1), 0.16); double j = -1.3 * rv / (1 / a.Mass + 1 / b.Mass);
        a.Vx -= j * nx / a.Mass; a.Vy -= j * ny / a.Mass; b.Vx += j * nx / b.Mass; b.Vy += j * ny / b.Mass; foreach (var c in new[] { a, b }) { c.Speed = c.Vx * Math.Cos(c.Angle) + c.Vy * Math.Sin(c.Angle); if (-rv > 100 && c.Player) c.Shake = 12; }
    }
}
