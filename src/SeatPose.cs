using Godot;
using System;
using System.Collections.Generic;

/// How somebody sits in a car. The poses are worked out once, when the people are loaded, from the way each of them stands, and written on the end of the picture the walks are in: so somebody sat in a car costs what a walker does.
/// All of it is measured from between his hips, facing along x, as big as he is on his feet (a car's roof is low, so Seats.cs makes him a bit smaller)
public partial class People
{
    /// the rows of each of them, from Sit on: at the wheel with it hard over to the left, half, straight, half, hard to the right; a look to the left and to the right; being driven, four ways; slumped on the wheel, slumped in the other seat; head down; shaking a fist
    public const int AtWheel = 0, LookL = 5, LookR = 6, Ride = 7, SlumpD = 11, SlumpP = 12, Duck = 13, Fist = 14, SitRows = 15;
    // the wheel he has hold of: where its middle is, how it's tilted, how big
    internal static readonly Vector3 Hub = new(7.3f, 4.4f, 0); internal static readonly Vector3 Axis = new Vector3(-1, .5f, 0).Normalized(); internal static readonly Basis Tilt = new(Axis.Cross(Vector3.Back), Axis, Vector3.Back); internal const float Rim = 2.9f;
    static readonly int[] Legs = { 7, 8, 9, 10, 11, 12, 26, 27 }, Skull = { 2, 28, 29, 30, 31 };
    void Sits(List<byte> all, ref int row, int tw)
    {
        foreach (var k in kinds) { k.Sit = row; var h = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(all.GetRange(k.Stand.Row * tw * 8, tw * 8).ToArray()).ToArray(); var stand = new Transform3D[34]; for (int b = 0; b < 34; b++) { float V(int i) => (float)h[b * 12 + i]; stand[b] = new Transform3D(new Basis(new Vector3(V(0), V(4), V(8)), new Vector3(V(1), V(5), V(9)), new Vector3(V(2), V(6), V(10))), new Vector3(V(3), V(7), V(11))); }
            for (int r = 0; r < SitRows; r++) { var m = Seated(stand, r); for (int b = 0; b < 34; b++) { var B = m[b].Basis; var o = m[b].Origin; int i = b * 12; void P(int j, float v) => h[i + j] = (Half)v; P(0, B.Column0.X); P(1, B.Column1.X); P(2, B.Column2.X); P(3, o.X); P(4, B.Column0.Y); P(5, B.Column1.Y); P(6, B.Column2.Y); P(7, o.Y); P(8, B.Column0.Z); P(9, B.Column1.Z); P(10, B.Column2.Z); P(11, o.Z); } all.AddRange(System.Runtime.InteropServices.MemoryMarshal.AsBytes<Half>(h).ToArray()); row++; } }
    }
    static void Turn(Transform3D[] m, int[] bones, Vector3 at, Vector3 axis, float a) { var b = new Basis(axis.Normalized(), a); var t = new Transform3D(b, at - b * at); foreach (int i in bones) m[i] = t * m[i]; }
    static readonly int[] Top = Rest(true), Trunk = Rest(false); static int[] Rest(bool pel) { var l = new List<int>(); for (int i = 0; i < 34; i++) if (Array.IndexOf(Legs, i) < 0 && (pel || i is not (0 or 32 or 33))) l.Add(i); return l.ToArray(); }
    static Transform3D[] Seated(Transform3D[] stand, int row)
    {
        var m = (Transform3D[])stand.Clone(); var hip = (Rag.Joint(m, Rag.ThL, Rag.HL) + Rag.Joint(m, Rag.ThR, Rag.HR)) / 2; hip = new Vector3(hip.X, hip.Y, 0); for (int i = 0; i < 34; i++) m[i] = new Transform3D(Basis.Identity, -hip) * m[i];
        bool drives = row < Ride || row is SlumpD or Fist; int p = row - Ride; float back = row switch { SlumpD => -.62f, SlumpP => -.2f, Duck => -.75f, Fist => -.05f, _ => drives ? .1f : .2f }, steer = row <= 4 ? (row - 2) / 2f : 0;
        // sat back, with a bend in the middle of him; and his legs out in front
        Turn(m, Top, Vector3.Zero, Vector3.Back, back * .6f + .08f); Turn(m, Trunk, m[Rag.Abd] * new Vector3(0, 1.08f, 0), Vector3.Back, back * .4f - .12f);
        foreach (int s in new[] { -1, 1 }) { int r = s > 0 ? 1 : 0; int[] leg = r == 1 ? new[] { 8, 10, 12, 27 } : new[] { 7, 9, 11, 26 }, shin = { leg[1], leg[2], leg[3] }; float wide = !drives && p == 2 ? .02f : .13f; Turn(m, leg, Rag.Joint(m, leg[0], r == 1 ? Rag.HR : Rag.HL), Vector3.Back, 1.42f + (s < 0 ? .06f : 0)); Turn(m, leg, Rag.Joint(m, leg[0], r == 1 ? Rag.HR : Rag.HL), Vector3.Up, -s * wide); Turn(m, shin, Rag.Joint(m, leg[0], r == 1 ? Rag.HR : Rag.HL) + (m[leg[0]].Basis * new Vector3(0, -.415f, 0)), Vector3.Back, -1.0f + (s > 0 && drives ? .12f : 0)); }
        { var at = m[0] * new Vector3(0, .93f, 0); Turn(m, new[] { 32 }, at, Vector3.Back, 1.28f); Turn(m, new[] { 33 }, at, Vector3.Back, .62f); }   // (the skirts of a coat, before and behind)
        // which way his head is
        float yaw = row switch { LookL => .75f, LookR => -.75f, SlumpD => .5f, SlumpP => .9f, _ => 0 } - steer * .3f, nod = -back + .04f, tip = row switch { SlumpP => -.55f, SlumpD => .1f, _ => steer * .06f }; if (!drives) { yaw = p switch { 0 => .1f, 1 => .85f, 2 => -.6f, 3 => -.35f, _ => yaw }; if (p == 0) nod -= .12f; } if (row == SlumpD) nod = -.5f; if (row == SlumpP) { nod = -.75f; Turn(m, Trunk, Vector3.Zero, Vector3.Right, -.2f); } if (row == Duck) nod = -.35f; if (row is LookL or LookR) Turn(m, Trunk, Vector3.Zero, Vector3.Up, yaw * .16f); if (steer != 0) Turn(m, Trunk, Vector3.Zero, Vector3.Right, steer * -.05f);
        var neck = m[Rag.Neck] * new Vector3(-.024f, 1.475f, 0); int[] all = { Rag.Neck, Skull[0], Skull[1], Skull[2], Skull[3], Skull[4] }; Turn(m, all, neck, Vector3.Back, nod * .5f); var skull = m[Rag.Head] * new Vector3(-.012f, 1.545f, 0); Turn(m, Skull, skull, Vector3.Back, nod * .5f); Turn(m, all, neck, Vector3.Up, yaw * .35f); skull = m[Rag.Head] * new Vector3(-.012f, 1.545f, 0); Turn(m, Skull, skull, Vector3.Up, yaw * .65f); Turn(m, Skull, skull, Vector3.Right, tip);
        // and his hands
        void Hand(bool right, Vector3 to, Vector3 pole, float fist) { Rag.Reach(m, right, to, pole); Rag.Fist(m, right, fist); }
        foreach (int s in new[] { -1, 1 })
        {
            bool right = s > 0; var knee = new Vector3(5.2f, 1.9f, s * 1.9f);
            if (row == SlumpD) Hand(right, right ? Hub + new Vector3(-2.2f, -2.8f, 3.4f) : Hub + Tilt.X * Rim * .8f + new Vector3(.4f, .6f, -1.6f), new(-.3f, -.8f, s * .4f), .3f);
            else if (row == SlumpP) Hand(right, new(3.2f, .4f, s * 2.6f), new(-.5f, -1, s * .15f), .2f);
            else if (row == Duck) Hand(right, m[Rag.Head] * new Vector3(-.02f, 1.7f, s * .06f), new(.6f, -.6f, s), .25f);
            else if (row == Fist && right) Hand(true, new(6.5f, 11.5f, 3.2f), new(0, -1, .7f), 1);
            else if (drives) { float a = s * 1.15f + steer * 1.05f; var on = Tilt.X * MathF.Cos(a) + Tilt.Z * MathF.Sin(a); Hand(right, Hub + on * (Rim + .25f) + new Vector3(-1.15f, .15f, 0), new(-.25f, -1, s * .55f), .85f); }
            else if (p == 1 && !right) Hand(false, new(3.1f, 5.4f, -3.4f), new(0, -1, -.55f), .4f);                       // an elbow on the door
            else if (p == 2) Hand(right, new(3.4f, right ? 4.4f : 5.2f, -s * 1.6f), new(-.1f, -1, s * .9f), .4f);        // arms folded
            else if (p == 3 && right) Hand(true, new(6.6f, 7.6f, 2.6f), new(-.1f, -1, .5f), .15f);                       // telling whoever's driving something
            else Hand(right, knee + new Vector3(0, .5f, 0), new(-.35f, -1, s * .5f), .3f);
        }
        m[Rag.Prop] = new Transform3D(new Basis(Vector3.Zero, Vector3.Zero, Vector3.Zero), Vector3.Zero);   // (handbags, phones and cups of tea go by the seat)
        return m;
    }
    /// where all his bones are in one of those; or standing, facing along x
    public Transform3D[] Pose(int kind, int row) => BonesAt(kinds[kind].Sit + row); public Transform3D[] Stood(int kind) => BonesAt(kinds[kind].Stand.Row);
    Transform3D[] BonesAt(int row)
    {
        var o = new Transform3D[34]; int at = row * TW * 4; for (int b = 0; b < 34; b++, at += 12) { float V(int i) => (float)half[at + i]; o[b] = new Transform3D(new Basis(new Vector3(V(0), V(4), V(8)), new Vector3(V(1), V(5), V(9)), new Vector3(V(2), V(6), V(10))), new Vector3(V(3), V(7), V(11))); } o[Rag.Prop] = o[Rag.HaR]; return o;
    }
    
    public partial class Body
    {
        /// sat down: a and b are rows (a: from the first of n, u of the way along them), mix how much of b. Tells the card only when it has changed
        public void Sit(int a, int n, float u, int b, float mix)
        {
            var A = new Vector4(K.Sit + a, n, u, 0); var B = new Vector4(K.Sit + b, 1, 0, mix); if (A.IsEqualApprox(la) && B.IsEqualApprox(lb)) return; Drop(); la = A; lb = B; foreach (var m in M) if (m != null) { m.SetInstanceShaderParameter(clipA, A); m.SetInstanceShaderParameter(clipB, B); }
        }
        /// somebody else altogether, in the same shoes
        public void Become(int kind) { if (kind == Kind) return; Kind = kind; bool was = K.Green; K = Of.kinds[kind]; for (int i = 0; i < 3; i++) if (M[i] != null) { M[i].Mesh = K.Lod[i]; if (was != K.Green) M[i].SetInstanceShaderParameter(forceN, K.Green ? 1f : 0f); } la = lb = default; }
        // for sitting in a car: seen through glass, so the plainer shapes do from nearer; no shadow but the car's
        internal void InCar(float far, float k = 1) { float[] at = Kind == 0 ? new[] { 0, far, far, far } : new[] { 0, 9 * k, 30 * k, far }; for (int i = 0; i < 3; i++) if (M[i] != null) { M[i].Visible = i == 0 || Kind != 0; M[i].VisibilityRangeBegin = at[i]; M[i].VisibilityRangeEnd = at[i + 1]; M[i].CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; M[i].SetInstanceShaderParameter("sat", 1f); } }
    }
}
