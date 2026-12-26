using Godot;
using System;
using System.Collections.Generic;

/// Buildings he can walk into. (Nothing here yet)
public partial class Main
{
    void RoomsMake() { }
    void RoomsOn(double dt) { }
    bool RoomsKey(Key k) => false;
    bool RoomsPad(JoyButton b) => false;
    /// a list to pick from: what each is, what it costs (0: nothing said), and what happens. It stops the game till it is shut
    void Menu(string title, List<(string words, int price, Action pick)> list) { }
    void MenuKey(InputEvent e) { }
    void MenuPad(JoyButton b) { }
}
