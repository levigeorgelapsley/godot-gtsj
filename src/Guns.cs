using Godot;
using System;
using System.Collections.Generic;

/// What he can carry, and what each does. (Nothing here yet: the shotgun is still in Fight.cs)
public partial class Main
{
    void GunsMake() { }
    void GunsOn(double dt) { }
    bool GunsKey(Key k) => false;
    bool GunsPad(JoyButton b) => false;
    /// what there is to buy: id, name, price, and what a fill of cartridges costs and holds
    IEnumerable<(string id, string name, int price, int fillPrice, int fill)> GunList() { yield break; }
    bool HasGun(string id) => false;
    /// gives him it, with so many rounds (or more rounds for one he has)
    void GiveGun(string id, int rounds) { }
}
