using System.Collections.Generic;

/// Which wall each place has its front on: written by --fronts (src/RoomFront.cs). Take a line out and the game finds a wall by itself
public partial class Main
{
    static readonly Dictionary<string, Wall> Found = new()
    {
        ["veils"] = new(-140095.8, 4416.7, -0.2592, 103, -18),
        ["dermies"] = new(-5937.5, 2555.4, -2.7408, 103, -14),   // (by hand, not by --fronts: the middle house of the terrace, and its own door. src/Dermie.cs)
        ["pub_stjohnston"] = new(-7271.1, 4256.9, 1.4692, 98), ["chipper"] = new(-6159.9, 4095.2, -2.5341, 171), ["shop"] = new(-6487.4, 4069.4, 0.4537, 84), ["garda"] = new(-6997.9, 4453.5, -1.6700, 70),
        ["home"] = new(6841.4, -9122.4, 1.9408, 113), ["post"] = new(6443.0, -8935.9, -1.2649, 130), ["bingo"] = new(10150.6, -8542.0, 1.7216, 149), ["pub_carrigans"] = new(6704.1, -8837.5, -1.1637, 88), ["guns"] = new(6306.5, -8980.8, -1.2670, 88),
        ["pub_lifford"] = new(-18806.7, 88739.5, -1.1700, 94), ["bookies"] = new(-18611.4, 88687.5, 1.9824, 166), ["garda_lifford"] = new(-18887.4, 88810.0, -2.7408, 193),
        ["pub_strabane"] = new(-9077.6, 96209.0, -2.6516, 78), ["shop_strabane"] = new(-9975.8, 94302.9, -2.5116, 74),
        ["pub_derry"] = new(59361.7, -45896.9, 2.2700, 361), ["chipper_derry"] = new(59160.8, -45847.7, -0.8316, 153), ["bookies_derry"] = new(58822.2, -46317.2, 2.2624, 104),
        ["pub_letterkenny"] = new(-138960.7, -10743.9, -2.6116, 95), ["pub_letterkenny2"] = new(-140266.4, -5465.4, 0.8516, 159), ["chipper_letterkenny"] = new(-138520.8, -9854.3, 2.1416, 69), ["shop_letterkenny"] = new(-139032.2, -6651.6, -2.3708, 260), ["bookies_letterkenny"] = new(-138673.8, -8846.0, -2.5808, 120), ["garda_letterkenny"] = new(-139838.4, -7858.6, 0.4200, 121), ["club_letterkenny"] = new(-138358.6, -7421.7, -2.4616, 260), 
    };
}
