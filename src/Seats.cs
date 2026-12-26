using Godot;
using System;
using System.Collections.Generic;

/// The people in the cars. (Nothing here yet)
public partial class Main
{
    void SeatsMake() { }
    void SeatsOn(double dt) { }
    /// somebody gets into a car as a passenger (kind: which of the people), and out again. False if there is no room
    bool PutIn(Car c, int kind) => false;
    void TakeOut(Car c, int kind) { }
}
