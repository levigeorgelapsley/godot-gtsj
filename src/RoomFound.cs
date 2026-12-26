using System.Collections.Generic;

/// Which wall each place has its front on: written by --fronts (src/RoomFront.cs). Take a line out and the game finds a wall by itself
public partial class Main
{
    static readonly Dictionary<string, Wall> Found = new()
    {
    };
}
