using Godot;
using System;
using System.Collections.Generic;

/// The jobs, who gives them, and keeping how far he has got. (Nothing here yet)
public partial class Main
{
    void JobsMake() { }
    void JobsOn(double dt) { }
    bool JobsKey(Key k) => false;
    bool JobsPad(JoyButton b) => false;
    /// somebody says something: their name and the words, one after another at the foot of the screen
    void Speak(string who, string words) { Say(words); }
}
