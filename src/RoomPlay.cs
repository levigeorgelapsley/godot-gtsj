using Godot;
using System;
using System.Collections.Generic;
using Inn = Room; // (Main has a Room() of its own)

/// What there is to do in there: drink, eat, buy, bet, throw darts, rob the till, sleep. Prices and most of the talk are the browser game's
public partial class Main
{
    double drunk, robT, robFor = 6, hourSeen = -1, sipT; int flask, pensionDay = -9, stashDay = -9, robLine; Piece playP; Pastime play; string robId = "";
    /// he has slept in his own bed, and it's a new day
    event Action Slept;

    void PlayMake() { keeps["flask"] = (() => flask.ToString(), s => flask = int.Parse(s)); keeps["days"] = (() => $"{days},{pensionDay},{stashDay}", s => { var f = s.Split(','); days = int.Parse(f[0]); pensionDay = int.Parse(f[1]); stashDay = int.Parse(f[2]); }); }
    bool RoomsKey(Key k) { if (play == null) return false; if (k is Key.E or Key.Enter or Key.KpEnter or Key.Space) { play.Press(); return true; } if (k is Key.Escape or Key.Backspace && play.Leave) { PlayStop(); return true; } return false; }
    bool RoomsPad(JoyButton b) { if (play == null) return false; if (b is JoyButton.A or JoyButton.X or JoyButton.DpadRight) { play.Press(); return true; } if (b == JoyButton.B && play.Leave) { PlayStop(); return true; } return false; }
    void PlayStop() { if (play == null) return; var p = play; play = null; p.Over(); cinit = false; eyeZ = double.NaN; robT = 0; }
    void PlayStart(Pastime p) { PlayStop(); p.M = this; play = p; p.Begin(); playP?.QueueRedraw(); }
    void PlayOn2(double dt) { if (hour < hourSeen - 12) days++; hourSeen = hour; if (play != null && (meRag != null || liftT >= 0 || inRoom == null)) PlayStop(); if (play != null && !play.Step(dt)) PlayStop(); }
    bool PlayCam(double dt) => play != null && play.Camera(dt);

    // ---- drink
    void Drink(double dt)
    {
        drunk = Math.Max(0, drunk - dt / 110); TayTalk(dt); Reeling(dt); if (flask > 0 && life < 25 && life > 0 && meRag == null && liftT < 0 && car == null) { flask--; life = Math.Min(100, life + 45); drunk = Math.Max(drunk, Math.Min(1.25, drunk + .15)); Drunk_(); Say(flask > 0 ? $"A swig out o' the flask. {flask} left in it" : "The last o' the flask"); At("tick", px, py, 1, .6f); }
        if (drunk > .7 && (sipT -= dt) < 0) { sipT = 9 + rnd2.NextDouble() * 12; Say(One(new[] { Creeps, Creeps, "I love ye all. Not you", "The floor's movin'. Stop it", "I could fight a tractor", "*hic*", "Who put that wall there?" }, rnd2)); }
    }
    // the drink in him: the picture leans and wanders, and so does he
    void Sway(double dt) { if (inRoom != null) { if (first) me.Root.Visible = true; else if (!me.Root.Visible) gun.Visible = false; } if (drunk < .02 || args.ContainsKey("cam")) return; double k = Math.Min(1, drunk); cam.RotateObjectLocal(Vector3.Back, (float)(Math.Sin(t * 1.1) * .055 * k + Math.Sin(t * .43) * .04 * k)); cam.RotateObjectLocal(Vector3.Right, (float)(Math.Sin(t * .83 + 1) * .02 * k)); cam.Fov += (float)(Math.Sin(t * .71) * 4 * k); double v = Math.Sqrt(pvx * pvx + pvy * pvy); if (car == null && v > 10) yaw += Math.Sin(t * .9) * .55 * k * dt; }
    // drink taken: he says it once he's out of the list, and again now and then while it's in him. And his tay: two bags, always, and he'll not be argued with
    const string Creeps = "It creeps up on ye"; double creepT = -1; int bagsN; void Drunk_() => creepT = 1.4;
    void TwoBags() { Mouth(One(new[] { "Two teabags. In the ONE cup", "Two bags in it. I'll not be told", "Is there two teabags in that? Show me", "Two bags. One's only coloured water" }, rnd2), 3); if (barman != null) { bagsN++; bagsT = 2.4; } } double bagsT = -1;
    void TayTalk(double dt) { if (creepT > 0 && (creepT -= dt) <= 0) Mouth(Creeps, 3.4); if (bagsT > 0 && (bagsT -= dt) <= 0 && inRoom != null && !NoStaff) Chat(barman, new[] { "TWO? Are ye made o' teabags?", "Two bags. Every time. Every single time", "There's two in it, Dezzie. There's always two in it", "Ye could trot a mouse over that" }[bagsN % 4], 3.4); }
    void Sup(double l, double d, string say) { if (d > 0) Drunk_(); life = Math.Min(100, life + l); drunk = Math.Clamp(drunk + d, 0, Topped); Say(say); Synth(Sound.Wave.Sine, 220, 90, .16f, .12f, px, py); Synth(Sound.Wave.Sine, 200, 80, .16f, .12f, px, py, .3); }

    // ---- what each thing to do does
    (string, int, Action) Buy(string w, int n, Action a, string again = null) => OnTheHouse(inRoom) && n < 26 ? (w + " (on the house)", 0, () => { a(); if (again != null) Again(again); }) : (w, n, () => { if (Spend(n)) { a(); if (again != null) Again(again); } });
    void Again(string act) { if (inRoom != null && !NoStaff) Does(act); }
    void Does(string act)
    {
        var r = inRoom; if (r == null) return; var l = new List<(string words, int price, Action pick)>(); string who = barman?.Who ?? "";
        switch (act)
        {
            case "stair": ClubStairList(l); Menu("THE ROOMS", l); break; case "ruza": l.Add(Buy("Buy Ruža a coffee", 2, () => { if (clubRuza != null) Chat(clubRuza, One(new[] { "Hvala. Nobody asks", "I wash it and it is dirty. I wash it", "Eleven years I have not been home. Who is there now", "My son doesn't phone. He knows what I clean" }, rnd2), 3.4); })); Menu("RUŽA", l); break;
            case "bar" when r.Kind == "club": ClubBarList(l, act); Menu(r.Name, l); break;
            case "bar": l.Add(Buy("A pint o' stout", 5, () => Sup(12, .34, drunk > .9 ? "Whose pint was that? Mine. It was mine" : "Ahh. That's the stuff"), act)); l.Add(Buy("A half 'un", 4, () => Sup(8, .45, "It burns the whole way down, and back up"), act)); l.Add(Buy("A toasted sandwich", 5, () => Sup(40, -.1, "Ham, cheese, and the wrapper"), act)); l.Add(Buy("A mug o' tay, two bags in it, for the drive", 2, () => { Sup(5, -.4, "Ye're nearly sober. Nearly"); TwoBags(); })); l.Add(flask >= 3 ? ("The flask's full to the neck", 0, () => Again("bar")) : Buy(flask == 0 ? "A hip flask, full (for emergencies)" : "Fill the flask", flask == 0 ? 20 : 12, () => { flask = 3; Say("Three swigs. Ye'll take one when ye're near done"); }, act)); l.Add(Buy("A round for the house", 5 * Math.Max(3, crowd.Count), OnHim, null)); Trading(r.Id, l, () => Again(act)); Menu(r.Name, l); break;
            case "chips": l.Add(Buy("A bag o' chips", 6, () => Sup(100, -.15, "Vinegar on everything. Even the change"), act)); l.Add(Buy("A battered sausage", 4, () => Sup(45, -.1, "Best not to ask what's in it"), act)); l.Add(Buy("Curry chip", 7, () => Sup(100, -.3, "That'll be back to see ye later"), act)); l.Add(Buy("A pickled egg, 1996", 2, () => { life = Math.Max(8, life - 6); Say("That egg was older than Mairead"); Grunt(); }, act)); l.Add(("Salad", 0, () => { Chat(barman, "Salad. SALAD, he says!", 3); foreach (var w in crowd) w.LineT = 2; })); Trading(r.Id, l, () => Again(act)); Menu(r.Name, l); break;
            case "shop": l.Add(Buy("Tin o' beans", 2, () => Sup(25, 0, "Cold, out o' the tin, like a king"), act)); l.Add(Buy("Fig rolls, near enough in date", 3, () => Sup(30, 0, "They're holdin' together. More than ye are"), act)); l.Add(Buy("Bandages and a big plaster", 12, () => { life = 100; me.Mend(); Say("Good as new. Good as second-hand"); }, act)); l.Add(Buy("A cardigan (cross)", 25, () => Say("It's folded up. It's judgin' ye"), act)); l.Add(Buy("The Laggan Leader", 2, () => Say(One(new[] { "Front page: MAN SEEN. Page two: SAME MAN", "Front page: BULLOCK STILL AT LARGE", "Front page: BRIDGE TO CLOSE FOR OPENIN'", "Yer own face on it. Not yer good side" }, rnd2)), act)); l.Add(Buy("Strong tay, a flask of it (two bags)", 4, () => { Sup(10, -.8, "Sober. It's not all it's made out to be"); TwoBags(); })); Trading(r.Id, l, () => Again(act)); Menu(r.Name, l); break;
            case "post": l.Add((pensionDay == days ? "Yer pension (ye've had it the day)" : "Lift yer pension", 0, () => { if (pensionDay == days) { Chat(barman, "Ye got it this mornin'. I seen ye spend it", 3); return; } if (played - pensionAt < 1200) { Chat(barman, "Sleepin' till the morra doesn't make it Thursday. Come back later", 3.4); return; } pensionDay = days; pensionAt = played; int n = 45; Earn(n); Say($"€253.30, less a fine, less a fine for the fine: €{n}"); })); l.Add(Buy("One stamp", 1, () => Say("Ye licked it. There's nowhere to put it"), act)); l.Add(Buy("Write to the Department", 2, () => Chat(barman, "They wrote back already. It says NO", 3.2))); l.Add(Buy("A money order, to yerself", 10, () => { Earn(9); Say("Nine euro. There's a charge"); }, act)); l.Add(("Ask what's in the parcel", 0, () => Chat(barman, One(new[] { "It's private. It's a leg o' lamb", "It's been tickin' since Monday", "It's for the guards. It's biscuits" }, rnd2), 3))); Trading(r.Id, l, () => Again(act)); Menu(r.Name, l); break;
            case "bets": if (play != null) return; for (int i = 0; i < 8; i++) { int k = i; l.Add(($"{Title(Inn.Nags[k])}   {Odds[k]}/1", 0, () => Stake(k))); } l.Add(("The fruit machine's safer", 0, null)); Trading(r.Id, l, () => Again(act)); Menu("THE 3.15 AT THE LONG FIELD", l); break;
            case "bingo": l.Add(Buy("One book, eyes down", 5, () => PlayStart(new Eyes_()))); l.Add(Buy("Tay (two bags) and a bun", 2, () => { Sup(25, -.1, "The bun was a donation. In 2004"); TwoBags(); })); l.Add(Buy("Something for the roof", 5, () => Chat(barman, "God bless ye. It'll be a slate", 3))); Trading(r.Id, l, () => Again(act)); Menu(r.Name, l); break;
            case "guns": Shoppin(); break;
            case "garda" when r.Blitmans: BlitmanList(l, act); Menu("SERGEANT BLITMAN", l); break;
            case "garda":
                int fine = 60 * stars; if (stars > 0) l.Add(($"Pay the fine, quietly (they'll forget {(stars == 1 ? "it" : "them")})", fine, stars > 2 ? () => Chat(barman, "It's gone past fines, Dezzie", 3) : () => { if (Spend(fine)) { Forgiven("Paid in full. No receipt"); raidOn = false; } })); l.Add(("Report a crime", 0, () => Chat(barman, One(new[] { "Was it you? It was. It usually is", "Fill in the form. We're out o' the form", "Yer own crime? That's a different window" }, rnd2), 3.4))); l.Add(Buy("Give to the Biscuit Fund", 5, () => { biscuits += 5; heat = Math.Max(0, heat - .8); Chat(barman, $"That's €{3 + biscuits}. Only 3,999,000 to go", 3.4); }, act)); l.Add(("Hand yerself in", 0, () => { Say("Sure ye never meant it. Or did ye?"); liftT = -1; Lift(); })); GunsBack(l); l.Add(("Ask to use the toilet", 0, () => Chat(barman, "Can ye not READ?", 2.6))); Menu("GARDA STATION", l); break;
            case "darts": foreach (int n in new[] { 0, 10, 50 }) { int s = n; l.Add((n == 0 ? "For the honour of it" : n == 10 ? "For a tenner" : "For the messages money", n, () => PlayStart(new Arrows { Stake = s }))); } Menu("101, AGAINST OUL' MICKEY", l); break;
            case "bandit": PlayStart(new Reels()); break;
            case "creeps": Mouth(Creeps, 9); break; case "bags": TwoBags(); break; case "kettle": Sup(20, -.3, "Tay ye could stand a spoon in"); TwoBags(); break;
            case "stash": if (stashDay >= 0) { Say("It says NOT MONEY. It's tellin' the truth now"); break; } stashDay = days; Earn(35); Say("There was money in it! Who'd have thought"); break;
            case "tin": Say(One(new[] { "There's no biscuits in it. There's a parkin' ticket. It's yers", "Buttons. It's always buttons", "One fig roll, and a note: I COUNTED THEM, DA" }, rnd2)); break;
            case "bed": if (stars > 0) { Say("Ye can't sleep wi' that racket outside"); break; } Sleep(); break;
        }
    }
    int biscuits; static string Title(string s) => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant());
    void OnHim() { life = Math.Min(100, life + 12); drunk = Math.Min(Topped, drunk + .3); Drunk_(); Say("A round for the house! They'll never believe it"); int n = 0; foreach (var w in crowd) if (!w.Staff && w.Mood == Mood.Calm) { w.SipT = -.2 - rnd2.NextDouble(); if (n++ < 2) Chat(w, n == 1 ? "Good man, Dezzie! I never said a word against ye" : "Is he dyin'?", 3.6); if (w.Held == null) Hand(w, 0); } }
    void Shoppin()
    {
        var l = new List<(string words, int price, Action pick)>(); foreach (var (id, name, price, fillPrice, fill) in GunList()) { if (!HasGun(id)) l.Add(Buy(name, price, () => { GiveGun(id, fill); Say(name + ". Mind yer toes"); Break(true); }, "guns")); else if (GunFull(id)) l.Add(($"{name}: ye couldn't carry any more", 0, () => Again("guns"))); else l.Add(Buy($"{name}: {fill} more rounds", fillPrice, () => { GiveGun(id, fill); Break(false); }, "guns")); }
        if (l.Count == 0) l.Add(("Nothin' in. The van went intil the Foyle", 0, () => Chat(barman, "Come back when the tide's out", 3))); l.Add(Buy("Wellies (one left, and it's a left)", 9, () => Say("It's a grand fit on the one foot"), null)); l.Add(Buy("A wooden duck", 15, () => Chat(barman, "He's called Declan. Mind him", 3), null)); Menu(inRoom.Name, l);
    }
    void Sleep()
    {
        if (dimT >= 0) return; dimTo = null; dimT = 0; dimSwap = false; dimRest = () => { double from = hour; hour = hour is > 5 and < 17 ? 21 : 8; if (hour == 8 && from >= 17) days++; hourSeen = hour; EachOf(() => { life = 100; wind = 1; drunk = 0; me.Mend(); pvx = pvy = 0; }); SetNight(true); roomHour = null; Banner(hour == 8 ? "MORNIN'" : "EVENIN'", hour == 8 ? "Ye slept like a man wi' nothin' on his conscience" : "Ye slept through the whole day. Again"); Slept?.Invoke(); };
    }
    Action dimRest;

    // ---------------------------------------------------------------- the till
    // how long they take to fill the bag, and what they say about it: at the start, on the way, when it's full, and when he's to be put out
    static readonly (double secs, string open, string[] mid, string end, string back)[] How = {
        (5, "TAKE IT! TAKE THE STAMPS! TAKE THE SCALES!", new[] { "There's a fiver! There's a button! There's another button!" }, "That's everybody's pension! ...Includin' yours!", "HELP! HELP! He's got a face on him!"), (6.5, "Are ye SERIOUS, Dezzie?", new[] { "Yer mother would be MORTIFIED." }, "RIGHT. That's it. Where's me good pan?", "Ye're barred! Till Friday!"),
        (6.5, "Easy now. Easy. I'm gettin' it.", new[] { "Yer tab's still open, mind." }, "Ye'll be back in the mornin' for a cure, I suppose", "Not in MY bar, ye don't!"), (6, "Oh! Oh, Daddy! Oh, the CARDIGANS!", new[] { "Take the beans! Take ALL the beans!" }, "I seen nothin'. I was on the floor.", "DADDY!"), (7.5, "The TICKET MONEY? Have ye no shame?", new[] { "It's for the ROOF, Dezzie!", "God's watchin'. So's Bridget." }, "LADIES! HE'S TAKIN' THE JACKPOT!", "LADIES! GET HIM!"), (4.5, "Mind the float. It's mostly washers.", new[] { "It's in the drawer. The drawer sticks" }, "Same time next week?", "Now ye've done it, hi"), (6, "You rob ME? Do you know who my mother is?", new[] { "Is not even the good money. Take, take" }, "Bogdan will remember your shoes", "Now we see who is funny!") };
    static int Manner(Room r) => r.Kind switch { "post" => 0, "chipper" => 1, "pub" => 2, "shop" => 3, "bingo" => 4, "club" => 6, _ => 5 };
    (int lo, int hi) Takings(Room r) => r.Kind switch { "post" => (180, 260), "chipper" => (90, 140), "pub" => (120, 200), "shop" => (100, 160), "bingo" => (220, 320), "bookies" => (240, 380), "guns" => (160, 260), "club" => (60, 140), _ => (0, 0) };
    double HourAll => played / 60;   // (by how long he's been playing, not by the clock: sleeping doesn't fill a till)
    bool TillLeft(Room r) => r.Spots.ContainsKey("till") && HourAll >= shutTill.GetValueOrDefault(r.Id, -99);
    void Cash(Room r) { var (a, b) = Takings(r); shutTill[r.Id] = HourAll + 24; TillDone(); int n = rnd2.Next(a, b + 1); Earn(n); At("paper", px, py, .9f); Synth(Sound.Wave.Sine, 2100, 2000, .3f, .15f, px, py); }
    void Grab(Room r) { if (Owns(r.Id)) { Say("Ye own it, ye clown"); return; } if (!TillLeft(r)) { Say("Ye cleaned it out already, ye clown"); return; } Cash(r); Crime(px, py, 1.6); }
    /// who has he the gun on?
    Walker Aimed() { if (!GunOut || !aiming || barman == null || inRoom == null || inRoom.Kind == "garda") return null; double d = Far(px, py, barman.X, barman.Y); return d < 135 && Math.Abs(CarSim.WrapA(Math.Atan2(barman.Y - py, barman.X - px) - yaw)) < Math.Max(.16, 12 / d) ? barman : null; }
    void Threat(double dt)
    {
        var w = Aimed(); var r = inRoom; if (robId != r.Id) { robId = r.Id; robT = 0; robLine = 0; } if (w == null || w.Mood != Mood.Calm || w.GunT > 0 || w.Nerve > 0) { robT = Math.Max(0, robT - dt * .7); if (robT == 0) robLine = 0; return; }
        if (Owns(r.Id)) { if (robLine == 0) { robLine = 9; Chat(w, "Ye OWN it, Dezzie. Ye're robbin' yerself", 3); } return; } if (!TillLeft(r)) { if (robLine == 0) { robLine = 9; Chat(w, "Ye cleaned us out already, ye clown!", 3); } w.HandsUp = .4; return; } var q = How[Manner(r)]; robFor = q.secs; if (robT == 0) { Chat(w, q.open, 3); robLine = 1; Crime(px, py, .9); foreach (var o in crowd) if (!o.Staff && o.Mood == Mood.Calm && rnd2.NextDouble() < .3) { o.Mood = Mood.Flee; o.T = 9; } } robT += dt; w.HandsUp = robT < 1.1 ? .3 : 0; w.LineT = 6; if (robT > 1.1) w.Speed = 0;
        if (robLine == 1 && robT > q.secs * .4) { robLine = 2; Chat(w, One(q.mid, rnd2), 2.8); var o = crowd.Find(c => !c.Staff && c.Mood == Mood.Calm); if (o != null) Chat(o, One(new[] { "HE'S ROBBIN' THE PLACE!", "I'm not here! I was never here!", "Not me handbag!", "Is this on the telly?", "Ah Dezzie, no.", "Somebody ring somebody!" }, rnd2), 3); if (Temper(r.Id) == "gun" && rnd2.NextDouble() < .55) { w.GunT = .9; robT = 0; return; } }
        if (robT < q.secs) return; robT = 0; robLine = 0; Cash(r); Crime(px, py, 2.6); Chat(w, q.end, 3.4); if (Temper(r.Id) == "fists" && rnd2.NextDouble() < .6) { w.Mood = Mood.Fight; w.T = 40; w.Pose = null; } else if (Temper(r.Id) == "scared") w.Nerve = 8;
    }

    // ---------------------------------------------------------------- things that take a while: darts, a race, the bingo, the fruit machine
    abstract class Pastime { public Main M; public virtual void Begin() { } public abstract bool Step(double dt); public virtual void Press() { } public virtual bool Camera(double dt) => false; public abstract void Draw(Piece p); public abstract long Seen(); public virtual void Over() { } /* can he walk away from it? Not from a race: his money's on it */ public virtual bool Leave => true; protected static float Gauss(Random r) => (float)(Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(Math.Tau * r.NextDouble())); }
    static readonly int[] Odds = { 2, 8, 3, 12, 5, 33, 20, 100 };
    void Stake(int horse) { var l = new List<(string words, int price, Action pick)>(); foreach (int n in new[] { 5, 20, 50, 100 }) { int s = n; l.Add(Buy($"€{n} on the nose, to win €{n * Odds[horse]}", n, () => PlayStart(new Gallop { Horse = horse, Bet = s }))); } l.Add(("I'm only lookin'", 0, null)); Menu(Inn.Nags[horse], l); }

    sealed class Gallop : Pastime
    {
        public override bool Leave => false; public int Horse, Bet; double at, say; int won = -1, line; readonly double[] go = new double[8], pace = new double[8], wave = new double[8]; const double Long = 11; static readonly string[] Coat = { "8a4a20", "2a2422", "b8864a", "6a6a70", "c8a070", "4a2c1a", "e0dcd0", "9a5a30" };
        public override void Begin() { double sum = 0; foreach (int o in Odds) sum += 1.0 / (o + 1); double q = M.rnd2.NextDouble() * sum; for (int i = 0; i < 8 && won < 0; i++) if ((q -= 1.0 / (Odds[i] + 1)) <= 0) won = i; if (won < 0) won = 0; for (int i = 0; i < 8; i++) { pace[i] = i == won ? 1 : .86 + .12 * M.rnd2.NextDouble(); wave[i] = M.rnd2.NextDouble() * 6; } M.Say("They're off! Most o' them"); M.At("horn_van", M.px, M.py, .3f, 1.5f); }
        public override bool Step(double dt)
        {
            at += dt; double u = Math.Min(1, at / Long); for (int i = 0; i < 8; i++) go[i] = Math.Clamp(pace[i] * u + .05 * Math.Sin(u * 9 + wave[i]) * Math.Sin(u * Math.PI), 0, 1); if (at < Long && (say -= dt) < 0) { say = 2.4; int a = 0, z = 0; for (int i = 1; i < 8; i++) { if (go[i] > go[a]) a = i; if (go[i] < go[z]) z = i; } string A = Title(Inn.Nags[a]), Z = Title(Inn.Nags[z]); M.Note((line++ % 5) switch { 0 => $"{A} away like a bailiff. {Z} is facin' the wrong way", 1 => $"{A} from nobody in particular, {Z} stopped to eat somethin'", 2 => $"It's {A}! {Z}'s jockey is walkin'", 3 => $"Roun' the bend, them that can bend. {A} in front", _ => $"{A} for the line, and {Z} for the glue" }); }
            if (at >= Long && line < 90) { line = 99; bool y = won == Horse; if (y) { M.Earn(Bet * (Odds[Horse] + 1)); M.Banner("A WINNER", $"{Title(Inn.Nags[won])} at {Odds[won]} to 1. They're checkin' the horse"); } else M.Note($"{Title(Inn.Nags[won])} has it. Yer own one's bein' looked at by a vet"); } return at < Long + 4;
        }
        public override long Seen() => (long)(at * 30);
        public override void Draw(Piece p) { const float W = 620, row = 34; float x = M.page.X - Edge - W, y = M.page.Y / 2 - 190; p.Plate(new Rect2(x, y, W, 64 + row * 8 + 12), Stamp.Ink, 12, 3, Stamp.Cream); p.Text(Piece.Tight, "THE 3.15 AT THE LONG FIELD", x + 20, y + 42, 34, Stamp.Whin); y += 58; for (int i = 0; i < 8; i++) { float cy = y + i * row + row / 2; p.DrawRect(new Rect2(x + 10, y + i * row + 1, W - 20, row - 2), new Color(i % 2 == 0 ? "2c6a34" : "33783c")); if (i == Horse) p.DrawRect(new Rect2(x + 10, y + i * row + 1, W - 20, row - 2), Stamp.Whin, false, 3); p.Text(Piece.Bold, Title(Inn.Nags[i]), x + 18, cy + 7, 18, new Color(1, 1, 1, .55f)); float hx = x + 40 + (W - 110) * (float)go[i], hop = (float)Math.Abs(Math.Sin(at * 9 + wave[i])) * 4; var c = new Color(Coat[i]); p.DrawCircle(new(hx, cy - hop), 9, c); p.DrawCircle(new(hx + 14, cy - hop), 9, c); p.DrawLine(new(hx + 18, cy - 4 - hop), new(hx + 29, cy - 13 - hop), c, 7); p.DrawCircle(new(hx + 32, cy - 13 - hop), 5, c); for (int k = 0; k < 4; k++) { float s = (float)Math.Sin(at * 18 + k * 1.7 + wave[i]) * 6; p.DrawLine(new(hx - 5 + k * 7, cy + 5 - hop), new(hx - 5 + k * 7 + s, cy + 15 - hop), c, 3); } p.DrawCircle(new(hx + 6, cy - 14 - hop), 5, Color.FromHsv(i / 8f, .8f, .9f)); } p.DrawRect(new Rect2(x + W - 34, y, 4, row * 8), Colors.White); }
    }
    sealed class Reels : Pastime
    {
        static readonly (string s, string c, int pay)[] Sorts = { ("SPUD", "c89a5a", 4), ("SHEEP", "f0f0e8", 8), ("PINT", "3a1c0a", 12), ("BOOT", "6a4a2a", 20), ("HAM", "e88a9a", 40), ("7", "e02a2a", 100) }; static readonly int[] Weight = { 30, 25, 19, 13, 9, 4 }; readonly int[] on = { 5, 5, 5 }; double spin = -1, at, said; string say = "€1 a go"; double x0, y0;
        int Roll() { int q = M.rnd2.Next(100); for (int i = 0; i < 6; i++) if ((q -= Weight[i]) < 0) return i; return 0; } public override void Begin() { x0 = M.px; y0 = M.py; }
        public override void Press() { if (spin >= 0) return; if (!M.Spend(1)) { say = "Ye're skint"; return; } for (int i = 0; i < 3; i++) on[i] = Roll(); spin = 0; say = ""; M.At("tick", M.px, M.py, 1, .5f); }
        public override bool Step(double dt) { at += dt; if (spin >= 0) { double was = spin; spin += dt; for (int i = 0; i < 3; i++) if (was < .7 + i * .45 && spin >= .7 + i * .45) M.At("tick", M.px, M.py, 1, .8f + i * .1f); if ((said -= dt) < 0) { said = .06; M.Synth(Sound.Wave.Square, 300, 280, .03f, .015f, M.px, M.py); } if (spin > 1.7) { spin = -1; int win = on[0] == on[1] && on[1] == on[2] ? Sorts[on[0]].pay : on[0] == on[1] || on[1] == on[2] || on[0] == on[2] ? 1 : 0; if (win > 0) { M.Earn(win); for (int i = 0; i < Math.Min(12, win); i++) M.Synth(Sound.Wave.Square, 900 + i * 60, 900 + i * 60, .06f, .05f, M.px, M.py, i * .07); } say = win > 1 ? $"€{win}! It's a fix!" : win == 1 ? "Yer euro back" : One(new[] { "Not a sausage", "So close. Not close", "It's due. It's always due" }, M.rnd2); } } return Far(M.px, M.py, x0, y0) < 14; }
        public override long Seen() => spin >= 0 ? (long)(at * 24) : -1 - say.GetHashCode() * 100L - M.money;
        public override void Draw(Piece p) { const float W = 520; float x = M.page.X / 2 - W / 2, y = M.page.Y - 420; p.Plate(new Rect2(x, y, W, 236), Stamp.Ink, 14, 3, Stamp.Whin); p.Text(Piece.Tight, "PUDDIN' PAYS", x + W / 2, y + 44, 38, Stamp.Whin, .5f); for (int i = 0; i < 3; i++) { bool go = spin >= 0 && spin < .7 + i * .45; var q = Sorts[go ? (int)(at * 17 + i * 2) % 6 : on[i]]; var r = new Rect2(x + 22 + i * 162, y + 62, 152, 96); p.Plate(r, Stamp.Cream, 8, 3, new Color("8a7a4a")); p.Text(Piece.Tight, q.s, r.Position.X + 76, r.Position.Y + 66, q.s.Length > 4 ? 46 : 54, new Color(q.c == "f0f0e8" ? "5a6a6a" : q.c), .5f); } p.Text(Piece.Bold, say, x + W / 2, y + 188, 24, Stamp.Cream, .5f); float k = x + 90; k += p.Key(M.byPadNow ? M.bottom : "E", k, y + 212, 30) + 8; k += p.Text(Piece.Bold, "Spin, €1", k, y + 219, 20, Stamp.Cream) + 40; k += p.Key(M.byPadNow ? M.right : "Esc", k, y + 212, 30) + 8; p.Text(Piece.Bold, "Walk away", k, y + 219, 20, Stamp.Cream); }
    }
    bool byPadNow => byPad;
    sealed class Eyes_ : Pastime
    {
        readonly List<int> bag = new(), called = new(); readonly int[][] cards = new int[4][]; double next = 2.5, lateT; int done = -1; bool over; double end; string word = "Eyes down"; static readonly string[] Nick = { "", "Dezzie's IQ", "One little duck", "Cup o' tay", "The bedroom door. Knock", "Man alive, barely", "Half a dozen eggs, 1996", "Lucky. For some", "Garden gate. Stolen", "Doctor's orders", "Dezzie's den", "Legs eleven", "One dozen", "Unlucky, like the roof", "Valentine's. Alone", "Young and keen, once", "Never been kissed", "Dancin' queen. Bridget", "Comin' of age", "Goodbye teens", "One score", "Key o' the door. Changed", "Two wee ducks", "The Lord's my shepherd", "Two dozen", "Duck and dive", "Pick and mix", "Gateway to Strabane", "Overweight", "Rise and shine", "Dirty Gertie" };
        public override void Begin() { var r = M.rnd2; for (int i = 1; i <= 30; i++) bag.Add(i); for (int c = 0; c < 4; c++) { var l = new List<int>(bag); cards[c] = new int[6]; for (int i = 0; i < 6; i++) { int k = r.Next(l.Count); cards[c][i] = l[k]; l.RemoveAt(k); } Array.Sort(cards[c]); } }
        bool Full(int c) { foreach (int n in cards[c]) if (!called.Contains(n)) return false; return true; }
        public override void Press() { if (over) return; if (Full(0)) { over = true; end = 3.5; word = "HOUSE! €25!"; M.Earn(25); M.Banner("HOUSE!", "Bridget's not talkin' to ye"); } else { word = "FALSE CALL! That's €10, and yer name"; if (M.money >= 10) M.Spend(10); over = true; end = 3; M.Chat(M.barman, "Shoutin' wrong! At YOUR age!", 3); } }
        public override bool Step(double dt)
        {
            if (over) return (end -= dt) > 0; if (done < 0) for (int c = 0; c < 4; c++) if (Full(c)) { done = c; lateT = c == 0 ? 4 : 2.2; break; } if (done >= 0 && (lateT -= dt) < 0) { over = true; end = 3.5; word = done == 0 ? "Ye had it! Ye never shouted!" : done == 1 ? "HOUSE! Bridget. Again." : "HOUSE! Somebody's granda"; M.Note(word); return true; }
            if ((next -= dt) < 0 && bag.Count > 0) { next = 1.9; int k = M.rnd2.Next(bag.Count), n = bag[k]; bag.RemoveAt(k); called.Add(n); word = $"{Nick[n]}: {n}"; M.Synth(Sound.Wave.Sine, 700, 690, .1f, .06f, M.px, M.py); } return M.crowd.Count > 0 || !M.NoStaff;
        }
        public override long Seen() => called.Count * 10 + (over ? 5 : 0) + word.GetHashCode() * 1000L;
        public override void Draw(Piece p) { const float W = 520; float x = M.page.X - Edge - W, y = M.page.Y / 2 - 150; p.Plate(new Rect2(x, y, W, 290), Stamp.Paper, 12, 4, new Color("8c1d62")); p.Plate(new Rect2(x + 4, y + 4, W - 8, 62), new Color("8c1d62"), 9); int z = 30; while (z > 14 && Piece.Wide(Piece.Bold, word, z) > W - 40) z--; p.Text(Piece.Bold, word, x + W / 2, y + 45, z, new Color("ffe060"), .5f); for (int i = 0; i < 6; i++) { float cx = x + 24 + i % 3 * 160, cy = y + 80 + i / 3 * 74; bool hit = called.Contains(cards[0][i]); p.Plate(new Rect2(cx, cy, 150, 66), Colors.White, 6, 2, Stamp.Ink); if (hit) p.DrawCircle(new(cx + 75, cy + 33), 28, new Color(.9f, .1f, .5f, .75f), true, -1, true); p.Text(Piece.Tight, cards[0][i].ToString(), cx + 75, cy + 51, 50, Stamp.Ink, .5f); } float k = x + 24; k += p.Key(M.byPadNow ? M.bottom : "E", k, y + 256, 34) + 10; p.Text(Piece.Bold, "Shout HOUSE, when ye've all six", k, y + 264, 23, Stamp.Ink); }
    }
    static Mesh arrow; static Material arrowMat;
    sealed class Arrows : Pastime
    {
        public int Stake; readonly int[] left = { 101, 101 }; int who, thrown, turnFrom = 101; float cx, cy = 1; Vector2 board, oche, f; double yaw0, pitch0, gaze0, fly = -1, wait = .8, at, over = -1; Vector2 hit; string word = "Yer throw"; readonly List<MeshInstance3D> stuck = new(); const float R = 7.09f; static readonly int[] Ns = { 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5, 20, 1, 18, 4, 13 }; Vector2 aim; bool trigger; public int[] Left => left; public int Who => who; public bool Done => over >= 0;
        public override void Begin()
        {
            var r = M.inRoom; board = r.Spots["board"]; oche = r.Spots["oche"]; f = (board - oche).Normalized(); yaw0 = M.yaw; pitch0 = M.pitch; gaze0 = M.gaze; M.lmb = false; M.px = r.X + oche.X; M.py = r.Y + oche.Y; M.pface = Math.Atan2(f.Y, f.X); M.pvx = M.pvy = 0;
            if (arrow == null) { var k = new Kit(); k.Tip(0, 0, 0, Vector3.Back, -HalfPi); k.Turned(0, -.2f, 0, Inn.Steel, 6, 0, 0, .07f, .1f, .07f, .8f); k.Turned(0, .6f, 0, Inn.Brass, 7, .1f, 0, .17f, .2f, .17f, 1.2f, .08f, 1.4f, .07f, 2.2f); for (int i = 0; i < 2; i++) { k.Put(0, 0, 0, i * HalfPi); k.Box(0, 2.1f, 0, .95f, 1, .05f, Kit.Of(0, "e02a2a", .2f, .15f)); k.Back(); } k.Back(); arrow = k.Mesh(); var m = new ShaderMaterial { Shader = M.world.Sh("room") }; m.SetShaderParameter("stuff", Stuff.Sheet()); m.SetShaderParameter("box", new Vector4(1e4f, 1e4f, 1e4f, 1)); arrowMat = m; }
            if (Stake > 0) M.Spend(Stake); M.Say("Nearest to nothin' wins. No doubles, we're not professionals");
        }
        static int Score(Vector2 h) { float r = h.Length() / R; if (r < .033f) return 50; if (r < .075f) return 25; if (r > .79f) return 0; int n = Ns[((int)Math.Round(Math.Atan2(-h.Y, h.X) / Math.Tau * 20) % 20 + 20) % 20]; return r is > .46f and < .51f ? n * 3 : r > .74f ? n * 2 : n; }
        public override void Press() { if (who != 0 || fly >= 0 || wait > 0 || over >= 0) return; hit = aim + new Vector2(Gauss(M.rnd2), Gauss(M.rnd2)) * .28f; Throw(); }
        void Throw() { fly = 0; var o = new MeshInstance3D { Mesh = arrow, MaterialOverride = arrowMat }; M.root.AddChild(o); stuck.Add(o); M.Synth(Sound.Wave.Band, 700, 1800, .1f, .12f, M.px, M.py); }
        Vector3 On(Vector2 h, float back) { var r = new Vector2(-f.Y, f.X); return new((float)M.inRoom.X + board.X + r.X * h.X - f.X * back, (float)Feel.RoomZ + 33 + h.Y, (float)M.inRoom.Y + board.Y + r.Y * h.X - f.Y * back); }
        public override bool Step(double dt)
        {
            at += dt; wait -= dt; double pull = Axis(JoyAxis.TriggerRight); if (M.lmb || pull > .5 && !trigger) Press(); trigger = pull > .5; M.lmb = false;
            if (fly >= 0) { fly += dt * 4.5; float u = (float)Math.Min(1, fly); var a = On(new Vector2(3, -6), 32); var b = On(hit, 0); var p = a.Lerp(b, u) + Vector3.Up * (4 * u * (1 - u)); var way = new Vector3(f.X, 0, f.Y); stuck[^1].Transform = new Transform3D(new Basis(-way, Vector3.Up, (-way).Cross(Vector3.Up)), p); if (u >= 1) { fly = -1; Land(); } }
            if (over >= 0) return (over -= dt) > 0; if (who == 1 && fly < 0 && wait < 0) { double s = 1.5; var to = left[1] <= 20 ? Spot(left[1]) : new Vector2(0, R * .6f); hit = to + new Vector2(Gauss(M.rnd2), Gauss(M.rnd2)) * (float)s; Throw(); wait = 9; } return true;
        }
        static Vector2 Spot(int n) { int i = Array.IndexOf(Ns, n); double a = i * Math.Tau / 20; return new Vector2((float)Math.Cos(a), -(float)Math.Sin(a)) * R * .62f; }
        void Land()
        {
            int s = Score(hit); M.At("tick", M.px, M.py, 1, .6f); M.Synth(Sound.Wave.Sine, 190, 90, .08f, .3f, M.px, M.py); thrown++; string name = who == 0 ? "" : "Mickey: "; if (hit.Length() > R) word = name + (hit.Length() > 11 ? "in the wall" : "off the board"); else word = name + (s == 50 ? "BULL!" : s.ToString()); bool turn = thrown >= 3;
            if (s > left[who]) { left[who] = turnFrom; word = name + "bust, too many"; turn = true; } else left[who] -= s; wait = .7;
            if (left[who] == 0) { over = 4.5; if (who == 0) { if (Stake > 0) M.Earn(Stake * 2); M.Banner("GAME SHOT", Stake > 0 ? $"Oul' Mickey's payin' ye €{Stake}. In coppers" : "Oul' Mickey says it was the light"); } else M.Banner("BATE BY MICKEY", "He's eighty-four, and he has the one eye"); return; }
            if (turn) { who ^= 1; thrown = 0; turnFrom = left[who]; wait = 1.5; clear = true; }
        }
        bool clear;
        public override bool Camera(double dt)
        {
            if (clear && wait < .2) { clear = false; foreach (var o in stuck) o.QueueFree(); stuck.Clear(); word = who == 0 ? "Yer throw" : "Oul' Mickey's throwin'"; }
            // the mouse has moved the way he looks: take that for where he's aimin'
            cx += (float)(CarSim.WrapA(M.yaw - yaw0) * 16 + Curve(Axis(JoyAxis.LeftX), .15, 1.4) * 8 * dt + Curve(Axis(JoyAxis.RightX), .15, 1.4) * 8 * dt + ((K(Key.D) || K(Key.Right) ? 1 : 0) - (K(Key.A) || K(Key.Left) ? 1 : 0)) * 5 * dt); cy -= (float)((M.pitch - pitch0 + M.gaze - gaze0) * 16 + Curve(Axis(JoyAxis.LeftY), .15, 1.4) * 8 * dt + Curve(Axis(JoyAxis.RightY), .15, 1.4) * 8 * dt + ((K(Key.S) || K(Key.Down) ? 1 : 0) - (K(Key.W) || K(Key.Up) ? 1 : 0)) * 5 * dt); M.yaw = yaw0; M.pitch = pitch0; M.gaze = gaze0; cx = Math.Clamp(cx, -9, 9); cy = Math.Clamp(cy, -9, 9); float w = (float)(.75 + 1.6 * Math.Min(1.6, M.drunk)); aim = new(cx + w * (float)(Math.Sin(at * 1.7) + .5 * Math.Sin(at * 3.1 + 1)), cy + w * (float)(Math.Sin(at * 1.3 + 2) + .5 * Math.Sin(at * 2.7)));
            M.me.Show(M.px, M.py, Feel.RoomZ, M.pface, 0, dt); M.me.Cut(true); M.gun.Visible = M.dot.Visible = false; var e = On(new Vector2(0, -3), 31); var to = On(Vector2.Zero, 0); M.cam.Position = e / U; M.cam.LookAt(to / U); M.cam.Fov = 38; return true;
        }
        public override long Seen() => HashCode.Combine(left[0], left[1], who, thrown, word, (int)(aim.X * 40), (int)(aim.Y * 40), over >= 0);
        public override void Draw(Piece p)
        {
            float x = M.page.X - Edge - 330, y = 210; p.Plate(new Rect2(x, y, 330, 300), new Color("1f2a26"), 8, 8, new Color("7a4a20")); p.Text(Art.Hand ?? Piece.Bold, "DEZZIE", x + 90, y + 50, 32, Stamp.Cream, .5f); p.Text(Art.Hand ?? Piece.Bold, "MICKEY", x + 242, y + 50, 32, Stamp.Cream, .5f); p.DrawLine(new(x + 165, y + 20), new(x + 165, y + 190), new Color(1, 1, 1, .5f), 2); p.DrawLine(new(x + 20, y + 64), new(x + 310, y + 64), new Color(1, 1, 1, .5f), 2); for (int i = 0; i < 2; i++) p.Text(Art.Hand ?? Piece.Bold, left[i].ToString(), x + 90 + i * 152, y + 146, 58, i == who ? Stamp.Whin : Stamp.Cream, .5f); p.Text(Piece.Bold, word, x + 165, y + 222, 24, Stamp.Cream, .5f); for (int i = 0; i < 3 - thrown; i++) p.DrawLine(new(x + 110 + i * 40, y + 270), new(x + 134 + i * 40, y + 246), Stamp.Red, 5); float k = x; y += 330; k += p.Key(M.byPadNow ? M.bottom : "Click", k, y, 32) + 9; k += p.Text(Piece.Bold, "Throw", k, y + 8, 22, Stamp.Cream, 0, 6) + 24; k += p.Key(M.byPadNow ? M.right : "Esc", k, y, 32) + 9; p.Text(Piece.Bold, "Walk off", k, y + 8, 22, Stamp.Cream, 0, 6);
            if (who == 0 && fly < 0 && over < 0) { var q = M.OnPage(On(aim, .5f) / U); p.DrawArc(q, 15, 0, MathF.Tau, 32, Stamp.Ink, 6, true); p.DrawArc(q, 15, 0, MathF.Tau, 32, Stamp.Whin, 3, true); p.DrawCircle(q, 3, Stamp.Whin); }
        }
        public override void Over() { foreach (var o in stuck) o.QueueFree(); stuck.Clear(); M.me.Cut(M.first); M.yaw = Math.Atan2(f.Y, f.X); }
    }
}
