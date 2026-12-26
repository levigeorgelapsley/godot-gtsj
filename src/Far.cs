using Godot;
using System;

/// How far he can see: the haze, for each setting. What stands in it is drawn out to there by Grass.cs (plants) and Valley.cs (trees, hedges, houses)
public partial class Main
{
    static readonly (float from, float to)[] hazes = { (1300, 5200), (1500, 8000), (1700, 12000), (1900, 15000) };
    bool refog; void FarOut(int q) => refog = true;
    /// the browser game's haze began at 170 m and was as thick as it got by 560, to hide where its country stopped. Ours doesn't stop. By night (n = 1) it hangs nearer
    Vector4 Haze(float from, float to, float n, float mist, float deep) { var (a, b) = hazes[tier]; return new(Mathf.Lerp(a, from, n), Mathf.Lerp(b, Mathf.Lerp(to, b, 0.35f), n), mist, deep); }
}
