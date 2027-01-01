using Godot;
using System;
using System.Collections.Generic;

/// More sorts of vehicle than there are cars about at once: a few stand by, out of the world altogether, and one of them takes the place of a car in the traffic whenever that's gone off where nobody can see it. So what goes by keeps changing
public partial class Main
{
    readonly List<Car> spares = new(); readonly Random spareDice = new(131); public int Swapped;
    static readonly (string kind, uint paint)[] Standby = { ("tanker", 0), ("corolla", 0), ("icecream", 0), ("hearse", 0), ("ambulance", 0), ("saloon", 0x6d1f2a), ("micra", 0x1d56a8), ("van", 0), ("hiace", 0x8a8f96), ("subaru", 0), ("estate", 0x33373c), ("pickup", 0x2c5a40) };
    void SparesMake() { foreach (var (kind, paint) in Standby) if (kinds.TryGetValue(kind, out var k)) { var c = k.Make(root, feel, paint != 0 ? new Color((paint << 8) | 255).SrgbToLinear() : null); c.Root.Visible = false; spares.Add(c); } }
    /// what this driver is in goes in, and something else comes out. Only for one that's out of sight and about to be put somewhere else
    void Another(Traffic.Driver d)
    {
        var old = d.C; if (spares.Count == 0 || old == car || old == mine || old.Kept || old.Ablaze || wrecks.ContainsKey(old) || Burnt(old) || CopOf(old) != null || JobOf(old) != null || old.In.Exists(r => r.Put || r.Me)) return; int at = cars.IndexOf(old), si = sims.IndexOf(old.Sim); if (at < 0 || si < 0) return;
        int n = spareDice.Next(spares.Count); for (int i = 0; i < spares.Count && Dark && ByDay(spares[n].Kind.Name); i++) n = (n + 1) % spares.Count; var c = spares[n]; if (run != null && Showroom.Long(c.Sim)) return; Clear(old, true); old.Has = null; old.Held = null; old.HadOne = false; old.Root.Visible = false; spares[n] = old; cars[at] = c; sims[si] = c.Sim; c.Root.Visible = true; if (parks.IndexOf(old) is >= 0 and var pk) { /* (one of the parked ones, sold or wrecked: there is another put by for the kerb in its place) */ parks.RemoveAt(pk); lifted.Remove(old); if (alarmed == old) alarmed = null; } c.HadOne = false; c.Sim.Vx = c.Sim.Vy = c.Sim.Speed = c.Sim.Steer = 0; d.C = c; d.No = 0; d.V0 = c.Kind.Name == "tractor" ? 110 : Showroom.Of(c.Kind.Name)?.V0 is > 0 and var v ? v : 165 + spareDice.NextDouble() * 80; Swapped++;
    }
}
