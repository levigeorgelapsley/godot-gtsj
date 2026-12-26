using Godot;
using System;

/// What's written and drawn over the picture
public partial class Main
{
    void HudMake() { }
    /// big words across the middle for a few seconds (LIFTED, BATE), and small ones under them
    void Banner(string big, string small = "") => Say(big + (small == "" ? "" : "\n" + small));
    void Display(double dt)
    {
        if (hud.Visible) hud.Text = car != null ? $"{Math.Abs(car.Sim.Speed) * 0.19:0} km/h     {Hint()}" : Hint() + $"\nLife {Math.Max(0, life):0}" + (weapon == 1 ? loadT > 0 ? "     Loading" : $"     Shells {shells}" : ""); if (hud.Visible && t < sayAt + 3 && car == null) hud.Text = saying + $"\nLife {Math.Max(0, life):0}"; if (hud.Visible && t < toldAt + 2.5) hud.Text = "Graphics: " + Tiers[tier].ToUpper(); else if (hud.Visible && t < wetT + 3) hud.Text = "Fished out o' the Foyle!"; else if (hud.Visible && t < townT + 4 && town != "") hud.Text = town + "\n" + feel.Towns.Find(v => v.Name == town).Tag;
    }
}
