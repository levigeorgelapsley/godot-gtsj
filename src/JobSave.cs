using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

/// What's kept from one go to the next: every entry of keeps (Parts.cs), in user://gtsj.json (or whichever of the three he picked: Slots.cs), with the one before it beside it as gtsj.json.old. Written after each job, every minute or so if anything has changed, and on the way out.
/// With any test or picture switch on the command line nothing is read or written, but for --jobs, which has a file of its own, and --save=NAME
public partial class Main
{
    string keepFile = ""; string keptWas = ""; double keepT; Task keepJob; readonly object keepLock = new(); string keepSaid = "";
    void KeepMake()
    {
        foreach (var (k, v) in keeps) blank[k] = v.get(); bool test = false; foreach (var k in args.Keys) test |= k is not ("q" or "mute" or "host" or "join" or "name"); keepFile = args.TryGetValue("save", out var f) && f != "" ? f : ""; if (keepFile != "") KeepRead(); else if (!test) { SlotsOpen("gtsj"); UpdateLook(); } if (args.TryGetValue("newer", out var nw)) newer = Numbered(nw);   // (a real game: which of the three is picked on the loading card, and read then)
    }
    readonly Dictionary<string, string> blank = new(); string KeepPath => ProjectSettings.GlobalizePath("user://" + keepFile);
    void KeepOn(double dt) { if (keepFile == "" || (keepT += dt) < 60 || run != null) return; keepT = 0; KeepNow(); }
    /// writes it down, on another thread unless the game's on its way out
    void KeepNow(bool last = false)
    {
        if (noKeys) { AsFirst(() => KeepNow(last)); return; }   // (it's player 1's that are kept)
        if (keepFile == "") return; string s; try { var d = new SortedDictionary<string, string>(); foreach (var (k, v) in keeps) d[k] = v.get(); s = JsonSerializer.Serialize(d); } catch (Exception e) { GD.Print("saving: " + e.Message); return; } if (s == keptWas && !last) return; keptWas = s; keepT = 0; string at = KeepPath; if (last) { try { keepJob?.Wait(2000); } catch { } Write(); } else keepJob = (keepJob ?? Task.CompletedTask).ContinueWith(_ => Write());   // (one after another, so that an older one never lands on top of a newer)
        // written whole beside it first, so that a PC going off half way never leaves half a file
        void Write() { lock (keepLock) try { if (System.IO.File.Exists(at) && System.IO.File.ReadAllText(at) == s) return; System.IO.File.WriteAllText(at + ".new", s); if (System.IO.File.Exists(at) && Whole(at) != null) System.IO.File.Copy(at, at + ".old", true); System.IO.File.Move(at + ".new", at, true); } catch (Exception e) { keptWas = ""; Console.Error.WriteLine("saving: " + e.Message); } }
    }
    static Dictionary<string, string> Whole(string at) { try { if (!System.IO.File.Exists(at)) return null; var d = JsonSerializer.Deserialize<Dictionary<string, string>>(System.IO.File.ReadAllText(at)); return d is { Count: > 0 } ? d : null; } catch { return null; } }
    /// reads it back: the file, or the one before it if that's no good. Anything in it that can't be made out is left as it was at the start
    bool KeepRead()
    {
        string at = KeepPath; var d = Whole(at); keepSaid = "the file"; if (d == null) { d = Whole(at + ".old"); keepSaid = d == null ? "nothing" : "the spare"; } if (d == null) return false; foreach (var (k, v) in keeps) if (d.TryGetValue(k, out var s) && s != null) try { v.set(s); } catch (Exception e) { GD.Print($"the save: {k} is no good ({e.Message})"); try { v.set(blank[k]); } catch { } } shownMoney = -1; return true;
    }
    /// everything as it was the first day. (He's been asked twice)
    void StartOver() { if (run != null) { Tidy(); talk.Clear(); } again = null; foreach (var (k, v) in keeps) try { v.set(blank[k]); } catch (Exception e) { GD.Print($"starting over: {k}: {e.Message}"); } shutTill.Clear(); worstStars = 0; dyingInJob = true; if (car != mine) Bring(ownI); shownMoney = -1; KeepNow(); paused = false; Gone(); Outdoors(); if (meRag != null) { meRag = null; me.Mend(); me.Cut(first); } UpOff(); JackStop(); if (liftT >= 0) { liftT = -1; black.Visible = false; me.Mend(); me.Cut(first); } bannerAt = -99; if (car != null) { car.Sim.Speed = car.Sim.Vx = car.Sim.Vy = 0; InOut(); } AllForgiven(); StandBy(feel.At[0], feel.At[1]); Mend(mine); var k2 = KerbCar(px, py, 60); SetCar(mine, k2.x, k2.y, k2.a); life = 100; CokeOff(); cinit = false; veilT = 1; openedT = 0; Say("A clean sheet. God help us all"); }
}
