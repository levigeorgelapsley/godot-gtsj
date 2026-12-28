using Godot;
using System;

/// Bodies moved by hand from one way of standing to another without a limb coming out at the seams: every bone turns from the one it hangs on. Jack.cs (in and out of cars) and Rise.cs (up off the ground) are what it's for
public static class Limbs
{
    // what each bone hangs on, and the order to work them out in
    static readonly int[] On = { -1, 14, 15, 16, 17, 3, 4, 0, 0, 7, 8, 9, 10, 19, 0, 1, 1, 1, 5, 6, 18, 19, 20, 21, 18, 19, 11, 12, 2, 2, 2, 2, 0, 0 }, Order = { 0, 32, 33, 14, 1, 15, 2, 28, 29, 30, 31, 16, 17, 3, 4, 5, 6, 18, 19, 13, 20, 21, 22, 23, 24, 25, 7, 8, 9, 10, 11, 12, 26, 27 };
    /// everything above the hips; and the neck and head
    public static readonly int[] Top = { 14, 1, 15, 2, 28, 29, 30, 31, 16, 17, 3, 4, 5, 6, 18, 19, 13, 20, 21, 22, 23, 24, 25 }, Skull = { 15, 2, 28, 29, 30, 31 };
    // which lot a bone goes with: 0 hips, 1 back and head, 2 3 the legs (left, right), 4 5 the arms
    static int Lot(int b) => b switch { 0 or 32 or 33 => 0, 7 or 9 or 11 or 26 => 2, 8 or 10 or 12 or 27 => 3, 16 or 3 or 5 or 18 or 20 or 22 or 24 => 4, 17 or 4 or 6 or 19 or 21 or 23 or 25 or 13 => 5, _ => 1 };
    static Quaternion Q(in Transform3D t) => t.Basis.Orthonormalized().GetRotationQuaternion();
    /// where his hips turn, in m
    public static Vector3 Hip(Transform3D[] m) => m[0] * Rag.PivotOf(0);
    /// from a to b, so much of each lot of him (k: six of them), with his hips at hip. Both measured from the same place
    public static void Mix(Transform3D[] a, Transform3D[] b, ReadOnlySpan<float> k, Vector3 hip, Transform3D[] into)
    {
        Span<Quaternion> qa = stackalloc Quaternion[34], qb = stackalloc Quaternion[34], q = stackalloc Quaternion[34]; Span<Vector3> pa = stackalloc Vector3[34], pb = stackalloc Vector3[34], p = stackalloc Vector3[34];
        float sa = a[0].Basis.Column1.Length(), sb = b[0].Basis.Column1.Length(), s = sa + (sb - sa) * k[0];
        foreach (int i in Order)
        {
            // (what's in his hand may be there in the one and not in the other: it goes by the hand)
            int o = On[i]; bool none = a[i].Basis.Column1.LengthSquared() < 1 || b[i].Basis.Column1.LengthSquared() < 1; var v = Rag.PivotOf(i); qa[i] = none ? qa[Math.Max(0, o)] : Q(a[i]); qb[i] = none ? qb[Math.Max(0, o)] : Q(b[i]); pa[i] = none ? a[Math.Max(0, o)] * v : a[i] * v; pb[i] = none ? b[Math.Max(0, o)] * v : b[i] * v; float u = k[Lot(i)];
            if (o < 0) { q[i] = qa[i].Slerp(qb[i], u); p[i] = hip; }
            else { q[i] = (q[o] * (qa[o].Inverse() * qa[i]).Normalized().Slerp((qb[o].Inverse() * qb[i]).Normalized(), u)).Normalized(); p[i] = p[o] + q[o] * ((qa[o].Inverse() * (pa[i] - pa[o]) / sa).Lerp(qb[o].Inverse() * (pb[i] - pb[o]) / sb, u) * s); }
            float z = !none ? s : a[i].Basis.Column1.LengthSquared() < 1 ? b[i].Basis.Column1.LengthSquared() < 1 ? 0 : s * u : s * (1 - u); var r = new Basis(q[i]).Scaled(Vector3.One * z); into[i] = new Transform3D(r, p[i] - r * v);
        }
    }
    public static void Shift(Transform3D[] m, Vector3 by) { for (int i = 0; i < 34; i++) m[i].Origin += by; }
    public static void All(Transform3D[] m, in Transform3D by, Transform3D[] into) { for (int i = 0; i < 34; i++) into[i] = by * m[i]; }
    public static void Turn(Transform3D[] m, int[] bones, Vector3 at, Vector3 axis, float a) { var b = new Basis(axis.Normalized(), a); var t = new Transform3D(b, at - b * at); foreach (int i in bones) m[i] = t * m[i]; }
    /// how far along a boat and how high up the eyes are of somebody sat rowing it, with his backside so far along and him so far over
    public static Vector3 Turned(Transform3D[] m, Basis boat, float hip, float over) { var h = boat.Inverse() * (m[Rag.Head] * new Vector3(.02f, 1.66f, 0)); return new(h.X, h.Y, 0); }
    public static Vector3 Ankle(Transform3D[] m, bool right) => Rag.Joint(m, right ? Rag.ShR : Rag.ShL, right ? Rag.FR : Rag.FL);
    /// bent over that way from the waist (lean, in radians), knees giving (drop) and his backside out (back), with his feet left where they are
    public static void Stoop(Transform3D[] m, Vector3 f, float lean, float drop, float back)
    {
        Vector3 l = Ankle(m, false), r = Ankle(m, true); Shift(m, -f * back - Vector3.Up * drop); var axis = Vector3.Up.Cross(f); Turn(m, Top, m[Rag.Abd] * new Vector3(0, 1.0f, 0), axis, lean); Turn(m, Skull, m[Rag.Neck] * new Vector3(-.02f, 1.475f, 0), axis, -lean * .5f); Rag.Leg(m, false, l, f); Rag.Leg(m, true, r, f);
    }
}
