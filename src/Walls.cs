using Godot;
using System;
using System.Collections.Generic;

/// Tests of what's bumped into, and of people and cars getting about: --walls and --folk
public partial class Main
{
    /// --walls: what's drawn against what's bumped into, both ways round, as it was and as it is. --walls=make writes data/walls.gz again, --walls=odd and =kinds say what's there
    void Walls()
    {
        void Say(string q) => GD.Print(q); string dir = ProjectSettings.GlobalizePath("res://data/"), what = args["walls"]; var s = new Solid(feel, dir + "valley/"); if (what == "kinds") { s.Kinds(Say); return; } if (what == "odd") { s.Odd(Say); return; } if (what == "make") { s.Make(dir + "walls.gz", Say); return; } if (what == "fit") { s.Before(Say); return; }
        var was = new Feel(false); Say($"boxes: {was.Boxes} before, {feel.Boxes} now"); foreach (var (n, f) in new[] { ("before", was), ("now", feel) }) { var (all, free, worst) = Solid.Through(s, f); Say($"  {n}: {all:0} m of building wall drawn, {free:0} m of it can be walked through. Most at{worst}"); }
        s.Lines(Say, ("before", was, 0.3, 0.55), ("now", feel, 0, 0));
    }
}
