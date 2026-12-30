using Godot;
using System;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

/// Is there a newer one out? Asked of GitHub once, as a real game starts, on another thread: nothing waits for it, and with no internet nothing is said. What comes back is only ever read as a number, and the page it opens is the one written here, whatever the answer says.
/// Shown on the loading card and with the game stopped. F2 (right stick in) opens the page, F3 (left stick in) stops it asking, which is kept for all three saved games in user://no-update-check.
/// Which one this is: config/version in project.godot. It's what the NEXT build will be called, so put it up once that one is out (export.sh won't make one that has been released already)
public partial class Main
{
    const string OutNow = "https://api.github.com/repos/levigeorgelapsley/godot-gtsj/releases/latest", OutPage = "https://github.com/levigeorgelapsley/godot-gtsj/releases/latest";
    static string Mine_ => ProjectSettings.GetSetting("application/config/version", "").AsString(); volatile Version newer; string NoAsk => UserPath(args.ContainsKey("update") ? "no-update-check-test" : "no-update-check"); bool asksOut = true; string openedPage = "";

    /// v0.7.0 as a number to be measured against another. Null if that isn't what it is
    static Version Numbered(string s) { var m = Regex.Match(s ?? "", @"\Av?(\d{1,5})\.(\d{1,5})(?:\.(\d{1,5}))?\z", RegexOptions.CultureInvariant); return m.Success ? new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0) : null; }
    /// the newest one out, if it's newer than this. Never throws
    static async Task<Version> Newer(string at, string mine, double secs = 8)
    {
        try
        {
            using var h = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(secs), MaxResponseContentBufferSize = 1 << 20 }; h.DefaultRequestHeaders.UserAgent.ParseAdd("Gtsj"); h.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            using var d = System.Text.Json.JsonDocument.Parse(await h.GetStringAsync(at).ConfigureAwait(false)); var v = Numbered(d.RootElement.GetProperty("tag_name").GetString()); var m = Numbered(mine); return v != null && m != null && v > m ? v : null;
        }
        catch (Exception) { return null; }
    }
    /// as a real game starts (KeepMake). Not when it's run from Godot: whoever does that has git
    void UpdateLook() { asksOut = !System.IO.File.Exists(NoAsk); if (asksOut && OS.HasFeature("template")) UpdateAsk(OutNow); }
    Task UpdateAsk(string at) { string mine = Mine_; return Task.Run(async () => { var v = await Newer(at, mine).ConfigureAwait(false); if (asksOut) newer = v; }); }
    void UpdateOnOff() { asksOut = !asksOut; try { if (asksOut) System.IO.File.Delete(NoAsk); else System.IO.File.WriteAllText(NoAsk, "The game doesn't ask GitHub whether there's a newer one while this file is here. F3 with the game stopped puts it back."); } catch (Exception e) { GD.Print("asking for updates: " + e.Message); } newer = null; if (asksOut && OS.HasFeature("template")) UpdateAsk(OutNow); }
    void UpdateOpen() { if (newer == null) return; openedPage = OutPage; if (args.ContainsKey("update")) return; Input.MouseMode = Input.MouseModeEnum.Visible; OS.ShellOpen(OutPage); }
    /// the keys for it, on the loading card and with the game stopped. True: it was one of them
    bool UpdateKey(Key k) { if (k == Key.F2 && newer != null) { UpdateOpen(); return true; } if (k == Key.F3) { UpdateOnOff(); return true; } return false; }
    bool UpdatePad(JoyButton b) => b == JoyButton.RightStick ? UpdateKey(Key.F2) : b == JoyButton.LeftStick && UpdateKey(Key.F3);
    string AskIs => asksOut ? "Look for new versions: on" : "Look for new versions: off";
    long UpdateSay => (asksOut ? 1 : 0) + (newer is { } v ? 2 + v.Minor * 4 + v.Build * 400 : 0);
    void UpdateDraw(Piece p, float x, float y, float right = 0)
    {
        if (newer is not { } v) return; string a = $"v{v} is out", b = $"This is v{Numbered(Mine_)}", k = byPad ? "R stick in" : "F2", c = "Get it"; float w = 24 + Piece.Wide(Piece.Bold, a, 30) + 22 + Piece.Wide(Piece.Plain, b, 26) + 34 + Piece.KeyWide(k, 40) + 14 + Piece.Wide(Piece.Bold, c, 28) + 24; x -= w * right;
        p.Plate(new Rect2(x + 4, y + 5, w, 62), new Color(0, 0, 0, .3f), 11); p.Plate(new Rect2(x, y, w, 62), Stamp.Whin, 11, 4, Stamp.Ink); x += 24; x += p.Text(Piece.Bold, a, x, y + 42, 30, Stamp.Ink) + 22; x += p.Text(Piece.Plain, b, x, y + 41, 26, Stamp.Ink) + 34; x += p.Key(k, x, y + 31, 40) + 14; p.Text(Piece.Bold, c, x, y + 41, 28, Stamp.Ink);
    }

    // ---- --update: a pretend GitHub on this PC, and every way it could answer. --newer=0.9.0: as if that were out, for pictures
    int upBad; bool upOn; async void UpdateTest()
    {
        if (upOn) return; upOn = true; void Is(string s, bool ok, string more = "") { GD.Print($"  {s}: {(ok ? "yes" : "NO")}{(more == "" ? "" : $" ({more})")}"); if (!ok) upBad++; }
        try
        {
            foreach (var (a, b, up) in new[] { ("v0.7.0", "0.6.0", true), ("v0.10.0", "0.9.0", true), ("v0.7.1", "0.7.0", true), ("v1.0", "0.9.9", true), ("v0.7", "0.7.0", false), ("v0.6.0", "0.7.0", false) }) Is($"{a} {(up ? "is" : "isn't")} newer than {b}", Numbered(a) > Numbered(b) == up); foreach (string s in new[] { "", "v7", "latest", "v0.7.0-beta", "v0.7.0\n", "0.7.0; rm", "v999999.0.0", null }) Is($"\"{s?.Trim()}\" isn't a number", Numbered(s) == null); Is("this one has a number", Numbered(Mine_) != null, Mine_);
            string say = ""; int code = 200, asked = 0; bool hang = false; var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); l.Start(); string at = $"http://127.0.0.1:{((IPEndPoint)l.LocalEndpoint).Port}/";
            _ = Task.Run(async () => { while (true) { System.Net.Sockets.TcpClient c; try { c = await l.AcceptTcpClientAsync(); } catch { return; } asked++; if (hang) continue; using (c) try { var s = c.GetStream(); await s.ReadAsync(new byte[4096]); var b = System.Text.Encoding.UTF8.GetBytes(say); await s.WriteAsync(System.Text.Encoding.ASCII.GetBytes($"HTTP/1.1 {code} X\r\nContent-Length: {b.Length}\r\nConnection: close\r\n\r\n")); await s.WriteAsync(b); } catch { } } });
            async Task<Version> Ask(string body, int k = 200) { say = body; code = k; return await Newer(at, "0.7.0", 2); }
            Is("a newer one is seen", await Ask("{\"tag_name\":\"v0.8.0\"}") == new Version(0, 8, 0)); Is("the same one isn't", await Ask("{\"tag_name\":\"v0.7.0\"}") == null); Is("nor an older", await Ask("{\"tag_name\":\"v0.6.0\"}") == null); Is("nor nonsense", await Ask("<html>sign in to the wifi</html>") == null && await Ask("{}") == null && await Ask("{\"tag_name\":7}") == null && await Ask("[]") == null); Is("nor a refusal", await Ask("{\"tag_name\":\"v0.8.0\"}", 403) == null && await Ask("", 500) == null); Is("nor far too much of it", await Ask("{\"tag_name\":\"v0.8.0\",\"body\":\"" + new string('a', 2 << 20) + "\"}") == null);
            hang = true; var w = System.Diagnostics.Stopwatch.StartNew(); Is("one that never answers is given up on", await Newer(at, "0.7.0", 1) == null && w.Elapsed.TotalSeconds < 3, $"{w.Elapsed.TotalSeconds:0.0} s"); hang = false;
            System.IO.File.Delete(NoAsk); asksOut = true; say = "{\"tag_name\":\"v99.0.0\",\"html_url\":\"http://127.0.0.1/bad\"}"; code = 200; await UpdateAsk(at); Is("it's put up", newer == new Version(99, 0, 0)); UpdateKey(Key.F2); Is("F2 opens the page written in the game, and no other", openedPage == OutPage); paused = true; openedPage = ""; HudKey(new InputEventKey { PhysicalKeycode = Key.F2, Pressed = true }); Is("and with the game stopped", openedPage == OutPage && paused); openedPage = ""; PadDown(JoyButton.RightStick); Is("and the right stick in", openedPage == OutPage);
            HudKey(new InputEventKey { PhysicalKeycode = Key.F3, Pressed = true }); Is("F3 stops it, takes it down, and that's kept", !asksOut && newer == null && System.IO.File.Exists(NoAsk)); int n = asked; UpdateLook(); await Task.Delay(200); Is("stopped, it asks nobody", !asksOut && asked == n && newer == null); openedPage = ""; UpdateKey(Key.F2); Is("and F2 does nothing", openedPage == ""); PadDown(JoyButton.LeftStick); Is("the left stick in starts it again", asksOut && !System.IO.File.Exists(NoAsk)); paused = false; openedPage = ""; HudKey(new InputEventKey { PhysicalKeycode = Key.F2, Pressed = true }); Is("while he's playing they do nothing", openedPage == "" && asksOut);
            l.Stop(); Is("with nobody there at all, nothing's said", await Newer(at, "0.7.0", 2) == null);
            if (args["update"] == "real") { var v = await Newer(OutNow, "0.0.1"); Is("GitHub itself answers", v != null, v + ""); }
        }
        catch (Exception e) { Is("nothing falls over", false, e.ToString()); }
        System.IO.File.Delete(NoAsk); GD.Print(upBad == 0 ? "update: all as it should be" : $"update: {upBad} WRONG"); GetTree().Quit();
    }
}
