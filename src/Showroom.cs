using Godot;
using System;
using System.Collections.Generic;

/// The rest of the vehicles, out of the browser game (data/cars2.gz, cars3.gz): what each is called, what it's worth, what it carries, where people sit in it, what it sounds like. The first five keep their lines where they always were (Seats.cs, First.cs, Noise.cs)
public static class Showroom
{
    /// Said: "Take the ...". Value: euro, to them that would buy it. Load: how much it carries. Hip, Side, Back: where they sit; Size: how big they can be in it; Seats: how many; Shown: how many of those can be seen. Bank and the rest: its engine
    public record Spec(string Said, int Value, int Load, Vector3 Hip, Vector3 Side, Vector3 Back, float Size, float BackSize, int Seats, int Shown, Vector3 Eye, string Bank, float Lo, float Hi, float Loud, int Gears, string Horn, float HornRate, double Cap = .3, double Soft = 1, uint[] Paints = null, double V0 = 0);
    static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);
    static readonly uint[] Plain = { 0xb3202c, 0x1d56a8, 0xe8e6de, 0x33373c, 0x2c5a40, 0x8a8f96, 0x6d1f2a, 0x24406b, 0xc9b98a };
    public static readonly Dictionary<string, Spec> All = new()
    {
        ["saloon"] = new("the oul' saloon", 220, 2, V(-3, 12.6, 6), V(-3.3, 12.4, -6), V(-14.6, 12, 5.2), .78f, .67f, 4, 4, V(-9, 21.6, 6.1), "polo", 24, 118, .95f, 4, "horn_polo", .92f, Paints: Plain),
        ["estate"] = new("the estate", 380, 4, V(-3, 13.8, 6.1), V(-3.3, 13.8, -5.5), V(-15.5, 13.4, 5.5), .80f, .74f, 4, 4, V(-9, 21.9, 6.2), "polo", 25, 124, 1, 5, "horn_polo", .96f, Paints: Plain),
        ["jeep"] = new("the crossover", 650, 3, V(-3, 16, 6), V(-3.2, 16, -6), V(-15, 15.6, 5.4), .82f, .76f, 4, 4, V(-8.6, 24.4, 6.1), "polo", 24, 120, 1.05f, 5, "horn_polo", .9f, .28, 1.1, Plain),
        ["landy"] = new("the oul' four by four", 750, 5, V(-1, 18, 5.6), V(-1, 18, -6.2), V(-16, 18, 5.6), .84f, .78f, 4, 2, V(-6.4, 26.6, 6.2), "van", 26, 84, 1.15f, 4, "horn_van", .95f, .24, 1.35, new uint[] { 0x5f7a56, 0x24406b, 0x8a8f96, 0xc9b98a }),
        ["pickup"] = new("the pickup", 620, 8, V(2, 16, 6), V(2, 16, -6), default, .82f, 0, 2, 2, V(-3.8, 24.4, 6), "van", 27, 92, 1.1f, 5, "horn_van", 1.05f, .26, 1.2, Plain),
        ["corolla"] = new("the Twin Cam", 900, 1, V(-3, 12.6, 6), V(-3.3, 12.6, -6), V(-14.5, 12.2, 5.3), .76f, .7f, 4, 4, V(-9, 21, 6.1), "subaru", 34, 200, 1.1f, 5, "horn_polo", 1.12f, .22, .9, new uint[] { 0xa6e000, 0xe8e6de, 0xb3202c }),
        ["hiace"] = new("the builder's van", 600, 14, V(14, 18, 6.6), V(15, 16.8, -6.6), default, .88f, 0, 2, 2, V(8, 27.4, 6.6), "van", 25, 80, 1.1f, 4, "horn_van", 1, .24, 1.35),
        ["icecream"] = new("the ice cream van", 800, 8, V(12, 15.6, 6), V(11.4, 14.8, -5.5), default, .88f, 0, 2, 2, V(6, 25, 6.6), "van", 24, 76, 1.05f, 4, "horn_van", 1.2f, .24, 1.4),
        ["hearse"] = new("the hearse", 850, 6, V(5, 12.7, 5.3), V(4.7, 12.7, -5.4), default, .74f, 0, 2, 2, V(0, 22.4, 6.1), "polo", 22, 104, .8f, 5, "horn_big", 1.15f, .3, 1.15),
        ["ambulance"] = new("the ambulance", 900, 10, V(16, 19, 7), V(16, 19, -5.9), default, .9f, 0, 2, 2, V(10, 28.6, 7), "van", 26, 90, 1.15f, 5, "horn_van", .95f, .24, 1.35),
        ["asu"] = new("the big Garda jeep", 1400, 6, V(0, 18, 7), V(0, 18, -7), V(-14, 17.6, 6.2), .88f, .82f, 4, 1, V(-5.6, 27, 7), "subaru", 24, 130, 1.2f, 5, "horn_big", 1.1f, .24, 1.2),
        ["boxlorry"] = new("the box lorry", 1100, 40, V(33, 25, 8.5), V(37, 25, -8.5), default, 1, 0, 2, 2, V(26, 36, 8.5), "tractor", 23, 74, 1.3f, 5, "horn_big", .9f, .16, 1.5, Paints: new uint[] { 0x1d56a8, 0xb3202c, 0x2c5a40, 0xe8e6de }, V0: 150),
        ["tanker"] = new("the tanker", 1050, 60, V(33, 25, 8.5), V(37, 25, -8.5), default, 1, 0, 2, 2, V(26, 36, 8.5), "tractor", 22, 70, 1.35f, 5, "horn_big", .85f, .16, 1.5, Paints: new uint[] { 0x2c5a40, 0xb3202c }, V0: 140),
        ["lorry"] = new("the army lorry", 1200, 40, V(30, 26, 8.5), V(30, 26, -8.5), default, 1, 0, 2, 1, V(23, 37, 8.5), "tractor", 24, 78, 1.35f, 5, "horn_big", .8f, .16, 1.5, V0: 160),
    };
    /// the colour each was made (measured with --paints), so that it can be told from the rest of the sheet and changed. None for a hiace: its white is the white of everything else on it
    public static readonly Dictionary<string, Vector3> From = new()
    {
        ["polo"] = new(.9387f, .1414f, .0001f), ["van"] = new(.0065f, .2485f, .042f), ["micra"] = new(.5218f, .2572f, .6415f), ["subaru"] = new(.011f, .0555f, .5093f), ["tractor"] = new(.4342f, .0037f, .0193f), ["pickup"] = new(.2443f, .0423f, .5173f), ["estate"] = new(.026f, .1492f, .5896f), ["saloon"] = new(.013f, .2385f, .0961f),
        ["jeep"] = new(.5242f, .0412f, .0127f), ["landy"] = new(.1117f, .1838f, .0881f), ["corolla"] = new(.3782f, .7386f, .0001f), ["boxlorry"] = new(.0121f, .0911f, .3828f), ["tanker"] = new(.0135f, .1918f, .0675f),
    };
    public static Spec Of(string kind) => All.GetValueOrDefault(kind);
    /// longer than two parked cars nose to tail would like: it's bumped in three places, not one
    public static bool Long(CarSim c) => c.Len > 90;
}
