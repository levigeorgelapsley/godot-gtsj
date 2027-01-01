using Godot;
using System;
using System.Collections.Generic;

/// What the guns (Guns.cs), the rooms (Rooms.cs), the jobs (Jobs.cs) and the people in cars (Seats.cs) share: money, places, the one "use" key, and where each is called from.
/// Anything one of them wants from another goes through here or through what the other's file says it is for
public partial class Main
{
    // ---- money, in euro
    int money = 40; double moneyT = -99; int moneyLast;
    void Earn(int n) { if (n == 0) return; money += n; moneyLast = n; moneyT = t; At("tick", px, py, 1); }
    bool Spend(int n) { if (money < n) { Say("Ye haven't the money"); return false; } money -= n; moneyLast = -n; moneyT = t; return true; }

    // ---- places with a name. X, Y is where he stands in the street before the door, Face the way he looks going in. Rooms.cs fills in the ones with an inside; jobs look them up here
    /// Kind: pub, chipper, shop, post, garda, guns, bingo, cafe, home
    class Spot { public string Id, Name, Kind, Town; public double X, Y, Face; public bool Inside; }
    readonly List<Spot> spots = new(); Spot SpotOf(string id) => spots.Find(s => s.Id == id);
    /// the place he is inside of, or null out of doors; and what's told when that changes
    string indoors; event Action<string> CameIn, WentOut;
    void Inside(string id) { if (id == indoors) return; var was = indoors; indoors = id; if (was != null) WentOut?.Invoke(was); if (id != null) CameIn?.Invoke(id); }

    // ---- the use key: E, or right on the cross. Whoever has something for him to do offers it every frame it holds; the nearest wins, and is what the screen says
    string offer = ""; Action offerAct; double offerFar = 1e9; string offerNow = ""; Action offerDo;
    void Offer(string words, double far, Action act) { if (far < offerFar) { offerFar = far; offer = words; offerAct = act; } }
    bool Use() { if (offerDo == null || meRag != null || liftT >= 0) return false; var a = offerDo; offerDo = null; offerNow = ""; a(); return true; }

    // ---- kept between one go and the next: a name, what to write down, and what to do with it when it's read back. Jobs.cs does the writing and reading
    readonly Dictionary<string, (Func<string> get, Action<string> set)> keeps = new();

    // ---- a list on the screen that stops the game (a shop, a bar). Rooms.cs draws it
    bool menuOpen;

    partial class Walker { /// has a place of his own to stand (behind a bar, waiting with a job): never moved off to where the crowd is, and doesn't stroll while he's calm
        public bool Stays; public double StayX, StayY, StayFace; }
    /// somebody new who stays where he's put. Kind: which of the people (1 and up)
    Walker Stand(int kind, double x, double y, double face) { var w = new Walker { B = people.Make(root, kind, rnd.NextDouble()), Stays = true, X = x, Y = y, Face = face, StayX = x, StayY = y, StayFace = face, A = Near(x, y) }; w.To = traffic.ND[w.A].To[0]; folk.Add(w); return w; }

    void PartsMake() { FoyleMake(); PoachMake(); RiverMake(); keeps["money"] = (() => money.ToString(), s => money = int.Parse(s)); PurseMake(); TuneMake(); SmuggleMake(); TradeMake(); TaxiMake(); NatureMake(); GunsMake(); SeatsMake(); RoomsMake(); TalkMake(); AimMake(); LinkMake(); JobsMake(); }
    void PartsOn(double dt)
    {
        offerFar = 1e9; offer = ""; offerAct = null; Watch.At = "the purse"; PurseOn(dt); Watch.At = "smuggling"; SmuggleOn(dt); TuneOn(dt); TradeOn(dt); FoyleOn(dt); TaxiOn(); ParksOn(dt); EachOf(() => FetchOn(dt)); Watch.At = "salmon"; PoachOn(dt); RiverOn(dt); Watch.At = "guns"; GunsOn(dt); Watch.At = "people in cars"; SeatsOn(dt); Watch.At = "rooms"; RoomsOn(dt); Watch.At = "jobs"; JobsOn(dt); Watch.At = "talk"; NatureOn(dt); IdleOn(dt); ChavsOn(dt); TalkOn(dt); TalkPic(); NaturePic(); offerNow = ride == null && !MeDown && liftT < 0 && jack == null && taxiT < 0 ? offer : ""; offerDo = offerNow == "" ? null : offerAct;
    }
    bool PartsKey(Key k) => k == Key.E && Use() || GunsKey(k) || RoomsKey(k) || JobsKey(k);
    bool PartsPad(JoyButton b) => b == JoyButton.DpadRight && (car == null || offerNow == yardSays) && Use() || GunsPad(b) || RoomsPad(b) || JobsPad(b);
}
