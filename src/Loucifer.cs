using Godot;
using System;
using System.Collections.Generic;

/// Loucifer, who stands across the road from the cathedral in Letterkenny. He's as good as Satan, and he is never a joke: he's quiet, he's civil, and he knows everybody's name.
/// He doesn't breathe or shift his feet, and nobody ever sees him turn: look away and back, and he's facing ye. His shadow has horns on it that he hasn't. The street goes quiet near him. Nothing touches him: drive at him and he's not there.
/// Once Dezzie has done what he asked (A KINDNESS, in JobList.cs) he's seen now and again after dark, a good way off, watching, and he's gone by the time anybody gets there.
/// The pillow itself is here as well (Smothers), for either player. --lou tries it all
public partial class People
{
    readonly Dictionary<string, Kind> named = new(); readonly List<Kind> lone = new(); /// somebody there's only the one of, by name: which sort he is
    public int Named(string who) => named.TryGetValue(who, out var k) ? kinds.IndexOf(k) : -1;
    static IEnumerable<Look_> LoneLooks(int man, int priest)
    {
        // black to the ankles, and a face that has had no sun on it in a very long time
        yield return new Look_ { Is = "loucifer", Name = "man", Head = man, Top = priest, Legs = priest, TopC = Hex("#0b0a0b"), LegC = Hex("#0b0a0b"), Hair = new(.006f, .005f, .005f), Tone = new(.44f, .415f, .405f), Fat = -.45f, Tall = 1.16f, NoCollar = true, Gown = Robe.Kaftan, C1 = Hex("#0d0c0e"), C2 = Hex("#0d0c0e"), C3 = Hex("#16090a") };
    }
    /// where his eyes are on his own head, as he was made
    public Vector3[] EyesOf(int kind)
    {
        var a = (kinds[kind].Lod[0] as ArrayMesh).SurfaceGetArrays(0); var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var mt = a[(int)Mesh.ArrayType.Custom2].AsByteArray(); var o = new[] { new Vector3(-9, 0, 0), new Vector3(-9, 0, 0) }; var mid = new Vector3[2]; var n = new int[2];
        for (int i = 0; i < v.Length; i++) if (mt[i * 4 + 1] == 5) { int s = v[i].Z < 0 ? 0 : 1; mid[s] += v[i]; n[s]++; o[s].X = Math.Max(o[s].X, v[i].X); }
        for (int s = 0; s < 2; s++) if (n[s] > 0) o[s] = new Vector3(o[s].X, mid[s].Y / n[s], mid[s].Z / n[s]); return o;
    }
}

public partial class Main
{
    const string Lou = "loucifer"; Walker louW; Vector3[] louAt; MeshInstance3D louHorns; readonly MeshInstance3D[] louEyes = new MeshInstance3D[2]; double louGone, louHum, louBeat, louNextT = 90; float louQuiet = 1; bool louAway; int louSeen; readonly Random louDice = new(666);
    /// nothing anybody does touches these
    static bool Charmed(Walker w) => Young(w) || w.Who == Lou;

    /// what goes with him, wherever he's standing: a shadow with more to it than he has, and something at the back of his eyes after dark
    void LouMake()
    {
        louAt = people.EyesOf(KindOf(Lou)); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int m = 6, n = 9;
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 At(float u) => new(-.01f - .055f * MathF.Sin(u * 1.9f), 1.735f + .30f * u - .03f * u * u, s * (.062f + .105f * MathF.Sin(u * 2.5f))); int b = 0; for (int i = 0; i <= n; i++) { float u = i / (float)n, r = .030f * (1 - u) + .001f; var p = At(u); var d = (At(u + .01f) - At(u - .01f)).Normalized(); var x = d.Cross(Vector3.Right).Normalized(); var z = d.Cross(x); for (int k = 0; k < m; k++) { float a = k * MathF.Tau / m; st.AddVertex(p + (x * MathF.Cos(a) + z * MathF.Sin(a)) * r); } }
            b = s < 0 ? 0 : (n + 1) * m; for (int i = 0; i < n; i++) for (int k = 0; k < m; k++) { int p = b + i * m + k, q = b + i * m + (k + 1) % m; foreach (int j in new[] { p, q, q + m, p, q + m, p + m }) st.AddIndex(j); }
        }
        louHorns = new MeshInstance3D { Mesh = st.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, MaterialOverride = new StandardMaterial3D { CullMode = BaseMaterial3D.CullModeEnum.Disabled }, Visible = false }; root.AddChild(louHorns); GC.KeepAlive(st);
        var red = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1.0f, .10f, .03f) }; for (int i = 0; i < 2; i++) { louEyes[i] = new MeshInstance3D { Mesh = new SphereMesh { Radius = .0027f, Height = .0054f, RadialSegments = 8, Rings = 4 }, MaterialOverride = red, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; root.AddChild(louEyes[i]); }
    }
    /// him, if he's anywhere to be seen: the one across from the cathedral, or the one that has come about the job
    Walker LouNow() { if (run != null && run.Men.TryGetValue(Lou, out var q) && q.B.Root.Visible) return q; foreach (var o in leaving) if (o.Who == Lou && o.B.Root.Visible) return o; return givers.TryGetValue(Lou, out var g) && g.B.Root.Visible && g.X < 1e6 ? g : null; }
    void LouOn(double dt)
    {
        bool By(Car c) => c != null && Math.Abs(c.Sim.Speed) > 70 && Far(c.Sim.X, c.Sim.Y, louW.X, louW.Y) < 75;   // (whoever's driving it)
        if (!givers.TryGetValue(Lou, out var g)) return; louGone = Math.Max(0, louGone - dt); LouAbroad(g, dt); var w = louW = LouNow(); float want = 1; var h = Him(); if (w?.In != null && inRoom != null) h = (px, py, 0, 0, 0); if (w != null)
        {
            if (w.Mood != Mood.Calm || w.Rag != null) Mended(w); double d = Far(w.X, w.Y, h.x, h.y); bool seen = Seen(w.X, w.Y); double to = Math.Atan2(h.y - w.Y, h.x - w.X); if (!seen) { w.Face = to; if (w.In != null) w.StayFace = to; }   // (he's never seen to turn: only to have turned)
            if (w.In == null && (By(car) || By(ride) || By(pal?.Car))) { if (w == g) { louGone = 6; w.B.Root.Visible = false; w.X = w.Y = 1e7; } else Leave(w, true); LouSound(.5f); louSeen++; w = louW = null; }
            else
            {
                want = (float)Math.Clamp((d - 60) / 260, .06, 1); if ((louHum -= dt) < 0 && d < 420) { louHum = 2.4; float q = (float)Math.Clamp(1.2 - d / 420, 0, 1); Synth(Sound.Wave.Sine, 41, 40, 3.4f, .5f * q, w.X, w.Y); Synth(Sound.Wave.Sine, 43.6f, 43, 3.4f, .42f * q, w.X, w.Y); if (louDice.Next(3) == 0) Synth(Sound.Wave.Band, 900, 340, 1.3f, .035f * q, w.X, w.Y); }
            }
        }
        louQuiet += (want - louQuiet) * (float)Math.Min(1, dt * 2.5); bool on = w != null; louHorns.Visible = on; bool glow = on && (Dark || w.In != null); foreach (var e in louEyes) e.Visible = glow; if (!on) return;
        var at = w.B.Root.Position; var m = w.Pose ?? w.B.Take(); var hd = new Transform3D(m[Rag.Head].Basis, m[Rag.Head].Origin + at); louHorns.Transform = hd; for (int i = 0; i < 2; i++) louEyes[i].Transform = new Transform3D(hd.Basis, hd * (louAt[i] + new Vector3(.0005f, 0, 0)));
    }
    void LouSound(float g) { var h = Him(); if (inRoom != null) h = (px, py, 0, 0, 0); Synth(Sound.Wave.Sine, 70, 24, 1.6f, g, h.x, h.y); Synth(Sound.Wave.Band, 260, 60, 1.1f, g * .3f, h.x, h.y); }
    /// after it's done: once in a while, in the dark, he's standing somewhere down the road
    void LouAbroad(Walker g, double dt)
    {
        var h = Him(); if (louAway)
        {
            double d = Far(g.X, g.Y, h.x, h.y); bool seen = Seen(g.X, g.Y); if (seen) louStay -= dt; if (run != null || d < 130 || d > 1500 || !Dark || louStay < 0 && !seen || louStay < -9) { louAway = false; (g.StayX, g.StayY, g.StayFace) = CastAt(Lou); if (d < 130) LouSound(.35f); louGone = Math.Max(louGone, 3); g.B.Root.Visible = false; g.X = g.Y = 1e7; louNextT = 240 + louDice.NextDouble() * 300; }
            return;
        }
        if (!Did("kindness") || !Dark || run != null || indoors != null || stars > 0 || (louNextT -= dt) > 0) return; louNextT = 4; if (Far(g.StayX, g.StayY, h.x, h.y) < 2500) return; double a = (car?.Sim.Angle ?? yaw) + (louDice.NextDouble() - .5) * 2.4, r = 280 + louDice.NextDouble() * 220; var k = Kerb(h.x + Math.Cos(a) * r, h.y + Math.Sin(a) * r); double off = Far(k.x, k.y, h.x, h.y);
        if (off is < 220 or > 700 || Seen(k.x, k.y) || !Open(h.x, h.y, k.x, k.y)) return; louAway = true; louStay = 7; g.StayX = g.X = k.x; g.StayY = g.Y = k.y; g.StayFace = g.Face = Math.Atan2(h.y - k.y, h.x - k.x); g.B.Root.Visible = true; louSeen++;
    }
    double louStay;

    // ---------------------------------------------------------------- the pillow
    const double SmLong = 13; double pwK, pwWas, pwP; bool pwStep, pwHands, pwForce, pwTaken; static readonly string[] SmLet = { "...Don't stop.", "...Please.", "...Is it done? ...It isn't done.", "...Ye're very good to me." };
    /// the step of the job that it is: true once he has stopped
    bool Smothered(double dt)
    {
        var r = run; pwStep = indoors == "veils"; bool on = pwHands; pwHands = false; pwP += ((on ? 1 : 0) - pwP) * Math.Min(1, dt * 7); var v = VeilFaceAt; if (on)
        {
            pwK = Math.Min(1, pwK + dt / SmLong); double fight = pwK < .12 ? pwK / .12 * .5 : pwK < .62 ? .5 + .5 * Math.Sin((pwK - .12) / .5 * Math.PI) : Math.Max(0, 1 - (pwK - .62) / .26) * .5; VeilStruggle(fight);
            if ((louBeat -= dt) < 0) { louBeat = .62 + pwK * .75; Synth(Sound.Wave.Sine, 62, 40, .16f, .55f, px, py); Synth(Sound.Wave.Sine, 54, 36, .18f, .4f, px, py, .2); if (fight > .2) { Synth(Sound.Wave.Band, 230, 130, .5f, (float)(.16 * fight), v.x, v.y, .1); At("bump", v.x, v.y, (float)(.16 * fight), .7f); } }
        }
        else { if (pwWas > .02 && pwP > .3 && pwP < .9 && louBeat > -5 && pwK > .08) { louBeat = -9; Speak("veil", One(SmLet, louDice)); Synth(Sound.Wave.Band, 700, 1500, .7f, .22f, v.x, v.y); } if (pwP < .05) louBeat = 0; VeilCushion((float)pwP); pwK = Math.Max(0, pwK - dt / SmLong * .6); VeilStruggle(pwK > .05 ? .15 : 0); }
        pwWas = pwK; r.Bar = pwK; r.BarName = "HOLD IT THERE"; r.BarGood = true; SmSays(); if (pwK < 1) return false; pwStep = pwForce = false; VeilStruggle(0); return true;
    }
    /// him bent over with it in his hands, for as long as it's held down. Either of them can
    /// (the trigger it may be held down with is told it's been pulled, or the gun goes off as he lets go)
    bool Smothers(double dt)
    {
        if (!pwStep || run?.Now?.Kind != Do.Wait || inRoom == null || !OnHisFeet || pwHands) return false; var s = RoomSpot("veils", 0); double d = Far(s.x, s.y, px, py); if (d > 26 || meRag != null) return false; if (!(K(Key.E) || MouseHeld || Btn(JoyButton.DpadRight) || Btn(JoyButton.X) || Axis(JoyAxis.TriggerRight) > .4 || pwForce && !noKeys)) return false;
        pwHands = true; trig = true; trigOn = false; pvx = pvy = 0; aiming = lmb = false; gun.Visible = dot.Visible = false; PadLook(dt); var v = VeilFaceAt; double q = Math.Min(1, dt * 8); px += (s.x - px) * q; py += (s.y - py) * q; pface += CarSim.WrapA(Math.Atan2(v.y - py, v.x - px) - pface) * q; double g = feel.Ground(px, py); me.Show(px, py, g, pface, 0, dt); SmPose(g, (float)pwP); return true;
    }
    /// the arms: the two hands on it, and it where it's wanted
    void SmPose(double g, float k)
    {
        var v = VeilFaceAt; var f = new Vector3((float)Math.Cos(pface), 0, (float)Math.Sin(pface)); var side = new Vector3(-f.Z, 0, f.X); var m = me.Take(); float e = k * k * (3 - 2 * k); Limbs.Stoop(m, f, e * .85f, e * 3.5f, e * 2.5f); VeilCushion(e, e * (.6f + .4f * (float)veilFight)); float jig = (float)(Math.Sin(t * 23) * .25 * veilFight * e);
        var rm = roomBy["veils"]; var c = veilPillow.Transform.Origin; var at = new Vector3((float)(rm.X + c.X - px), (float)(RoomFloor + c.Y - g), (float)(rm.Y + c.Z - py)) + side * jig; foreach (int s in new[] { -1, 1 }) { Rag.Reach(m, s > 0, at + side * (s * 2.6f) + Vector3.Up * 1.3f - f * .8f, Vector3.Down * .4f + side * s); Rag.Fist(m, s > 0, .35f); }
        me.Lay(m, px, g, py);
    }
    /// what's said by the key while he's near enough
    void SmSays() { if (!pwStep || run?.Now?.Kind != Do.Wait || inRoom == null || car != null) return; var s = RoomSpot("veils", 0); double d = Far(s.x, s.y, px, py); if (d < 26) Offer("Hold the pillow over his face (hold it down)", d * .5, () => { }); }
}
