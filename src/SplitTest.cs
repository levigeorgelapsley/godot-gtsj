using Godot;
using System;
using System.Collections.Generic;

/// --splittest (with --headless --fixed-fps 60): the asking, whose controller is whose, a pretend player 2 coming in and going, and everything put back after. The runner's OnlineTest's.
/// No second copy is started and no window moved: whether that works, how it runs and how it looks has to be seen
public partial class Main
{
    IEnumerator<int> SplitGoes()
    {
        void Tap(int d, JoyButton b) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventJoypadButton { Device = d, ButtonIndex = b, Pressed = on }); } gardaOff = true; int tier0 = tier; paused = true; yield return 3;
        Tap(3, JoyButton.B); yield return 3; OnIs("the right button asks for player 2", halves == Halves.Asking); Tap(3, JoyButton.B); yield return 3; OnIs("and again, never mind", halves == Halves.Off && link == null); Tap(3, JoyButton.B); yield return 3; Tap(4, JoyButton.A); yield return 3;
        OnIs("the one who presses the bottom button is player 2", halves == Halves.Loading && splitPad == 4 && hosting && splitAlone, linkSaid); if (link == null) yield break; OnIs("it's on Medium at the most", tier <= SplitTier); OnIs("and the game goes on", !paused);
        Tap(4, JoyButton.Start); yield return 3; OnIs("player 2's controller does nothing in player 1's half", !paused && pad != 4); Tap(3, JoyButton.Start); yield return 3; OnIs("player 1's does", paused && pad == 3); LinkOutKey(); OnIs("the router's not asked for a game that's only for this PC", linkOut == WayIn.Off && !linkOutAsked); Tap(3, JoyButton.Start); yield return 3;
        farEnd = FarJoin(LinkPort); yield return 40; FarSay(1, HelloAs(Mine_, SplitName)); yield return 20; OnIs("player 2 comes in", halves == Halves.On && mates.Count == 1); FarSay(1, PlayerSays(0, FarAt(px + 60, py)), false); yield return 20; OnIs("and is stood there", mates.TryGetValue(farEnd.GetUniqueId(), out var m) && m.W != null && m.W.B.Root.Visible);
        paused = true; yield return 3; Tap(3, JoyButton.B); yield return 20; OnIs("the right button puts an end to it", halves == Halves.Off && link == null && splitPad == -1 && mates.Count == 0); OnIs("and it's drawn as it was before", tier == tier0); paused = false; yield return 3; Tap(4, JoyButton.Start); yield return 3; OnIs("that controller's as good as any other again", paused && pad == 4); paused = false; farEnd.Close(); farEnd = null;
        // the other way about: as player 2's copy hears it
        args["second"] = ""; splitPad = -1; splitGuid = ""; pad = -1; yield return 3; Tap(3, JoyButton.A); yield return 3; OnIs("player 2's copy listens to nobody till it's told who he is", pad == -1); Tap(4, JoyButton.Start); yield return 3; OnIs("Start says it, and doesn't stop the game", splitPad == 4 && !paused); Tap(3, JoyButton.Start); yield return 3; OnIs("and nobody else's does anything", !paused && pad == -1); Tap(4, JoyButton.Start); yield return 3; OnIs("but his own does", paused && pad == 4); MouseIs = Input.MouseModeEnum.Captured; OnIs("and it leaves the mouse be", Input.MouseMode != Input.MouseModeEnum.Captured);
    }
}
