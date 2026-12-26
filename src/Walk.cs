using System;
using System.Collections.Generic;

/// Getting about on foot without walking into things
public partial class Main
{
    /// what somebody on foot remembers of the thing he's going round
    class Foot { public double Side, T, Still, X, Y; }
    /// which way to face at x, y to get to tx, ty round whatever is in the way (r: how wide he is)
    double Way(Foot f, double x, double y, double tx, double ty, double r, double dt) => Math.Atan2(ty - y, tx - x);
}
