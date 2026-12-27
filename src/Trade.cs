using Godot;
using System;
using System.Collections.Generic;

/// Places he can buy, at their own counter. What each makes goes into its till while he plays (never while he sleeps), up to two days of it, till he comes and lifts it; each gives him something besides; each can be done up the once. Test: --trade
public partial class Main
{
    /// Id: the room, or the yard. Day: euro in 24 minutes of play. Luck: a bookie's day can be anything from nothing to three times that. Gives: what else is in it for him. Up: what's done to it, for two fifths of the price, and half as much again a day
    record Biz(string Id, string Name, int Price, int Day, bool Luck, string Gives, string Up);
    static readonly Biz[] Bizes = {
        new("chipper", "The Golden Batter", 1500, 200, false, "Free chips for life. Such as it'll be", "A neon sign. It says CHIPER. It was cheaper"), new("shop", "Harrigan & Daughters", 1100, 150, false, "The daughters come with it", "A second shelf"),
        new("pub_stjohnston", "Francie's", 2400, 300, false, "Free drink, and Francie hears where the customs are", "A telly. It gets the one channel, and it's the weather"), new("bookies", "Hopeless & Sons", 3200, 400, true, "The house always wins. That's ye now", "A carpet, to hide the last carpet"),
        new("garage", "Hughie's", 4000, 360, false, "Free paint, and thirty in the hundred for a car, not twenty", "A second spanner"), new("fuels", "Near Enough Fuels", 6500, 520, false, "Yer own drums, fifteen in the hundred cheaper", "A sign that says OPEN. It was the makin' of the place"),
        new("chipper_letterkenny", "The Salty Spud", 1900, 240, false, "Free chips in the west", "Vinegar. Actual vinegar"), new("bookies_letterkenny", "Nearly Won", 4200, 480, true, "Every loser in Letterkenny is yer friend", "Pens that work"), new("pub_letterkenny2", "The Last Hill", 5000, 480, false, "Free drink at the top o' the town", "A lift. It's a man called Seamus"),
        new("shop_strabane", "The Crooked Till", 1600, 200, false, "It's crooked in yer favour now", "They straightened it. It fell over"), new("pub_derry", "The Wee Cannon", 7500, 640, false, "A name in Derry, and free drink", "A bigger cannon"),
    };
    class Own { public double Till; public bool Up; } readonly Dictionary<string, Own> trade = new(); bool Owns(string id) => trade.ContainsKey(id); readonly Random tradeDice = new(77);
    static Biz BizOf(string id) => Array.Find(Bizes, b => b.Id == id); double DayOf(Biz b) => b.Day * (trade.TryGetValue(b.Id, out var o) && o.Up ? 1.5 : 1);
    void TradeMake()
    {
        keeps["trade"] = (() => { var l = new List<string>(); foreach (var (id, o) in trade) l.Add(FormattableString.Invariant($"{id}:{o.Till:0}:{(o.Up ? 1 : 0)}")); return string.Join(",", l); }, s => { trade.Clear(); foreach (var q in s.Split(',', StringSplitOptions.RemoveEmptyEntries)) { var f = q.Split(':'); if (f.Length == 3 && BizOf(f[0]) != null && double.TryParse(f[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double till)) trade[f[0]] = new Own { Till = till, Up = f[2] == "1" }; } });
    }
    double tradeT; string tradeLuck = ""; readonly Dictionary<string, double> luck = new();
    void TradeOn(double dt)
    {
        if (trade.Count == 0) return; tradeT += dt; foreach (var (id, o) in trade) { var b = BizOf(id); double day = DayOf(b); if (b.Luck) day *= luck.GetValueOrDefault(id, 1); double was = o.Till; o.Till = Math.Min(DayOf(b) * 2, o.Till + day * dt / 1440); if (was < DayOf(b) && o.Till >= DayOf(b)) Note($"{b.Name}: the till's gettin' full. Come and lift it"); }
        if (tradeT > 480) { tradeT = 0; foreach (var b in Bizes) if (b.Luck) luck[b.Id] = tradeDice.NextDouble() * tradeDice.NextDouble() * 4; }   // (a bookie's luck turns every eight minutes. It comes out even)
    }
    /// what's added to the list at a counter: an offer, or if it's his, the takings and what might be done to it. again: puts the list up once more
    void Trading(string id, List<(string words, int price, Action pick)> l, Action again)
    {
        if (BizOf(id) is not { } b || run != null) return; if (!trade.TryGetValue(id, out var o)) { l.Add(($"Buy the place (it makes €{b.Day} a day)", b.Price, () => { if (!Spend(b.Price)) return; trade[id] = new Own(); shutTill.Remove(id); Banner("ALL YERS", b.Name.ToUpperInvariant()); Note(b.Gives); At("paper", px, py, 1); KeepNow(); })); return; }
        int got = (int)o.Till; l.Insert(0, (got > 0 ? $"Lift the takings: €{got}" : "The till's empty. Give it time", 0, got > 0 ? () => { o.Till -= got; Earn(got); At("paper", px, py, .9f); Note(One(new[] { "It's nearly all coins", "There's a button in it. There's always a button", "Honest money. It feels wrong" }, tradeDice)); KeepNow(); } : null));
        if (!o.Up) l.Add(("Do the place up", b.Price * 2 / 5, () => { if (!Spend(b.Price * 2 / 5)) return; o.Up = true; Note(b.Up); KeepNow(); again?.Invoke(); }));
    }
    /// what's his costs him nothing: food and drink over his own counter
    bool OnTheHouse(Room r) => r != null && Owns(r.Id) && r.Kind is ("pub" or "chipper" or "shop");
    void TradeMarks() { foreach (var (id, o) in trade) { var b = BizOf(id); if (o.Till < DayOf(b) * .5) continue; var (x, y) = SpotOf(id) is { } s ? (s.X, s.Y) : yardAt.TryGetValue(id, out var w) ? (w.x, w.y) : (0, 0); if (x != 0) jobMarks.Add((x, y, 4, false, $"€{(int)o.Till}")); } }
}
