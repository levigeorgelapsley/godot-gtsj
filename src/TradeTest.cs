using Godot;
using System;
using System.Collections.Generic;

/// --trade: every place he can buy, bought with the right money and not with a euro less; what the tills take; doing them up; what's free; saving. --trade=look: at Francie's counter with the list up, half his
public partial class Main
{
    int trStep, trBad; double trT;
    void TradeTest(double dt)
    {
        void Is(string what, bool ok, string how = "") { if (!ok) trBad++; GD.Print($"  {what}: {(ok ? "yes" : "NO")} {how}"); }
        List<(string words, int price, Action pick)> At_(string id) { var l = new List<(string words, int price, Action pick)>(); Trading(id, l, null); return l; }
        if (args["trade"] == "look") { trStep++; if (trStep == 1) { money = 9000; trade["chipper"] = new Own { Till = 260 }; trade["pub_stjohnston"] = new Own { Till = 340 }; var s = SpotOf("pub_stjohnston"); GoIn(s.Id); } if (trStep == 200) Does("bar"); return; }
        trT += dt; switch (trStep)
        {
            case 0:
                foreach (var b in Bizes)
                {
                    bool there = SpotOf(b.Id) != null || yardAt.ContainsKey(b.Id); Is($"{b.Name} is somewhere", there); money = b.Price - 1; var l = At_(b.Id); l[0].pick(); bool no = !Owns(b.Id) && money == b.Price - 1; money = b.Price; l[0].pick(); Is("  bought, and not for a euro less", no && Owns(b.Id) && money == 0, $"{b.Price}");
                }
                luck.Clear(); trStep++; break;
            case 1:
                foreach (var o in trade.Values) o.Till = 0; tradeT = -1e9; for (int i = 0; i < 360; i++) TradeOn(1); foreach (var b in Bizes) if (Math.Abs(trade[b.Id].Till - b.Day / 4.0) > .5) Is($"{b.Name}: a quarter of a day's money in six minutes", false, $"{trade[b.Id].Till:0}"); Is("the tills fill as they ought", true);
                for (int i = 0; i < 6000; i++) TradeOn(1); bool full = true; foreach (var b in Bizes) full &= Math.Abs(trade[b.Id].Till - b.Day * 2) < .5; Is("and stop at two days", full); { days += 10; double t = trade["chipper"].Till; Is("sleeping puts nothing in them", trade["chipper"].Till == t); }
                foreach (var b in Bizes) { money = 0; int want = (int)trade[b.Id].Till; At_(b.Id)[0].pick(); if (money != want || trade[b.Id].Till >= 1) Is($"{b.Name}: the takings lifted", false, $"{money} of {want}"); if (At_(b.Id)[0].pick != null) Is($"{b.Name}: an empty till can't be lifted", false); } Is("the takings lifted, the once", true);
                foreach (var b in Bizes) { money = b.Price * 2 / 5; var l = At_(b.Id); l[^1].pick(); if (!trade[b.Id].Up || money != 0 || DayOf(b) != b.Day * 1.5) Is($"{b.Name} done up", false); if (At_(b.Id).Count != 1) Is($"{b.Name}: done up the once", false); } Is("all done up", true);
                { double sum = 0; int n = 4000; for (int i = 0; i < n; i++) sum += tradeDice.NextDouble() * tradeDice.NextDouble() * 4; Is("a bookie's luck comes out even", Math.Abs(sum / n - 1) < .08, $"{sum / n:0.00}"); }
                { trade["fuels"].Up = false; int with = Price("kero", Array.Find(Dealers, d => d.Id == "fuels")); var keep = trade["fuels"]; trade.Remove("fuels"); int without = Price("kero", Array.Find(Dealers, d => d.Id == "fuels")); trade["fuels"] = keep; Is("his own drums are cheaper", with < without, $"{with} for {without}"); }
                trade["pub_stjohnston"].Till = 123; { string s = keeps["trade"].get(); keeps["trade"].set(""); bool none = trade.Count == 0; keeps["trade"].set(s); Is("saved and read back", none && trade.Count == Bizes.Length && (int)trade["pub_stjohnston"].Till == 123 && !trade["fuels"].Up && trade["shop"].Up, s); foreach (string bad in new[] { "nosuch:4:1", "shop", ",,", "shop:x:1" }) try { keeps["trade"].set(bad); } catch (Exception e) { Is($"a bad save '{bad}' does no harm", false, e.Message); } keeps["trade"].set(s); }
                GoIn("pub_stjohnston"); trT = 0; trStep++; break;
            case 2:
                if (inRoom == null) { if (trT > 15) { Is("into Francie's", false); trStep++; } break; } if (trT < 3) break; { money = 0; var b = Buy("A pint", 5, () => { }); b.Item3(); Is("his own drink's free", b.Item2 == 0 && money == 0); int m0 = money; Grab(inRoom); Is("he can't rob his own till", money == m0 && TillLeft(inRoom)); trade.Remove("pub_stjohnston"); Is("and anybody else's costs", Buy("A pint", 5, () => { }).Item2 == 5); } trStep++; break;
            default: GD.Print(trBad == 0 ? "trade: all as it should be" : $"trade: {trBad} WRONG"); GetTree().Quit(); trStep = 99; break;
        }
    }
}
