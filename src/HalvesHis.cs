using Godot;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

/// What makes player 2 a whole man of his own. Everything in Main that's one player's (his life, his guns, the door he has his hand on, how drunk he is) has its name in HisOwn below.
/// His are kept in a second Main that's never put in the game and never runs (Pal.His): it's only somewhere to keep them, and being a Main its every field begins as player 1's did. PalSwap changes the lot over, and then the one code does for him what it does for player 1.
/// So: something new that's each player's own only needs its name put in the list. What the both of them share (money, the stars, the jobs, the time of day, the crowd) is left out of it
public partial class Main
{
    const string HisOwn =
        // hurt, and hitting
        "life hurtT loadT stepT soles swingSide swung lmb rmb meRag meDownT gun dot saying sayAt meUp meLit singeT quake footAt breathT rode gruntT footN " +
        // what he has with him
        "arms has loaded spare weapon hot clickT throwT hitT rackT zoom sightK letT aimWas carAim hitDead threw throwTo trigOn wasOne shownArm fired trig lastHit scopeYaw scopeUp fullT helpPull helpSee helpA " +
        "wheelPick wheelAt qHeld qPad qFor slowK crossR roundY roundP roundT outT outK outWay toldLong sleeve wool fist " +
        // his own eyes
        "bobbing eyeOn eyeUp eyeM gaze headY headP headT eyeZ ffov cabin cabins inHand layMe layGun seen seenMat seenW seenUp seenDip seenRun seenSway seenStepK seenLag seenYaw seenGaze seenShade seenShadeT seenShadeTo handsN seenCar fistR fistL armless " +
        // getting in and out
        "jack jackM mixM mixM2 seatM camK camA camF ride rideSat " +
        // drink, and the other thing
        "drunk sipT creepT bagsT bokeT queasyT tripT cokeT cokeDown cokeSay poundK poundP poundFov poundFrom poundRed " +
        // the river
        "swims swimK swimA swimSplash swamFor overK drownT splashed boatT boatTurn boatFire boatWas lidK lidY " +
        // lifted
        "holdT liftT batT liftMoved holders liftedAt black " +
        // what's offered him, and what he's at
        "offer offerAct offerFar offerNow offerDo yardSays mark natureT cameIn wasCar wasVx wasVy wasHX wasHY loadIn loadAt loadWhat loadWant fillT robT robFor robId robLine play roomCd wetT " +
        // his list and his big map
        "menuOpen menuTitle menuL menuI menuFrom menuAt menuHold menuStick menuNo moneyWas moneySeen menuP moneyP robP playP bigOpen dragging dragged bigZoom mouseAt bigBack bigMarks bigFrame bigWell bigMap padWas " +
        // his own display, every piece of it
        "below upon over face front halo marks ring clockTab speedo sign starRow townSign caption prompt keyCard bannerP cross stopCard drain hurtP drainM hurtM mini page scale drainK hurtK lifeWas bannerAt keysTill starT seenX seenY sayWas zoomK bigWords smallWords note noteAt starsWas keysOn drove bate leadK quietK " +
        "breath blips northA himA himAt ringR ringAt north gear kmh starsUp signFor askKey ask toldWas wetWas townWas signAt wheelP scopeP scopeM " +
        "goalP talkP purseP titleP failCard bookP bookHint wordsT shownMoney words wordsKm bidNow wordsL talkL talkWas talkFor chatP chatL chatR subP chatUp " +
        // whose buttons they are called after
        "top left bottom right view start rt lt rb lb";

    static Action<Main, Main> hisSwap; static string hisMissing = "";
    /// one routine that changes over every one of them, made the once. (By reflection it would be a tenth of a millisecond each time and rubbish to tidy; this is no more than the moves themselves)
    static Action<Main, Main> HisSwap()
    {
        if (hisSwap != null) return hisSwap; var how = new DynamicMethod("HisSwap", null, new[] { typeof(Main), typeof(Main) }, typeof(Main), true); var g = how.GetILGenerator(); var seen = new HashSet<string>();
        foreach (string n in HisOwn.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var f = typeof(Main).GetField(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); if (f == null || !seen.Add(n)) { hisMissing += " " + n; continue; } var was = g.DeclareLocal(f.FieldType);
            g.Emit(OpCodes.Ldarg_0); g.Emit(OpCodes.Ldfld, f); g.Emit(OpCodes.Stloc, was); g.Emit(OpCodes.Ldarg_0); g.Emit(OpCodes.Ldarg_1); g.Emit(OpCodes.Ldfld, f); g.Emit(OpCodes.Stfld, f); g.Emit(OpCodes.Ldarg_1); g.Emit(OpCodes.Ldloc, was); g.Emit(OpCodes.Stfld, f);
        }
        g.Emit(OpCodes.Ret); if (hisMissing != "") GD.PushError("Not in Main, or there twice:" + hisMissing); return hisSwap = (Action<Main, Main>)how.CreateDelegate(typeof(Action<Main, Main>));
    }

    /// (changed over) the things of his that are in the world: the guns in his hands, and the hands he sees. He starts with whatever player 1 has on him
    void HisMake(Main one)
    {
        gun = new Node3D { Visible = false }; root.AddChild(gun); MeshInstance3D Put(Mesh m) { if (m == null) return null; var i = new MeshInstance3D { Mesh = m, MaterialOverride = gunMat, Visible = false }; gun.AddChild(i); return i; }
        for (int i = 0; i < arms.Length; i++) { var a = arms[i] = one.arms[i].Copy(); a.Shown = Put(a.Mesh); a.ShownPart = a.Shown == null ? null : Put(a.Part); } Array.Copy(one.has, has, has.Length); Array.Copy(one.loaded, loaded, loaded.Length); Array.Copy(one.spare, spare, spare.Length);
        dot = new ColorRect { Color = Colors.Transparent, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }; AddChild(dot); SeenMake(); Layered(seen, 1u << 11);
        var l = new CanvasLayer { Layer = -10 }; AddChild(l); black = new ColorRect { Color = new Color(0, 0, 0, 0), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }; black.SetAnchorsPreset(Control.LayoutPreset.FullRect); black.SetAnchor(Side.Left, .5f, true); l.AddChild(black);
        HudPieces(); JobPieces(); MenuPieces(); starRow.Position = new(0, 62); foreach (var c in new Control[] { drain, hurtP, scopeP }) c.SetAnchor(Side.Left, .5f, true); face.ClipContents = front.ClipContents = true; keysTill = ui + 14; moneyWas = money; starsWas = stars; townWas = townT; toldWas = toldAt;
    }
    /// (changed over) and away with them
    void HisGone() { foreach (var n in new Node[] { gun, dot, sleeve, seen, poundRed, black?.GetParent(), below, upon, over }) n?.QueueFree(); gun = null; dot = null; sleeve = null; seen = null; }
    /// what only the one of them sees (the hands before his own eyes) is on a layer that the other's camera leaves out
    static void Layered(Node n, uint layer) { if (n == null) return; if (n is VisualInstance3D v) v.Layers = layer; foreach (var k in n.GetChildren()) Layered(k, layer); }

    /// (changed over) what there is for him to do where he is. PartsOn is player 1's, and sees to the world as well
    void HisParts(double dt)
    {
        offerFar = 1e9; offer = ""; offerAct = null; if (car != null) cameIn = car; Drink(dt); if (play != null && (meRag != null || liftT >= 0 || inRoom == null || !play.Step(dt))) PlayStop(); SmuggleOn(dt); NatureOn(dt); UseSays();
        if (inRoom != null) { if (IsIndoors(px, py)) { OutSays(); RoomSays(); Threat(dt); } }
        else { HughieSays(); TuneSays(); BoatSays(); QuaySays(boat); GafferSays(); if (boat is { Nets: true } && Mans(true, pal.Boat is { Nets: true })) NetOn(dt); CastSays(); ChavSays(); DoorSays(); }
        offerNow = ride == null && !MeDown && liftT < 0 && jack == null && dimT < 0 ? offer : ""; offerDo = offerNow == "" ? null : offerAct;
    }
    /// they go in and out of a place together, for there's the one light and the one crowd in it. True: the other one isn't ready to
    bool Waits(bool into)
    {
        if (pal == null) return false; string no = !into ? (pal.His.menuOpen || pal.His.play != null ? "busy" : null) : !noKeys ? null : pal.Car != null || pal.His.ride != null || pal.Boat != null || pal.His.liftT >= 0 || pal.His.meRag != null || Far(px, py, pal.Px, pal.Py) > 450 ? "here" : null; if (no == null) return false;
        Say(no == "busy" ? $"Player {(noKeys ? 1 : 2)}'s busy yet" : "Ye'll have to wait till player 1's here, and on foot"); return true;
    }
    /// the display, for each of them
    void Displays(double dt) { Display(dt); if (pal == null) return; PalSwap(); try { Display(dt); } finally { PalSwap(); } }

    // ---- for what isn't done by one of them or the other but to them
    /// that, done as player 2. Nothing, if there isn't one
    void AsHim(Action a) { if (pal == null || noKeys) { if (noKeys) a(); return; } PalSwap(); try { a(); } finally { PalSwap(); } }
    /// the layer only he sees, and the one only the other one does. What's left out of his own eyes (himself down a scope, the gun he has a nearer one of) is still there for the other
    uint MyLayer => noKeys ? 1u << 11 : 1u << 10; uint layMe = 1, layGun = 1;
    void Eyed() { bool scope = pal != null && scopeK > .5 && car == null; uint his = noKeys ? 1u << 10 : 1u << 11, a = scope ? his : 1, b = scope || pal != null && armless ? his : 1; if (layMe != a) Layered(me.Root, layMe = a); if (layGun != b) { layGun = b; Layered(gun, b); Layered(sleeve, b); } }
    /// that, done as player 1, whoever's asking: the jobs are his
    void AsFirst(Action a) { if (!noKeys) { a(); return; } PalSwap(); try { a(); } finally { PalSwap(); } }
    /// that, done to each of them that's playing
    void EachOf(Action a) { a(); if (pal == null) return; PalSwap(); try { a(); } finally { PalSwap(); } }
    /// the door that either of them is at
    Jacking JackAt(Car c) => jack?.C == c ? jack : pal?.His.jack is { } j && j.C == c ? j : null;
    bool Jacked(Car c) => c != null && JackAt(c) != null;
    /// either of them is in that boat
    bool Crewed(Craft c) => c == boat || pal != null && c == pal.Boat;
    /// it was player 2 who did the last thing they want somebody for, so it's him they're after
    bool palSus;
    partial class Walker { /// it's player 2 he has it in for
        public bool AtPal; }
}
