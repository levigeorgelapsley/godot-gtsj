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
        "bobbing eyeOn eyeUp eyeM gaze headY headP headT eyeZ ffov cabin cabins inHand seen seenW seenUp seenDip seenRun seenSway seenStepK seenLag seenYaw seenGaze seenShade seenShadeT seenShadeTo handsN seenCar fistR fistL armless " +
        // getting in and out
        "jack jackM mixM mixM2 seatM camK camA camF ride rideSat " +
        // drink, and the other thing
        "drunk sipT creepT bagsT bokeT queasyT tripT cokeT cokeDown cokeSay poundK poundP poundFov poundFrom poundRed " +
        // the river
        "swims swimK swimA swimSplash swamFor overK drownT splashed boatT boatTurn boatFire boatWas lidK lidY " +
        // lifted
        "holdT liftT batT liftMoved holders liftedAt black " +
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
    }
    /// (changed over) and away with them
    void HisGone() { foreach (var n in new Node[] { gun, dot, sleeve, seen, poundRed, black?.GetParent() }) n?.QueueFree(); gun = null; dot = null; sleeve = null; seen = null; }
    /// what only the one of them sees (the hands before his own eyes) is on a layer that the other's camera leaves out
    static void Layered(Node n, uint layer) { if (n == null) return; if (n is VisualInstance3D v) v.Layers = layer; foreach (var k in n.GetChildren()) Layered(k, layer); }

    // ---- for what isn't done by one of them or the other but to them
    /// that, done as player 2. Nothing, if there isn't one
    void AsHim(Action a) { if (pal == null || noKeys) { if (noKeys) a(); return; } PalSwap(); try { a(); } finally { PalSwap(); } }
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
