using Godot;
using System;
using System.Collections.Generic;
using Inn = Room;

/// VEIL: on his back on a mattress at Lismonaghan, among his empties, telling the ceiling about it. He's made when Dezzie comes into the room (Rooms.cs calls VeilOn) and let go of when he leaves. His shape is in VeilBody.cs, his house in VeilRoom.cs and VeilFront.cs.
/// For whatever job wants him:
///   veilMan          the man himself, and null when Dezzie isn't in there or he's gone
///   VeilMake(dead)   him put there afresh, living, or lying dead with the cushion on his face
///   VeilStruggle(k)  something's over his face: k 1 he fights it, going down to 0, when he's limp. Told again every frame, or he comes round
///   VeilDead         set it, and he's dead from then on (and it's kept: the next time there's only the mattress)
///   VeilShush(on)    not a word out of him
///   VeilCushion(...) where the cushion is, from on its chair (0) to down on his face (1); VeilFace, VeilFaceAt: where that is
/// Dezzie stands at RoomSpot("veils", 0) for it. Test: --veil (VeilTest.cs)
public partial class Main
{
    Walker veilMan; bool veilDead, veilGone, veilQuiet; double veilFight, veilFightAt = -99, veilAge, veilSayT, veilRoll, veilRollTo, veilRollT, veilGasp; int veilSaid = -1, veilLines; readonly List<int> veilBag = new(); readonly Transform3D[] veilM = new Transform3D[34]; Transform3D[] veilRest; Node3D veilPillow, veilCan; float veilDown; ShaderMaterial veilMat; readonly Random veilDice = new(36);
    /// how he puts it. Small letters: he hasn't the breath for big ones
    static readonly string[] VeilSays = {
        "i loved her", "she's dead", "need to geomax mann", "she took the good kettle. then she died. in that order", "the cat left as well. and the cat wasn't even dead", "i'd get up, only there's nothin' up there", "that's me last can. ...no it isn't", "i'm not cryin'. it's the damp",
        "the doctor says it's the drink. the drink says it's the doctor", "i texted her again. still dead", "i could've been somebody. i was nearly a plasterer", "is that you, love? ...no. it's the fridge", "i've the one good eye and it's seen enough", "nobody rings. well. the credit union rings", "even the telly's lookin' at me funny",
        "if i go, tell the cans i'm sorry", "she said i'd never change. i showed her", "i had a dream i got up. woke up exhausted", "i was happy once. it was a tuesday. it rained", "don't look at me. ...are ye lookin' at me? i can't tell from here", "her ma says it wasn't my fault. she says it every time. like a question", "i'm goin' to the gym monday. which monday, they says. ah now", "i put her picture to the wall. now the wall's lookin' at me" };
    void VeilKeep() => keeps["veil"] = (() => veilDead ? "dead" : "alive", s => { veilDead = veilGone = s == "dead"; if (veilMan != null) VeilOff(); });
    public bool VeilDead { get => veilDead; set { if (value == veilDead) return; veilDead = value; veilGone = false; if (value) { VeilShush(false); if (veilMan != null) { chats.RemoveAll(c => c.W == veilMan); veilFight = 0; } } } }
    void VeilShush(bool on) { veilQuiet = on; if (on && veilMan != null) chats.RemoveAll(c => c.W == veilMan); veilSayT = Math.Max(veilSayT, 3); }
    void VeilStruggle(double k) { veilFight = Math.Clamp(k, 0, 1); veilFightAt = t; }
    /// where his face is, in the room's own measure (which is the cushion's too): the middle of it, y out of it, x up it towards his crown
    Transform3D VeilFace { get { var m = veilMan != null ? veilM : VeilLie(); var h = m[Rag.Head]; var at = h * new Vector3(.105f, 1.625f, 0); var up = (h.Basis * Vector3.Right).Normalized(); var crown = (h.Basis * Vector3.Up).Normalized(); return new Transform3D(new Basis(crown, up, crown.Cross(up)), at + VeilBed); } }
    /// and out in the world: x, y as anybody's are, and h how high up
    (double x, double y, double h) VeilFaceAt { get { var r = roomBy["veils"]; var p = VeilFace.Origin; return (r.X + p.X, r.Y + p.Z, RoomFloor + p.Y); } }
    /// where his bones are measured from: under his hips, on the floor
    static readonly Vector3 VeilBed = new(Inn.VeilHeadX + 12, 0, Inn.VeilHeadZ);
    /// the cushion: 0 on its chair, 1 down on his face. press: how hard, 0 to 1
    void VeilCushion(float k, float press = 0)
    {
        veilDown = Math.Clamp(k, 0, 1); if (veilPillow == null) return; var a = Inn.CushionAt; var f = VeilFace; var b = new Transform3D(f.Basis, f.Origin + f.Basis.Y * (1.0f - press * .7f)); float u = Mathf.SmoothStep(0, 1, veilDown); var q = a.Basis.Orthonormalized().GetRotationQuaternion().Slerp(b.Basis.Orthonormalized().GetRotationQuaternion(), u);
        veilPillow.Transform = new Transform3D(new Basis(q) * Basis.FromScale(new Vector3(1 + press * .05f, 1 - press * .25f, 1 + press * .05f)), a.Origin.Lerp(b.Origin, u) + Vector3.Up * (5 * MathF.Sin(MathF.PI * u))); veilPillow.Visible = true;
    }
    void VeilMake(bool dead)
    {
        if (inRoom?.Id != "veils") return; VeilOff(); VeilThings(); if (dead) { if (!veilDead) VeilDead = true; veilGone = false; }
        var r = inRoom; double x = r.X + VeilBed.X - 6, y = r.Y + VeilBed.Z; veilMan = Stand(people.Veil(), x, y, 0); var w = veilMan; w.In = "veils"; w.Who = "VEIL"; w.Hard = true; veilAge = veilDice.NextDouble() * 9; veilSayT = 2.2; veilRoll = veilRollTo = 0; veilRollT = 4; veilFight = 0; veilFightAt = -99; VeilLies(w, 0); VeilCushion(dead ? 1 : 0, dead ? .55f : 0); veilCan.Visible = !dead;
    }
    void VeilOff() { if (veilMan == null) return; var w = veilMan; veilMan = null; chats.RemoveAll(c => c.W == w); folk.Remove(w); w.B.Free(); if (veilCan != null) veilCan.Visible = false; }
    /// every frame (Rooms.cs)
    void VeilOn(double dt)
    {
        if (inRoom?.Id != "veils") { if (veilMan != null) VeilOff(); if (veilDead) veilGone = true; veilQuiet = false; return; }
        VeilThings(); if (veilMan == null) { if (!veilGone) VeilMake(veilDead); else { VeilCushion(0); veilCan.Visible = false; } }
        // the telly jumps about, and the candle does
        for (int i = 0; i < inRoom.Lamps.Count && i < lamps.Count; i++) { float e = inRoom.Lamps[i].E; if (i == 0) lamps[i].LightEnergy = e * (.72f + .28f * MathF.Sin((float)t * 9 + 2 * MathF.Sin((float)t * 3.7f))); else if (i == 1) lamps[i].LightEnergy = e * (.8f + .2f * MathF.Sin((float)t * 2.3f) * MathF.Sin((float)t * 5.9f)); }
    }
    // what's in there that isn't nailed down
    void VeilThings()
    {
        if (veilPillow != null) return; var (node, mat) = insideOf["veils"]; veilMat = (ShaderMaterial)mat.Duplicate(); veilMat.SetShaderParameter("box", new Vector4(1e4f, 1e4f, 1e4f, 1)); MeshInstance3D Thing(Action<Kit> make) { var k = new Kit(); make(k); var n = new MeshInstance3D { Mesh = k.Mesh(), MaterialOverride = veilMat }; node.AddChild(n); return n; } veilPillow = Thing(Inn.Cushion); veilCan = Thing(Inn.OneCan); veilCan.Visible = false;
    }
    // ---------------------------------------------------------------- how he lies
    // on his back with his head along -x, measured from under his hips. Worked out once; what moves of him moves from this
    Transform3D[] VeilLie()
    {
        if (veilRest != null) return veilRest; var m = people.Stood(people.Veil()); var back = Vector3.Back; var h = Limbs.Hip(m); var flat = new Basis(back, Mathf.Pi / 2); Limbs.All(m, new Transform3D(flat, -(flat * h)), m); Limbs.Shift(m, new Vector3(0, Inn.BedTop + 2.15f, 0)); var hip = Limbs.Hip(m);
        Limbs.Turn(m, Limbs.Top, m[Rag.Abd] * new Vector3(0, 1.0f, 0), back, -.17f); Limbs.Turn(m, Limbs.Skull, m[Rag.Neck] * new Vector3(-.024f, 1.475f, 0), back, -.20f);
        float y = Inn.BedTop; Rag.Leg(m, false, new Vector3(15.5f, y + 1.5f, -4.6f), new Vector3(0, 1, -.5f)); Rag.Leg(m, true, new Vector3(9.4f, y + 1.3f, 3.1f), new Vector3(0, 1, .28f)); foreach (bool right in new[] { false, true }) Limbs.Turn(m, right ? new[] { Rag.FtR, 27 } : new[] { Rag.FtL, 26 }, Limbs.Ankle(m, right), right ? back : Vector3.Right, right ? -1.1f : -.5f);
        Rag.Reach(m, false, new Vector3(-13, y + 1.1f, -10.4f), new Vector3(.3f, -.4f, -1)); Rag.Reach(m, true, new Vector3(-3.4f, hip.Y + 5.0f, 2.6f), new Vector3(.1f, -.5f, 1)); Rag.Fist(m, true, .62f); Rag.Fist(m, false, .25f); return veilRest = m;
    }
    static readonly int[] VeilHandR = { 19, 21, 23, 25, 13 }, VeilHandL = { 18, 20, 22, 24 };
    /// him, for this frame (RoomFolk.cs). Nothing anybody does to him in there gets him up, or hurts him but the one thing
    bool VeilLies(Walker w, double dt)
    {
        w.Mood = Mood.Calm; w.Life = 100; w.Hit = w.Lit = w.HandsUp = 0; w.Rag = null; w.Rising = null; w.Speed = 0; w.X = w.StayX; w.Y = w.StayY; veilAge += dt; var rest = VeilLie(); var m = veilM; Array.Copy(rest, m, 34); var back = Vector3.Back; double fight = veilDead ? 0 : t - veilFightAt < .25 ? veilFight : 0; bool held = !veilDead && t - veilFightAt < .25; float k = (float)fight, a = (float)veilAge;
        // his head goes over to the one side and the other, and back
        if (!veilDead) { veilRollT -= dt; if (veilRollT < 0) { veilRollT = 3 + veilDice.NextDouble() * 5; veilRollTo = veilDice.Next(3) switch { 0 => .08, 1 => .5, _ => .3 }; } veilRoll += ((held ? .08 + .45 * k * Math.Sin(a * 7.1) : veilRollTo) - veilRoll) * Math.Min(1, dt * (held ? 9 : 1.1)); } else veilRoll += (.16 - veilRoll) * Math.Min(1, dt * 2);
        Limbs.Turn(m, Limbs.Skull, m[Rag.Neck] * new Vector3(-.03f, 1.50f, 0), m[Rag.Head].Basis * Vector3.Up, (float)-veilRoll);
        // breathing: his belly goes up and down with it, and what's on his belly
        float breath = veilDead ? -.35f : held ? MathF.Sin(a * (4 + 7 * k)) * (.25f + .75f * k) : Mathf.Pow(.5f + .5f * MathF.Sin(a * 1.75f), 1.4f) * 1.5f - .5f, rise = breath * (veilDead ? .02f : .055f); foreach (int b in new[] { Rag.Abd, Rag.Pel, 1 }) { float s = b == Rag.Abd ? rise : rise * (b == 1 ? .45f : .35f); var p = m[b] * new Vector3(-.10f, Rag.PivotOf(b).Y, 0); var n = (m[b].Basis * Vector3.Right).Normalized(); var z = new Basis(new Vector3(1 + n.X * n.X * s, n.Y * n.X * s, n.Z * n.X * s), new Vector3(n.X * n.Y * s, 1 + n.Y * n.Y * s, n.Z * n.Y * s), new Vector3(n.X * n.Z * s, n.Y * n.Z * s, 1 + n.Z * n.Z * s)); m[b] = new Transform3D(z, p - z * p) * m[b]; }
        float up = rise * 7.5f; var face = m[Rag.Head] * new Vector3(.16f, 1.62f, 0);
        // the hand with the can in it goes with his belly. With something over his face, both of them come up and paw at it, and his feet go
        Vector3 Joint(bool right) => Rag.Joint(rest, right ? Rag.FoR : Rag.FoL, right ? Rag.WR : Rag.WL); float paw = held ? Mathf.SmoothStep(0, 1, Math.Min(1, k * 2.4f)) : 0, drop = veilDead ? 1 : held ? 1 - Mathf.SmoothStep(0, 1, Math.Min(1, k * 4)) : 0;
        foreach (bool right in new[] { false, true })
        {
            float s = right ? 1 : -1, ph = right ? 0 : 2.1f; var at = Joint(right) + (right ? Vector3.Up * up : Vector3.Zero); if (right && drop > 0) at = at.Lerp(new Vector3(-3.5f, Inn.BedTop + 1.0f, 8.6f), drop); if (paw > 0) at = at.Lerp(face + new Vector3(2.4f + 1.5f * MathF.Sin(a * 9.3f + ph), 1.3f + 1.6f * MathF.Sin(a * 7.7f + ph * 2) * k, s * (3.1f + 1.3f * MathF.Sin(a * 6.1f + ph))), paw);
            if (right || paw > 0) Rag.Reach(m, right, at, new Vector3(.3f, paw > .5f ? .2f : -.5f, s)); if (paw > 0) { Rag.Fist(m, right, .35f + .45f * (.5f + .5f * MathF.Sin(a * 8 + ph)) * paw); } else if (right && drop > .5f) Rag.Fist(m, true, .2f);
            if (k > 0) { var foot = Limbs.Ankle(rest, right) + new Vector3(-2.2f + 2.6f * MathF.Sin(a * 8.3f + ph * 1.5f), 1.2f + 1.9f * MathF.Sin(a * 8.3f + ph * 1.5f + 1.3f), s * .5f * MathF.Sin(a * 5)) * k; var was = Limbs.Ankle(m, right); Rag.Leg(m, right, foot, new Vector3(0, 1, s * .35f)); } else if (right && veilDead) Rag.Leg(m, true, new Vector3(14.6f, Inn.BedTop + 1.3f, 4.2f), new Vector3(0, 1, 1.4f));
        }
        var r = roomBy["veils"]; w.B.Lay(m, r.X + VeilBed.X, RoomFloor, r.Y + VeilBed.Z); people.VeilLook(w.B, held || veilDead ? 0 : (float)(.16 * Math.Sin(a * .6) + veilRoll * .2), veilDead);
        if (veilCan != null) { bool has = !veilDead && paw < .2f && drop < .1f; veilCan.Visible = has; if (has) { var hand = m[Rag.HaR]; var o = hand * new Vector3(.045f, .79f, .2f); veilCan.Transform = new Transform3D(new Basis(Vector3.Back, .10f) * new Basis(Vector3.Right, .12f), o + VeilBed + new Vector3(0, -1.2f, -.1f)); } }
        if (veilDead) { VeilCushion(1, .55f); return true; }
        // and what he has to say for himself
        veilSayT -= dt; if (held) { veilSayT = Math.Max(veilSayT, 4); veilGasp -= dt; if (k > .15f && veilGasp < 0) { veilGasp = 1.5 + veilDice.NextDouble(); if (!veilQuiet) Chat(w, k > .7 ? "MMMPH" : k > .4 ? "mmph... mmf" : "mm", 1); } }
        else if (veilSayT < 0 && !veilQuiet && talk.Count == 0) { var s = VeilNext(); Chat(w, s, Takes(s) + .8); veilSayT = Math.Max(Takes(s) + 2, 6 + veilDice.NextDouble() * 4); veilLines++; }
        return true;
    }
    // all of them gone through before any's said again, and never the one just said
    string VeilNext() { if (veilBag.Count == 0) { for (int i = 0; i < VeilSays.Length; i++) veilBag.Add(i); for (int i = veilBag.Count - 1; i > 0; i--) { int j = veilDice.Next(i + 1); (veilBag[i], veilBag[j]) = (veilBag[j], veilBag[i]); } if (veilSaid < 0) { veilBag.Remove(0); veilBag.Add(0); } else if (veilBag[^1] == veilSaid) (veilBag[0], veilBag[^1]) = (veilBag[^1], veilBag[0]); } int n = veilBag[^1]; veilBag.RemoveAt(veilBag.Count - 1); veilSaid = n; return VeilSays[n]; }
}
