using Godot;
using System;
using System.Collections.Generic;

/// The Garda: stars, and who comes for them. The rest of the game reads Stars, Hunted and Guards(), and calls Crime(); nobody else's file need know more
public partial class Main
{
    /// 0 to 5; whether a guard can see him this minute; and how far through losing a star he is (0 to 1), when none can
    int stars; bool hunted; double coolK;
    /// something he shouldn't have done, there, and how bad (1: a dig in the gob, 5: a guard killed)
    void Crime(double x, double y, double bad) { }
    /// where the guards are, for the map
    IEnumerable<(double x, double y, bool car)> Guards() { yield break; }
    void GardaMake() { }
    void GardaOn(double dt) { }
}
