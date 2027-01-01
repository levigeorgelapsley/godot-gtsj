using Godot;
using System;
using System.Collections.Generic;

/// Every job there is, who gives it, where, and all that's said. The story: Councillor Magnus Tallow has cut the pensions and is selling the books to the Duchess, who runs the Derry quays with the Boke brothers. Dezzie takes it badly.
/// The first of these people and a good many of their lines are the browser game's (game/story.js, worldtalk.js). They're all made up
public partial class Main
{
    readonly List<Job> jobs = new();
    /// who they are: what they're called, which of the people they look like (1 granny, 2 farmer, 3 9 women, 4 8 men, 5 lad, 7 priest), and where they stand (null: only when a job wants them)
    static readonly Dictionary<string, (string name, int kind, string at)> People_ = new()
    {
        ["dezzie"] = ("Dezzie", 0, null), /* his son, and his son's son, who's twenty-two */ ["dermie"] = ("Dermie", 4, "dermies"), ["noah"] = ("Noah", 5, null), ["bridie"] = ("Bridie", 1, "start"), ["nuala"] = ("Nuala", 3, "post"), ["packie"] = ("Big Packie", 2, "packie"), ["mairead"] = ("Mairead", 9, "chipper"), ["ciaran"] = ("Young Ciarán", 5, "ciaran"), ["rosaleen"] = ("Big Rosaleen", 3, "pub_carrigans"), ["fintan"] = ("Father Fintan", 7, "killea"),
        ["concepta"] = ("Concepta", 1, "courthouse"), ["philomena"] = ("Hughie's mammy", 1, "pub_lifford"), ["oonagh"] = ("Oonagh Bap", 9, "bapvan"), ["eugene"] = ("Eugene", 8, "garda"), ["dolores"] = ("Dolores", 3, "pub_strabane"), ["jimmy"] = ("Jimmy the Fridge", 5, "racers"),
        ["hughie"] = ("Wee Hughie", 4, null), ["tallow"] = ("Councillor Tallow", 8, null), ["duchess"] = ("The Duchess", 9, null), ["bigboke"] = ("Big Boke", 4, null), ["weeboke"] = ("Wee Boke", 5, null), ["thonboy"] = ("Thon boy", 5, null), ["runner"] = ("The man in the wee grey car", 4, null), ["keeper"] = ("The bookkeeper", 8, null), ["driver"] = ("The Duchess's driver", 5, null), ["clerk"] = ("The wee clerk", 8, null),
        ["granny1"] = ("Attracta", 1, null), ["granny2"] = ("Dympna", 1, null), ["granny3"] = ("Assumpta", 1, null), ["fare"] = ("The fare", 4, null), ["shane"] = ("Shane", 5, null), ["neily"] = ("Neily", 2, null), ["goon"] = ("One of the Bokes' men", 4, null), ["man"] = ("Your man", 4, null), ["woman"] = ("A wee woman", 1, null),
        ["goretti"] = ("Goretti", 3, "shop_letterkenny"), ["caolan"] = ("Caolan", 5, "pub_letterkenny"), ["vapeman"] = ("Yer man wi' the vapes", 4, null), ["fergal"] = ("Big Fergal", 5, null), ["oran"] = ("The quiet one", 5, null), ["sadie"] = ("Sadie", 1, "chipper_letterkenny"), ["malachy"] = ("Malachy", 8, "pub_letterkenny2"), ["examiner"] = ("The examiner", 8, null), ["joe"] = ("The late Joe", 2, null),
        ["loucifer"] = ("Loucifer", 4, "loucifer"), ["veil"] = ("Veil", 4, null),
    };
    /// places the map has no name for. AT THE JOIN: Rooms.cs's own come before these
    static readonly (string id, double x, double y)[] Spots = { ("pub_carrigans", 7900, -9080), ("hall_killea", 16500, -31900), ("racers", 17600, -31000), ("bapvan", 59000, -45700), ("pub_derry", 58500, -46300), ("quay", 60900, -47200), ("shed", 61300, -46700), ("bookies", -8300, 94500), ("tinnie", -10200, 95300), ("diamond", 58750, -46000), ("airstrip2", -7000, -1500), ("pier2", -25000, 82000), ("cathedral", -141378, -8919), ("loucifer", -141120, -8700), ("poles", -129950, -7437) };
    static (string, string)[] L(params string[] s) { var o = new (string, string)[s.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = (s[i * 2], s[i * 2 + 1]); return o; }
    static readonly string[] Hunted_ = { "Are ye MAD? Lose the guards first!", "Not with half of Lifford behind ye. Shake them off and come back.", "I never saw ye. Come back when there's no sirens." };
    static readonly Dictionary<string, string[]> Chats_ = new()
    {
        ["dermie"] = new[] { "Da. Have ye me ladder? ...No, wait. There it is.", "That fence isn't fallin'. It's RESTIN'.", "Noah's between jobs. He's been between them since he left school.", "I'd ask ye in, but the last time ye et the fruit. It was WAX, Da." },
        ["bridie"] = new[] { "Dezzie. I knew yer mother. She'd be ashamed. Good for you.", "Me hip's only new. The other one's an antique.", "If ye're passin' the bingo, tell them I'm not dead." }, ["nuala"] = new[] { "I've a parcel here since Lent. It hums.", "Are ye postin' somethin' or are ye heatin' yerself?", "Second class is a man walkin'. First class is the same man, annoyed." }, ["packie"] = new[] { "Grass is comin' on.", "Did ye shut the gate? ...Did ye, though?", "I'd give ye a dozen eggs but I've et them." }, ["mairead"] = new[] { "He's changin' the oil. First time ever.", "Salt and vinegar? That's not a question.", "The queue's THAT way, Dezzie." },
        ["ciaran"] = new[] { "Thon car's older than me da.", "I got me licence off a man in Raphoe.", "D'ye hear that knockin'? That's quality." }, ["rosaleen"] = new[] { "Ye're barred. ...Ach, ye're not. Ye're the best I have.", "One pint, Dezzie. ONE.", "Wipe yer feet. The floor's stickier than it looks." }, ["fintan"] = new[] { "God bless, Dezzie. Slow down.", "I've not seen ye at Mass. I've not seen anybody at Mass.", "Confession's at six. Bring a sandwich." }, ["concepta"] = new[] { "I clean for that council thirty year and it's still dirty.", "They've a machine in there for makin' the machine work.", "He has a CARPET on his WALL, Dezzie." },
        ["philomena"] = new[] { "Hughie's a good boy. He's fifty-one.", "He never writes. He lives upstairs.", "Mind yerself. There's a draught in Strabane." }, ["oonagh"] = new[] { "Bap? It's a bap van. There's baps.", "Ye're from Donegal, aren't ye? It's the way ye're lookin' at the traffic lights.", "Sauce is extra. Conversation's extra too." }, ["eugene"] = new[] { "Taxi? I AM the taxi. I'm on me break.", "I did the Knowledge. There's the one road." }, ["dolores"] = new[] { "Meals on wheels. The wheels is the problem.", "Turnip the day. It was turnip yesterday. It's the same turnip." }, ["jimmy"] = new[] { "They call me the Fridge because I'm cool. ...And I had to carry one.", "I've a spoiler on me spoiler." },
        ["caolan"] = new[] { "I'm EIGHTEEN! I've a card! ...It got washed.", "Barred for life, granda. Twice.", "Ye're a legend, mister. Ye smell like me granda's shed." }, ["goretti"] = new[] { "He's thirty-four, Dezzie. I'm still drivin' him to discos.", "There's a roundabout here for every man, woman and goat.", "Ye came all the way from St Johnston? On PURPOSE?" }, ["sadie"] = new[] { "Good oil's like a good man. Ye change it when it goes dark.", "That's not batter, that's craftsmanship.", "Ye'll have a wee sausage. Ye look like a man that's owed a sausage." }, ["malachy"] = new[] { "I've buried half this town. The other half's very slow about payin'.", "Everybody's dyin' to meet me.", "It's a quiet trade. The customers never complain." },
        ["loucifer"] = new[] { "Dezzie.", "Your mother asked after you.", "You left a light on. Somebody is sitting under it.", "Go home. You have a few left.", "I was there the night you were born. It was very quiet.", "No. Not today." },
    };

    void JobList()
    {
        (string, string)[] none = null; Func<(double, double)> P(string id) => () => To(id);
        // the usual sorts of step
        Step Go(string text, string place, string ride = null, double time = 0, (string, string)[] say = null, Action on = null, Action end = null, bool check = false, double r = 95, bool slow = true, string late = null) => new() { Kind = Do.Go, Text = text, To = ride is null or "foot" ? P(place) : () => PullUp(place), Ride = ride, Time = time, Say = say, On = on, End = end, Check = check, R = r, Slow = slow, Late = late };
        Step In(string text, string id, Action on = null, (string, string)[] say = null, bool check = false) => new() { Kind = Do.Ride, Text = text, Ride = id, On = on, Say = say, Check = check };
        Step Use(string text, string ask, string place, string room = null, Action on = null, Action end = null, (string, string)[] say = null, bool check = false) => new() { Kind = Do.Use, Text = text, Ask = ask, To = P(place), In = room, On = on, End = end, Say = say, Check = check };
        Step Fight(string text, string place, Action on, (string, string)[] say = null, bool check = true, Action end = null, string room = null) => new() { Kind = Do.Beat, Text = text, To = P(place), In = room, On = () => { hush = true; on(); }, Say = say, Check = check, End = end };
        Step Get(string text, string who, string place, Action on = null, (string, string)[] say = null, Action end = null, double time = 0, bool check = false) => new() { Kind = Do.Fetch, Text = text, Who = who, Say = say, End = end, Time = time, Check = check, On = () => { on?.Invoke(); Actor(who, place); } };
        void Add(string id, string name, string who, int pay, string after, (string, string)[] intro, (string, string)[] outro, Func<JobRun, List<Step>> make, bool side = false) => jobs.Add(new Job { Id = id, Name = name, Who = who, Pay = pay, After = after == "" ? Array.Empty<string>() : after.Split(' '), Intro = intro, Outro = outro, Make = make, Side = side });
        // (the ones he's to fight, about a place)
        void Gang(string place, int from, params (string name, int kind, string arm, double life)[] l) { int n = from; foreach (var (name, kind, arm, life) in l) { var q = JobSpot(place, n++); Enemy(name, kind, arm, q.x, q.y, life); } }
        void Armed(int shells_) { if (!HasGun("shotgun")) Say($"The auld shotgun: {(byPad ? rb : "Q")} to bring it out"); GiveGun("shotgun", shells_); }

        // ---- 1. The start of it
        Add("pension", "THE PENSION RUN", "bridie", 60, "",
            L("bridie", "Dezzie! I'm in for me pension and there's hardly any of it in it!", "dezzie", "There's never much of it in it, Bridie.", "bridie", "Go you in and ask Nuala. She's afraid of you. It's the slippers."),
            L("bridie", "Twelve euro. TWELVE. I've biscuits cost more than that.", "dezzie", "Right. If the government won't pay me, this parish will.", "bridie", "Go and see Nuala, and Big Packie, and Mairead in the chipper. There's not one of them isn't owed."),
            r => new() {
                Use("Ask Nuala at the post office where yer pension is", "Ask Nuala where yer pension is", "post", "post", on: () => Actor("bridie", "start"), end: () => Speaks(L("nuala", "Twelve euro each, Dezzie. That's all that's in it.", "dezzie", "TWELVE? It was two hundred and forty!", "nuala", "It's been 'reviewed'. By Councillor Tallow. He has a new boat, did ye hear?", "bridie", "I'll review HIM. Bring us home, Dezzie, before I say a word."))),
                In("Get into yer car", "any", on: () => Actor("bridie", "start")), Get("Pull up beside Bridie and let her in", "bridie", "start", say: L("bridie", "Mind the bumps. This hip's only new.")),
                Go("Bring Bridie home to St Johnston", "bridie", "any", say: L("bridie", "Ye drive like yer father, and he's dead.", "bridie", "That Tallow. I knew his granny. She'd steal the milk out of yer tea."), check: true, on: () => Riding("bridie"), end: () => Ashore("bridie", To("bridie"))) });

        // ---- 1 and a bit. The son, and the son's son
        Add("jailbreak", "TIME OFF FOR BAD BEHAVIOUR", "dermie", 200, "pension",
            L("dermie", "Da! DA! They've lifted our Noah! He's in a cell in the barracks!", "dezzie", "What did he do?", "dermie", "He took the squad car to the chipper. He brought it BACK, Da. He brought them all CHIPS!", "dezzie", "That's better manners than I reared you with.", "dermie", "They've took his phone off him. He'll have to TALK to people. Get him out, Da!"),
            L("noah", "Granda, that was CLASS! Can we do it again?", "dermie", "Ye can NOT. Twenty-two, and lifted over a snack box! Get in. Yer dinner's in the oven since Tuesday.", "dezzie", "It runs in the family, son.", "dermie", "It RUNS because YE never taught it to SIT."),
            r =>
            {
                void Locked() { if (r.Men.ContainsKey("noah")) return; var c = roomBy["garda"]; var w = Actor("noah", c.X + 62, c.Y + 10, Math.PI); w.B.Show(w.X, w.Y, Feel.RoomZ, w.Face, 0, .016); }   // (shown there now: he was last seen in the street, if it's gone back to)
                // (out of the cell, and into the street beside the door: on the other side of it from Eugene)
                void Loose() { if (r.Men.TryGetValue("noah", out var w)) { if (w.In == null) return; r.Men.Remove("noah"); Leave(w, true); } var p = JobPlace("garda"); Actor("noah", p.x + Math.Sin(p.face) * 24, p.y - Math.Cos(p.face) * 24, p.face); }
                bool Dead(double dt) { if (r.Men.TryGetValue("noah", out var w) && w.Mood == Mood.Dead) Fail("Ye were to get him OUT, not get him KILT"); return false; }
                var keys = Use("Go into the barracks in St Johnston and lift the keys", "Lift the keys, while he's at the biscuits", "garda", "garda", on: Locked, say: L("dezzie", "In the front door. They'll never be expectin' that."), end: () => At("tick", px, py, .9f, .7f), check: true); keys.Tick = Dead;
                var cell = Use("Let Noah out of the cell", "Open the cell", "garda", "garda", on: Locked, say: L("noah", "GRANDA! What are ye in for?", "dezzie", "I'm in for YOU. Whisht!", "noah", "Is there chips?"), end: () => { At("clang", px, py, .5f, 1.4f); GoOut(); }); cell.Mark = 3; cell.Tick = Dead;
                var ride = In("Out the door, quick! Get yer car", "any", say: L("noah", "Go on you, I'm behind ye! ...I'll just get me chips.")); ride.Tick = dt => { if (indoors == null) Loose(); return Dead(dt); };
                return new() { keys, cell, ride,
                    Get("Pull up at the barracks and let Noah in", "noah", "garda", on: Loose, say: L("noah", "Is THIS the getaway car? I'd have been quicker stayin' in.")),
                    new() { Kind = Do.Lose, Text = "They've missed him! Lose the guards!", Check = true, On = () => { Riding("noah"); if (stars == 0) Wanted(2); copT = 11; }, Tick = Shaking, Say = L("The sergeant", "HI! That cell was FULL a minute ago!", "noah", "Put the siren on, Granda!", "dezzie", "We're not the ones wi' the siren, son.") },
                    Go("Bring Noah home to Dermie's, up in the estate", "dermies", "any", check: true, on: () => Riding("noah"), say: L("noah", "Da's goin' to kill me.", "dezzie", "He'll not. I never killed him, and I had more cause."), end: () => Ashore("noah", To("dermies"))) };
            });

        // ---- 2. Against the clock
        Add("parcels", "SIGNED FOR", "nuala", 150, "pension",
            L("nuala", "Me driver's away with his back. Four parcels, one van, no questions.", "dezzie", "What's in them?", "nuala", "That's a question, Dezzie."),
            L("nuala", "All signed for? Good man. If anybody asks, ye were never here.", "nuala", "Here. Yer man Tallow signs for a lot of heavy envelopes. I'm only sayin'."),
            r => { void Van() => JobMotor("van", "van", To("post"), "the post van"); return new() {
                In("Get into the post van", "van", Van, check: true),
                Go("Parcel 1 of 4: the bingo hall", "bingo", "van", 300, on: Van, late: "The parcels are late. That's the post office's job, not yours"),
                Go("Parcel 2 of 4: Big Packie's", "packie", "van", say: L("The caller at the bingo", "Is it me new balls? ...For the MACHINE, Dezzie."), on: Van, check: true),
                Go("Parcel 3 of 4: the chipper in St Johnston", "chipper", "van", say: L("packie", "I never ordered a goat. ...I'll keep it."), on: Van, check: true),
                Go("Parcel 4 of 4: the Garda station", "garda", "van", say: L("mairead", "About time. I was in short trousers when I sent for that."), on: Van, check: true),
                Go("Bring Nuala back her van", "post", "van", 200, L("The sergeant", "It's tickin'. Is it meant to tick?", "dezzie", "I'd sign for it quick, Sergeant."), Van, check: true, late: "She wanted it back before the Angelus") }; });

        // ---- 3. Not a bump
        Add("cake", "THREE TIERS", "mairead", 180, "pension",
            L("mairead", "Me sister's gettin' married in Killea and the cake's in the back of me van.", "dezzie", "And what's wrong with yer own two hands?", "mairead", "I've forty fish suppers on. Three tiers, Dezzie. If it's two when it gets there I'll tier YOU."),
            L("The bride", "It's leanin'.", "dezzie", "It's Italian.", "mairead", "She cried! With joy, I think. Here's yer money."),
            r => { void Van() => r.Frail = JobMotor("cake", "van", To("chipper"), "the chip van"); Step Drive() => new() { Kind = Do.Go, Text = "Bring the weddin' cake to the hall in Killea. Don't bump it!", To = P("hall_killea"), Ride = "cake", On = Van, Time = 330, Check = true, Late = "They cut a sausage roll instead", Tick = dt => { r.BarName = "THE CAKE"; r.Bar = 1 - r.V; r.BarGood = true; if (r.V >= 1) Fail("That's not a cake now, Dezzie. That's a trifle"); return false; }, Say = L("dezzie", "Nice and easy. Like carryin' a sleepin' bishop.") }; return new() { In("Get into the chip van", "cake", Van), Drive() }; });

        // ---- 4. A theft and a getaway
        Add("tractor", "A LOAN OF A TRACTOR", "packie", 220, "pension",
            L("packie", "Thon boy on the back road has me tractor since 1994.", "dezzie", "And ye want it back?", "packie", "I want it back before he notices. He's a cousin in the guards."),
            L("packie", "There she is. The smell of him all over her.", "packie", "Two hundred and twenty, and a dozen eggs. ...The eggs is a figure of speech."),
            r => { void Tractor() { JobMotor("tractor", "tractor", To("west"), "Packie's tractor"); } return new() {
                In("Go to the back road in St Johnston and take the tractor", "tractor", () => { Tractor(); Actor("thonboy", "west"); }, check: true),
                Go("Bring the tractor home to Big Packie", "packie", "tractor", say: L("thonboy", "HI! THAT'S MY TRACTOR!", "dezzie", "It's Packie's!", "thonboy", "I'm ringin' the guards! I'm ringin' me MOTHER!"), check: true, on: () => { Tractor(); if (r.Men.Remove("thonboy", out var w)) Leave(w); var h = Him(); var q = JobMotor("chaser", "micra", (h.x, h.y), "Thon boy's car", "thonboy", 0xc07a2a, 420); q.Quick = 430; q.Mode = Main.Drive.Hunt; Wanted(1); }, end: () => Forgiven("The guards had a look at Packie, and went home")) }; });

        // ---- the first run over the border. After it he can do the same for himself (Smuggle.cs)
        Add("nearenough", "NEAR ENOUGH", "packie", 120, "tractor",
            L("packie", "Me heatin's out, Dezzie. And it's a pound a gallon cheaper over there.", "dezzie", "What's a pound?", "packie", "It's like a euro, but it's lookin' down on ye. Six drums. Near Enough Fuels, past the Carrigans road.", "dezzie", "Is it legal?", "packie", "...It's NEAR enough."),
            L("packie", "Ah, smell that. That's the smell o' savin' money.", "packie", "Me cousin'll take all ye can carry, if ye've a mind to go again. Mind the customs. The lanes is quieter than the roads."),
            r => { void Six() { if (car == null || car.Hold is { Job: true }) return; car.Hold = new Car.Haul { What = "kero", N = 6, Job = true, Was = car.Hold }; Weigh(car); } return new() {
                In("Get into a car", "any", check: true),
                Go("Over the border to Near Enough Fuels", "fuels", "any", say: L("dezzie", "Six drums. In and out. Nobody'll know."), r: 170),
                new() { Kind = Do.Stay, Text = "Sit easy while they fill her", To = () => PullUp("fuels"), R = 200, Secs = 4, Ride = "any", Say = L("A man wi' a hose", "Kerosene, is it? For the HEATIN'. Aye. That's what they all say."), On = () => { r.V = 0; r.BarName = "THE DRUMS"; }, End = () => { Six(); At("clang", px, py, .6f); } },
                new() { Kind = Do.Go, Text = "Bring the drums home to Packie. Don't shake them", To = () => PullUp("packie"), Ride = "any", R = 95, Slow = true, Check = true, Say = L("A man wi' a hose", "If anybody asks, ye were never here. If nobody asks, tell them anyway. It's good for business."), Tick = dt => { if (car == null || car.Hold is { Job: true }) return false; bool other = cars.Exists(c => c.Hold is { Job: true }); if (r.Since <= 1 && !other) Six(); else Fail(other ? "The drums is in the other car, ye clown" : "Every last drum's in the sheugh. The sheugh'll be warm the night"); return false; }, End = () => { if (car?.Hold is { Job: true }) Unload(car); } } }; });

        // ---- 5. A punch-up in a pub
        Add("lastorders", "LAST ORDERS", "rosaleen", 250, "parcels tractor",
            L("rosaleen", "Dezzie! There's five of them in there takin' me fruit machine! Rent, they're callin' it!", "dezzie", "Whose rent?", "rosaleen", "The Boke brothers. From Derry. They say Tallow sold them the ROAD I'm on."),
            L("rosaleen", "Look what the big lad dropped. A receipt. 'One street, Carrigans. Paid with thanks, M. Tallow.'", "dezzie", "He's sellin' the parish by the yard.", "rosaleen", "Show that to Nuala. And ye drink for free till Tuesday."),
            r => new() {
                new() { Kind = Do.Go, Text = "Go in and put them out", To = P("pub_carrigans"), In = "pub_carrigans", R = 70, Ride = "foot", Slow = false },
                Fight("Put the Bokes' men out of the pub", "pub_carrigans", () => Gang("pub_carrigans", 0, ("The one with the ear", 4, "fists", 48), ("The other one", 8, "fists", 48), ("The lad holdin' the coats", 5, "hurl", 44), ("The one with the ear", 4, "fists", 48)), L("One of the Bokes' men", "We're closed, granda.", "dezzie", "Aye. So's yer eye."), room: "pub_carrigans"),
                new() { Kind = Do.Beat, Text = "Big Boke's come out of the jacks. Put him down!", To = P("pub_carrigans"), In = "pub_carrigans", Check = true, On = () => { hush = true; var q = JobSpot("pub_carrigans", 6); Enemy("Big Boke", 4, "fists", q.x, q.y, 125, 25).Foe.Boss = true; }, Say = L("bigboke", "Who's makin' all the NOISE? I was READIN'!") },
                Use("Tell Rosaleen it's done", "\"That's them away, Rosaleen\"", "pub_carrigans", "pub_carrigans") });

        // ---- 6. A tail
        Add("tail", "THE LONG WAY ROUND", "nuala", 260, "lastorders",
            L("nuala", "A receipt for a STREET? Right. There's a man in a wee grey car comes the day for Tallow's envelope.", "nuala", "Follow him. Not too close, he's nervous. He indicates at trees."),
            L("nuala", "So it goes to Killea, and from there to Derry. The pension books! He's sellin' them the BOOKS!", "nuala", "Father Fintan's in Killea. He'll know what's movin'. He hears everythin', and he's not supposed to say."),
            r => { JobCar Him_() { bool had = r.Cars.ContainsKey("tail"); var q = JobMotor("tail", "micra", To("bingo"), "the wee grey car", "runner", 0x8a8f96, 60); if (had) return q; q.Quick = 235; if (!Sent(q, To("killea"))) { GD.Print("jobs: no way for the tail"); return q; } Line(q, 0, Math.Max(10, traffic.ND[q.Way[0]].Hw - 20)); return q; } (double, double) Back() { var c = Him_().C.Sim; var n = traffic.ND[Road(c.X - Math.Cos(c.Angle) * 360, c.Y - Math.Sin(c.Angle) * 360)]; return (n.X, n.Y); } return new() {
                In("Get into a car", "any", check: true), new() { Kind = Do.Go, Text = "He's parked by the bingo hall. Pull up a good bit back from him", To = Back, Ride = "any", R = 170, On = () => Him_() },
                new() { Kind = Do.Tail, Text = "Follow the wee grey car. Keep well back, and don't lose him", Ride = "any", Check = true, On = () => { var q = Him_(); q.There = false; q.Mode = Main.Drive.Dander; r.Lost = 0; }, Say = L("dezzie", "Nice and casual. Just an oul' fella out for a spin. At the exact same time. On the exact same road."), End = () => r.Cars["tail"].Mode = Main.Drive.Parked },
                Use("Get out and listen at his window", "Lug in at the window", "killea", on: () => { Him_().Mode = Main.Drive.Parked; }, end: () => Speaks(L("The man in the wee grey car", "Aye, Duchess. All the books. St Johnston AND Carrigans. ...No, Duchess. Yes, Duchess.", "The man in the wee grey car", "They go over the hill to Derry in the fast car. ...I'll have the ham.", "dezzie", "The DUCHESS?"))) }; });

        // ---- 7. A race
        Add("race", "BOY RACER", "ciaran", 300, "tractor cake",
            L("ciaran", "That oul' rattletrap couldn't beat an egg.", "dezzie", "St Johnston to the bingo hall in Carrigans. Last one there's a guard.", "ciaran", "Shane's in too. And Neily. He's nothin' on till milkin'."),
            L("ciaran", "Ye went over a FLOWERBED!", "dezzie", "And I'd go over it again.", "ciaran", "Fair play. If ye need a quick car, or a fella to stand about lookin' hard, I'm yer man."),
            r => new() {
                In("Get into something quick", "any", check: true), Go("Pull up at the line by the health centre", "health", "any", r: 130),
                new() { Kind = Do.Race, Text = "Beat the three of them to the bingo hall!", Ride = "any", Check = true, Slow = false, On = () => { r.Gates = new[] { To("station"), To("oldstation"), To("foyle"), To("home"), To("bingo") }; int n = 0; foreach (var (id, kind, who, name, quick, paint) in new[] { ("rival1", "subaru", "ciaran", "Ciarán", 505.0, 0u), ("rival2", "micra", "shane", "Shane", 470, 0x1d56a8u), ("rival3", "van", "neily", "Neily", 440, 0u) }) { var q = JobMotor(id, kind, To("health"), name, who, paint, 90 + n * 60); q.Quick = q.V = quick; Sent(q, r.Gates); Line(q, -40 - n * 85, (n % 2 == 0 ? 1 : -1) * 20); n++; } }, Say = L("ciaran", "Eat me dust, granda!") } });

        // ---- 8. Passengers, and a clock
        Add("bingo", "EYES DOWN", "bridie", 200, "parcels cake",
            L("bridie", "The bingo bus is broke down and there's three of the girls stranded!", "bridie", "Eyes down in six minutes, Dezzie. SIX. MINUTES. And there's a hamper."),
            L("granny2", "I've been sick in me handbag.", "bridie", "Two fat ladies and one good driver. Here's yer cut of the hamper money.", "granny3", "Wee Hughie was to call the numbers. Nobody's seen him since Tuesday."),
            r => new() {
                In("Get a car with room for three grannies", "any", check: true),
                Get("Granny 1 of 3: Attracta, at the health centre", "granny1", "health", time: 330), Get("Granny 2 of 3: Dympna, at Hughie's garage", "granny2", "garage", check: true, on: () => Riding("granny1"), say: L("granny1", "Is this thing taxed?")), Get("Granny 3 of 3: Assumpta, at the oul' station", "granny3", "oldstation", check: true, on: () => Riding("granny1", "granny2"), say: L("granny2", "Put on the wireless there, son. LOUDER.")),
                Go("Get them to the bingo hall in Carrigans!", "bingo", "any", check: true, on: () => Riding("granny1", "granny2", "granny3"), say: L("granny3", "GO ON, DEZZIE! PUT THE FOOT DOWN!"), late: "Eyes down, and they weren't there. Ye'll never be forgiven", end: () => { foreach (var g in new[] { "granny1", "granny2", "granny3" }) Ashore(g, To("bingo")); }) });

        // ---- 9. Waves
        Add("siege", "THE SIEGE OF PACKIE'S", "packie", 400, "race lastorders",
            L("packie", "Dezzie. The Bokes is comin' for me barn. They say I'm behind on the rent of me own FIELD.", "dezzie", "Have ye anythin' to fight them with?", "packie", "I've me father's shotgun, and me father's shells. Stand there. Don't let them at the door."),
            L("packie", "Would ye look at that. Not a scratch on the door. ...That scratch was there.", "packie", "Four hundred. It was for a bull, but ye were better value."),
            r => {
                Step Wave(int n, string say, params (string, int, string, double)[] l) => new() { Kind = Do.Beat, Text = "Keep them away from Packie's door", To = P("packie"), Check = n < 4, Say = L("packie", say), On = () => { hush = true; Armed(12); r.BarName = "PACKIE'S DOOR"; r.V = 0; var d = JobPlace("packie"); int i = 0; foreach (var (name, kind, arm, life) in l) { var at = Ring(d.x, d.y, 520 + i * 40, d.face + (i++ - l.Length / 2.0) * .8); var w = Enemy(name, kind, arm, at.x, at.y, life); if (arm is "fists" or "hurl") { w.Foe.Goal = true; w.Foe.Gx = d.x; w.Foe.Gy = d.y; w.Foe.Hit = () => r.V += .035; } } },
                    Tick = dt => { r.Count = $"wave {n} of 3"; r.BarName = "PACKIE'S DOOR"; r.BarGood = true; r.Bar = 1 - r.V; if (r.V >= 1) { Fail("They're in. They've his telly, and his good chair"); return false; } bool any = false; foreach (var w in r.Foes) any |= !w.Foe.Out; return !any && r.Since > 1; } };
                return new() {
                    Go("Stand at Packie's door", "packie", "foot", check: true),
                    Wave(1, "Here's the first of them! Over the ditch!", ("A Boke man", 4, "fists", 44), ("A Boke man", 5, "hurl", 44), ("A Boke man", 8, "fists", 44)),
                    Wave(2, "More of them! That one has me neighbour's hurl!", ("A Boke man", 4, "hurl", 48), ("A Boke man", 5, "hurl", 48), ("A Boke man", 8, "fists", 48), ("The one with the pistol", 4, "pistol", 48)),
                    Wave(3, "They've sent the big ones! Mind the hens!", ("A Boke man", 4, "hurl", 52), ("A Boke man", 8, "pistol", 48), ("A Boke man", 5, "hurl", 52), ("The one with the pistol", 4, "pistol", 48), ("The one with the ear", 8, "hurl", 52)) }; });

        // ---- 10. A chase
        Add("courier", "THE GOOD BOOK", "fintan", 450, "tail",
            L("fintan", "God forgive me, Dezzie, but a man told me somethin' in confession.", "fintan", "The pension books go over the hill to Derry in ten minutes. In a very quick car. I gave him ten Hail Marys and a slow puncture, but I doubt he's done either."),
            L("fintan", "Four hundred and twelve pension books! St Johnston, Carrigans, and me own mother's!", "fintan", "There's four-fifty in the roof fund. The roof can wait. It's only rain."),
            r => { JobCar Car_() { var q = JobMotor("run", "subaru", To("killea"), "the courier's car", "driver", 0, 260); q.Label = "THE COURIER"; q.Quick = 470; return q; } return new() {
                In("Get into a car, a heavy one if ye can", "any", () => Car_(), check: true),
                new() { Kind = Do.Stop, Text = "Ram the courier off the road before he gets to Derry!", Ride = "any", Check = true, Slow = false, On = () => { var q = Car_(); q.Hp = 100; if (!Sent(q, To("pub_derry"))) GD.Print("jobs: no way for the courier"); var h = Him(); int i = 0; while (i < q.Way.Count - 3 && Far(traffic.ND[q.Way[i]].X, traffic.ND[q.Way[i]].Y, h.x, h.y) < 380) i++; q.Way = q.Way.GetRange(i, q.Way.Count - i); Line(q); q.Mode = Main.Drive.Dash; }, Say = L("The courier", "The ROAD'S mine, granda! She BOUGHT it!"), End = Bail },
                new() { Kind = Do.Use, Text = "Take the bag of books out of his car", Ask = "Take the bag", Check = true, On = () => Wreck(r), To = () => { var c = Wreck(r).C.Sim; return (c.X - Math.Sin(c.Angle) * 27, c.Y + Math.Cos(c.Angle) * 27); }, Say = L("The courier", "Take it! TAKE it! I only drive!") },
                Go("Bring the books back to Father Fintan", "killea", say: L("dezzie", "Four hundred books. And not a decent read in one of them.")) }; });

        // ---- 11. A hold-up
        Add("holdup", "THE BISCUIT FUND", "concepta", 900, "courier",
            L("concepta", "I clean the council offices. There's a safe behind his portrait, Dezzie. A PORTRAIT.", "dezzie", "What's in it?", "concepta", "Every fine in Donegal for forty year. It's down in the books as 'biscuits'. It's only next door to the guards. Put on a bad face and don't dander."),
            L("dolores", "Is that the council's money? In a BISCUIT TIN?", "dezzie", "Nine hundred for me, and the rest goes back in people's letterboxes.", "dolores", "There's biscuits in here as well. ...Were."),
            r => { return new() {
                Go("Go to the front of the council offices in Lifford", "liffordgarda", "foot", check: true, r: 60, slow: false, on: () => Armed(8)),
                new() { Kind = Do.Stay, Text = "Hold him up till the bag's full. Keep the gun out, and keep near", To = P("liffordgarda"), R = 75, Secs = 14, Armed = true, Ride = "foot", On = () => { Armed(6); hush = true; r.BarName = "THE BAG"; Actor("clerk", "liffordgarda"); }, Say = L("dezzie", "This is a HOLD-UP! ...Sorry. Are ye on yer lunch?", "clerk", "I'm on flexitime. Is it coins or notes ye want?", "clerk", "Ye'll have to sign for it.") },
                new() { Kind = Do.Lose, Text = "LOSE THE GUARDS! Get out of their sight, and stay out", Say = L("The radio", "All units! ALL UNITS! He's got the BISCUITS!"), On = () => { Wanted(2); copT = 11; }, Tick = Shaking, Check = true },
                Go("Bring the bag over the bridge to Dolores in Strabane", "pub_strabane", check: true) }; });

        // ---- 12. A rescue
        Add("rescue", "WEE HUGHIE IS MISSIN'", "philomena", 600, "siege bingo",
            L("philomena", "They have my Hughie, Dezzie. The Bokes. In a shed in Strabane. He wouldn't fix their brakes.", "dezzie", "He wouldn't fix MINE.", "philomena", "He's a wee thing, and he's no coat with him. Bring him to his auntie in Ballindrait. They'd never look there. Nobody does."),
            L("hughie", "They made me look at a DIESEL, Dezzie. For four DAYS.", "philomena", "Ye're a good boy. Here, it's me burial money. I'm not usin' it yet.", "hughie", "If ye ever need a car sorted, it's on the house. Any colour."),
            r => { void Loose() { Actor("hughie", "tinnie"); } return new() {
                Go("Go to the shed in Strabane where they have him", "tinnie", say: L("philomena", "And bring his COAT!"), r: 210, slow: false, check: true, on: () => Armed(10)),
                Fight("Deal with the ones guardin' Hughie", "tinnie", () => { Armed(6); Gang("tinnie", 0, ("The one at the gate", 4, "hurl", 50), ("The one with the pistol", 8, "pistol", 48), ("The one eatin' a sandwich", 5, "fists", 46), ("The other one with a pistol", 4, "pistol", 48)); }, L("The one eatin' a sandwich", "Lads. LADS. There's a pensioner.")),
                Use("Untie Wee Hughie", "Untie him", "tinnie", on: Loose, check: true, end: () => Speaks(L("hughie", "Dezzie! They've two more cars comin'! Did ye bring me coat?"))),
                Get("Get a car, and get Hughie into it", "hughie", "tinnie", on: Loose),
                Go("Get Hughie to Ballindrait. Don't stop for anybody!", "ballindrait", "any", check: true, say: L("hughie", "That's THEM! Drive, Dezzie! Yer tyres is bald!"), on: () => { Riding("hughie"); var h = Him(); for (int i = 0; i < 2; i++) { var q = JobMotor("goon" + i, i == 0 ? "subaru" : "micra", (h.x, h.y), "the Bokes' car", "goon", 0x33373c, 620 + i * 260); q.Quick = i == 0 ? 520 : 480; q.Mode = Main.Drive.Hunt; } }, end: () => { foreach (var (k, q) in r.Cars) if (k.StartsWith("goon")) q.Mode = Main.Drive.Parked; Ashore("hughie", To("ballindrait")); }) }; });

        // ---- 13. On foot, through Derry
        Add("keeper", "THE BOOKKEEPER", "oonagh", 700, "holdup rescue",
            L("oonagh", "Ye'll be the Donegal fella. Ye want the Duchess's books? Her bookkeeper gets a bap off me every day at this time.", "oonagh", "Egg and onion. That's him THERE. And he's SEEN ye. Go on, he's no puff!"),
            L("dezzie", "The quay, the night. Everythin' she ever took, in the one shed. And Tallow comin' to count it.", "oonagh", "Then ye'll want yer friends about ye. And ye'll want a bap. That's three-fifty.", "dezzie", "I'll go back to Nuala. She'll know what to do. She always does, and it's always illegal."),
            r => { return new() {
                new() { Kind = Do.Catch, Text = "Catch the bookkeeper!", Ride = "foot", Check = true, On = () => { r.V = 0; r.N = 0; var o = JobPlace("bapvan"); int at = Near(o.x + Math.Cos(o.face) * 150, o.y + Math.Sin(o.face) * 150, 5), was = -1; var l = new List<(double, double)>(); double go = 0; int k = at; double a = Math.Atan2(To("diamond").y - o.y, To("diamond").x - o.x); while (go < 6500 && l.Count < 90) { var n = traffic.ND[k]; int b = -1; double bs = -9; foreach (int j in n.To) { if (j == was) continue; var m = traffic.ND[j]; if (feel.Wet(m.X, m.Y, 20) || feel.Under(m.X, m.Y, 0) || l.Exists(q => Far(q.Item1, q.Item2, m.X, m.Y) < 30)) continue; double u = Math.Cos(Math.Atan2(m.Y - n.Y, m.X - n.X) - a) + (m.Code > 2 ? .2 : 0); if (u > bs) { bs = u; b = j; } } if (b < 0) break; var e = traffic.ND[b]; go += Far(e.X, e.Y, n.X, n.Y); a = Math.Atan2(e.Y - n.Y, e.X - n.X); l.Add((e.X, e.Y)); was = k; k = b; } r.Gates = l.ToArray(); var f = traffic.ND[at]; Actor("keeper", f.X, f.Y, a); }, Say = L("keeper", "I'm only the BOOKKEEPER! I've ASTHMA!") },
                new() { Kind = Do.Use, Text = "Have a word with him", Ask = "\"Where's the money, son?\"", To = () => r.Men.TryGetValue("keeper", out var w) && w.X < 1e6 ? (w.X, w.Y) : (px + 20, py), On = () => { if (!r.Men.ContainsKey("keeper")) Actor("keeper", px + 30, py, 0); }, Tick = dt => { if (r.Men.TryGetValue("keeper", out var w)) { if (w.Mood == Mood.Dead) Fail("He'll tell ye nothin' now"); else if (w.Mood is Mood.Flee or Mood.Fight) { w.Mood = Mood.Calm; w.Tv = 0; } } return false; }, End = () => Speaks(L("keeper", "All right! ALL RIGHT! It's in the shed on the quay! The night! Tallow's comin' himself!", "keeper", "Ye didn't get that from me. Ye got it from... Brendan.", "dezzie", "Who's Brendan?", "keeper", "He's nobody. I panicked.")) },
                Go("Tell Oonagh at the bap van", "bapvan") }; });

        // ---- 14. The end of it
        Add("finale", "THE BIG GIVE BACK", "nuala", 5000, "keeper",
            L("nuala", "Every penny they took, in one shed, for one night. I've rung round. Packie's comin'. Ciarán's comin'. Rosaleen's bringin' a stool.", "dezzie", "A stool?", "nuala", "To hit people with, Dezzie. Get to the Derry quays. And take this. It's not for postin'."),
            L("nuala", "Two hundred and six thousand euro. In biscuit tins. It'll be in every letterbox in the parish by the mornin'.", "bridie", "And Tallow?", "nuala", "In the back of a horsebox to Lifford, in his good shoes.", "dezzie", "Put the kettle on, Nuala. ...And pass us a biscuit. God forgive me."),
            r => { JobCar Tal() { var q = JobMotor("run", "subaru", To("quay"), "Tallow's car", "tallow", 0, 200); q.Label = "TALLOW'S CAR"; q.Quick = 480; return q; } return new() {
                Go("Get to the shed on the Derry quays", "shed", check: true, r: 330, slow: false, on: () => Armed(16), say: L("dezzie", "Eighty-four years of age, and I'm goin' to war with a shed.")),
                Fight("Clear the front of the shed", "shed", () => { Armed(10); Gang("shed", 0, ("The one on the door", 4, "hurl", 52), ("The one with the pistol", 8, "pistol", 48), ("The lad holdin' the coats", 5, "hurl", 48), ("The other one with a pistol", 4, "pistol", 48)); }, L("weeboke", "It's HIM! It's the PENSIONER!", "packie", "I'm round the back, Dezzie! There's a DOG!")),
                Fight("The rest of them's comin' out!", "shed", () => { Armed(10); Gang("shed", 1, ("The one with the ear", 4, "hurl", 52), ("The one from the gate", 5, "pistol", 48), ("The one with the sandwich", 8, "pistol", 48), ("Wee Boke", 5, "shotgun", 70), ("A man in a good coat", 8, "hurl", 52)); }, L("weeboke", "That's for me BROTHER'S EYE!", "rosaleen", "I hit one with the stool! It's a GOOD stool!")),
                Fight("The Duchess herself. Put her down!", "shed", () => { Armed(10); var q = JobSpot("shed", 2); var w = Enemy("The Duchess", 9, "shotgun", q.x, q.y, 190, 40); w.Foe.Boss = true; Gang("shed", 5, ("Her nephew", 5, "pistol", 48), ("Her other nephew", 5, "hurl", 48)); }, L("duchess", "Forty year I've run this river. And they send me a man in SLIPPERS.", "dezzie", "They're orthopaedic.")),
                new() { Kind = Do.Ride, Ride = "any", Text = "Tallow's away with the tins! Get into a car!", Check = true, On = () => { Tal(); }, Say = L("duchess", "Take it, then! It was only a HOBBY!", "tallow", "I'm a COUNCILLOR! I've IMMUNITY! ...Drive! Where's me driver? ...I'll drive meself!") },
                new() { Kind = Do.Stop, Text = "Stop Tallow before he gets over the border!", Ride = "any", Check = true, Slow = false, On = () => { var q = Tal(); q.Hp = 100; if (!Sent(q, To("killea"), To("post"), To("start"))) GD.Print("jobs: no way for Tallow"); var h = Him(); int i = 0; while (i < q.Way.Count - 3 && Far(traffic.ND[q.Way[i]].X, traffic.ND[q.Way[i]].Y, h.x, h.y) < 380) i++; q.Way = q.Way.GetRange(i, q.Way.Count - i); Line(q); q.Mode = Main.Drive.Dash; }, Say = L("ciaran", "He's in the FAST one, Dezzie! Put the FOOT down!"), End = Bail },
                new() { Kind = Do.Use, Text = "Take the biscuit tins out of his boot", Ask = "Lift the tins", Check = true, On = () => Wreck(r), To = () => { var c = Wreck(r).C.Sim; return (c.X - Math.Sin(c.Angle) * 27, c.Y + Math.Cos(c.Angle) * 27); }, Say = L("tallow", "Ye'll never work in this county again!", "dezzie", "I'm RETIRED."), End = () => Wanted(2) },
                new() { Kind = Do.Lose, Text = "Somebody rang the guards. Lose them!", Check = true, On = () => { if (stars == 0) Wanted(2); copT = 11; }, Tick = Shaking },
                Go("Bring it all home to Nuala, at the post office", "post", check: true, say: L("dezzie", "Fig rolls. He was keepin' it in the FIG ROLL tins. The man's an animal.")) }; });

        // ---------------------------------------------------------------- Letterkenny: three by themselves, nothing to do with Tallow and the Duchess
        // ---- 15. Slowly, for once
        Add("drivingtest", "TWELFTH TIME LUCKY", "goretti", 280, "lastorders",
            L("goretti", "Me son Declan's failed his drivin' test eleven times. The last man got out at the lights and WALKED.", "dezzie", "And what do ye want me to do?", "goretti", "Sit it for him. Ye've the same coat. If anybody asks, ye're thirty-four, and ye've had a hard life."),
            L("examiner", "Congratulations, Declan. Ye've passed. ...Get some sleep, son. Ye look desperate.", "goretti", "PASSED! Eleven year I've waited! Now he can drive himself to the disco.", "dezzie", "I never had a licence before. It's a pity it's his."),
            r => { double nerves = 0; const double limit = 330; void Learner() => r.Frail = JobMotor("learner", "micra", PullUp("shop_letterkenny"), "Declan's car", null, 0xb3202c);
                Step Test(string text, string place, (string, string)[] say, double near = 95) { var s = Go(text, place, "learner", 0, say, () => { Learner(); Riding("examiner"); }, () => nerves = r.V, true, near); s.Top = 290; s.Tick = dt => { if (r.Since <= dt * 1.5) r.V = r.Again && r.K == r.From ? Math.Min(nerves, .4) : nerves; double v = car == null ? 0 : Math.Abs(car.Sim.Speed); r.V = Math.Max(0, r.V + dt * (v > limit ? .07 + (v - limit) / 1600 : -.012)); r.BarName = "THE EXAMINER'S NERVES"; r.BarGood = true; r.Bar = 1 - r.V; r.Count = v > limit ? "SLOW DOWN!" : $"{v * .19:0} of 60 km/h"; if (r.V >= 1) Fail("He got out and walked. That's twelve"); return false; }; return s; }
                var pick = Get("Pick up the examiner outside the bookies. Act thirty-four", "examiner", "bookies_letterkenny", on: Learner, say: L("dezzie", "Mirror. Signal. ...What's this one do? ...That's the wipers."), check: true); pick.Ride = "learner";
                return new() { In("Get into Declan's car", "learner", Learner), pick,
                    Test("Drive to the cathedral. Under 60, and don't hit anythin'!", "cathedral", L("examiner", "Declan, is it? Ye've aged since the last time.", "dezzie", "It's the stress.")),
                    Test("Out to the roundabout with the big poles. Nice and easy", "poles", L("examiner", "Very good. Ye blessed yerself AND kept a hand on the wheel.", "examiner", "Now the roundabout. The last time, ye went round it till the petrol ran out."), 190),
                    Test("Back to Goretti at the shop. Don't blow it now!", "shop_letterkenny", L("examiner", "Lovely. Off to the LEFT of it and everythin'. Me hands have near stopped shakin'.", "dezzie", "I've been drivin' sixty-six year. ...Lessons, I mean.")) }; });

        // ---- 15 and a bit. Somebody has to go in for them (teenagers: the owner said there can be, in this one. They can't be hurt: Young, JobFolk.cs)
        Add("carryout", "THE CARRY-OUT", "caolan", 260, "drivingtest",
            L("caolan", "Mister! MISTER! Would ye go in for us? We're barred from every off-licence in Letterkenny!", "dezzie", "What age are ye?", "caolan", "Eighteen! ...The bag's for NIGHT school. A crate, a bottle o' tonic wine, and three vapes. Mango."),
            L("caolan", "The hero! ...Hi, there's a can out o' this.", "dezzie", "That's the delivery charge.", "caolan", "And who's been at the mango?", "dezzie", "*cough* It's like smokin' a yoghurt."),
            r => new() {
                Use("Go to the shop in Letterkenny and buy the drink", "Buy the carry-out", "shop_letterkenny", say: L("dezzie", "Lazy pups. In my day we made our own."), check: true),
                Use("Get the vapes off yer man outside the bookies", "Buy three vapes", "bookies_letterkenny", on: () => Actor("vapeman", "bookies_letterkenny"), say: L("Goretti", "A crate, tonic wine, and a straw? Are ye all right, Dezzie?", "dezzie", "I've visitors."), check: true),
                new() { Kind = Do.Lose, Text = "The guards think ye're supplyin' the whole town! Lose them!", Check = true, On = () => { if (stars == 0) Wanted(2); copT = 11; }, Tick = Shaking, Say = L("vapeman", "Mango, mango and 'Blue Regret'. No refunds.", "Sergeant Blitman", "HI! Is that drink for them three BOYOS?", "dezzie", "It's for me CHEST!") },
                Use("The boys are hidin' at the roundabout wi' the big poles. Bring it out to them", "Hand over the carry-out", "poles", say: L("caolan", "We had to leg it, granda! We're at the poles! Fergal's hidin' BEHIND one. He doesn't fit."), on: () => { var p = JobPlace("poles"); double a = Math.Atan2(-7437 - p.y, -129950 - p.x); int n = 0; foreach (var who in new[] { "caolan", "fergal", "oran" }) { double on = 30 + n % 2 * 16, side = (n - 1) * 20; if (!r.Men.ContainsKey(who)) Actor(who, p.x + Math.Cos(a) * on - Math.Sin(a) * side, p.y + Math.Sin(a) * on + Math.Cos(a) * side, a + Math.PI + (n - 1) * -.3, n == 0 ? 5 : people.Lad(n == 1 ? 1 : 3)); n++; } }, check: true) });

        // ---- 16. There and back, and them after him
        Add("goodoil", "THE GOOD OIL", "sadie", 350, "drivingtest",
            L("sadie", "They've lifted me chip oil! Forty drums! Some boys from Manorcunningham are runnin' DIESELS on it!", "dezzie", "Does it work?", "sadie", "It works rightly! Ye can smell them comin' for a mile. It's makin' the whole road hungry. Get it back, Dezzie."),
            L("sadie", "That's it! That's me 1998! Ye can't BUY oil like that, it has to be let happen.", "dezzie", "There's a sausage in this one.", "sadie", "That's the starter. Leave him in. Here's yer money, and a fish for the road."),
            r => { void Van() => JobMotor("oil", "hiace", PullUp("manor"), "the van wi' the oil"); return new() {
                Go("Go out the big road to Manorcunningham", "manor", check: true, r: 260, slow: false, on: Van, say: L("dezzie", "Follow the smell, she says. I'm starvin' already.")),
                Fight("Get the oil off them", "manor", () => { Van(); Gang("manor", 0, ("The one wi' the funnel", 4, "fists", 46), ("The one wi' chips", 5, "fists", 44), ("The one that smells o' haddock", 8, "hurl", 48), ("The brains of it", 4, "hurl", 50)); }, L("The one wi' chips", "It's RECYCLIN', granda! It's good for the PLANET!", "dezzie", "I'll recycle YOU.")),
                In("Get into the van wi' the oil", "oil", Van, check: true),
                Go("Bring Sadie her oil. They're comin' after ye!", "chipper_letterkenny", "oil", check: true, r: 170, say: L("The brains of it", "He's away wi' the OIL! Get in! GET IN! ...Who et the keys?"), on: () => { Van(); var h = Him(); for (int i = 0; i < 2; i++) { var q = JobMotor("goon" + i, i == 0 ? "pickup" : "micra", (h.x, h.y), "their car", "goon", 0xc9b98a, 620 + i * 260); q.Quick = i == 0 ? 470 : 450; q.Mode = Main.Drive.Hunt; } }, end: () => { foreach (var (k, q) in r.Cars) if (k.StartsWith("goon")) q.Mode = Main.Drive.Parked; }) }; });

        // ---- 17. The last journey, more or less
        Add("latejoe", "THE LATE JOE", "malachy", 420, "goodoil",
            L("malachy", "I've a hearse for Newtowncunningham, and me drivers won't go near it. They say they heard a cough.", "dezzie", "Out of the HEARSE?", "malachy", "Out of Joe. It's the oul' wood settlin'. Go round by the cathedral, it's only manners. And if ye meet the guards, don't let them lift the lid."),
            L("joe", "Is that us? Give us a hand out. ...I was never dead, son. I'm mindin' the poteen.", "dezzie", "There's forty people in there cryin' for ye!", "joe", "Aye, till they get a sup o' this. Best funeral I was ever at. And I've been at five o' me own."),
            r => { void Hearse() => JobMotor("hearse", "hearse", PullUp("pub_letterkenny2"), "the hearse"); return new() {
                In("Get into the hearse", "hearse", Hearse),
                Go("Bring Joe past the cathedral, and stop to pay yer respects", "cathedral", "hearse", say: L("dezzie", "Ye're very quiet back there, Joe.", "The back of the hearse", "...", "dezzie", "Good."), on: Hearse, check: true),
                new() { Kind = Do.Lose, Text = "The guards want a look in the back! Lose them!", Ride = "hearse", Check = true, On = () => { Hearse(); if (stars == 0) Wanted(2); copT = 11; }, Tick = Shaking, Say = L("Sergeant Blitman", "Is that coffin CLINKIN'? Pull in there a minute!", "dezzie", "He'd a lot o' medals!") },
                Go("Bring Joe to his own wake, in Newtowncunningham", "newtown", "hearse", say: L("The back of the hearse", "*cough*", "dezzie", "It's the wood. It's only the wood. Oh, Mother of God, let it be the wood."), on: Hearse, check: true, end: () => { var h = Him(); double a = car?.Sim.Angle ?? pface; Actor("joe", h.x - Math.Cos(a) * 80, h.y - Math.Sin(a) * 80, a); At("clang", h.x, h.y, .7f); }) }; });

        // ---- 18. Him across from the cathedral (Loucifer.cs). Nobody in it is joking
        Add("kindness", "A KINDNESS", "loucifer", 600, "pension",
            L("loucifer", "Dezzie.", "dezzie", "...Do I know ye?", "loucifer", "You will. There is a man in the estate on the south side. His name is Veil. He has been dying for a long time, and nobody has come to help him finish.", "dezzie", "Get him a doctor, then.", "loucifer", "He has a pillow. Hold it over his face until he stops. It is a kindness.", "dezzie", "And if I don't?", "loucifer", "Then he wakes up again tomorrow. So do you.", "loucifer", "The door is open. I opened it."),
            L("loucifer", "He said her name, at the end. Did you hear it?", "dezzie", "I heard nothin'.", "loucifer", "No. You were leaning too hard.", "loucifer", "Six hundred. Count it. You will count it again tonight.", "dezzie", "Who ARE ye?", "loucifer", "I am who comes for you, Dezzie. Not today. But I have your pillow picked."),
            r => { void Here() { if (VeilDead) VeilMake(false); pwK = pwWas = pwP = 0; } return new() {
                Go("Go round to Veil's. It's in the estate on the south side of the town", "veils", on: Here, slow: false, say: L("dezzie", "How did he know me name?")),
                new() { Kind = Do.Use, Text = "Go in to Veil", Ask = "Stand over him", To = P("veils"), In = "veils", Mark = 1, On = Here, Check = true, End = () => Speaks(L("dezzie", "Veil? Yer door was open.", "veil", "I loved her.", "dezzie", "I know, son.", "veil", "She's dead. ...Did he send ye?", "dezzie", "He did.", "veil", "...Good. That's good. Don't let me talk ye out of it.")) },
                new() { Kind = Do.Wait, Text = "Hold the pillow over his face", To = P("veils"), In = "veils", On = Here, Check = true, Tick = Smothered, End = () => { VeilMake(true); veilT = 1.3; talk.Clear(); LouSound(.8f); var m = RoomSpot("veils", 2); Actor("loucifer", m.x, m.y, Math.Atan2(py - m.y, px - m.x)); } },
                new() { Kind = Do.Use, Text = "He's behind ye", Ask = "Talk to Loucifer", To = P("veils"), In = "veils", Mark = 2, On = () => { if (!VeilDead) VeilMake(true); if (!run.Men.ContainsKey("loucifer")) { var m = RoomSpot("veils", 2); Actor("loucifer", m.x, m.y, 0); } } } }; });

        // ---------------------------------------------------------------- and the ones that can be done over and over
        Add("taxi", "EUGENE'S TAXI", "eugene", 0, "pension", L("eugene", "I'm on me break, Dezzie. Do three fares for me and keep what they give ye. Quick ones tip."), L("eugene", "Three fares and nobody sick. That's a record for that company."), r =>
        {
            var from = new[] { "pub_stjohnston", "church", "health", "shop", "garage", "bridie", "green", "chapel", "bingo", "post", "mart", "packie" }; var l = new List<Step> { In("Get into a car", "any") }; string was = "", now = Pick(from); string[] who = { "granny1", "man", "woman", "neily", "shane", "granny2" }; int w0 = dice.Next(who.Length); for (int i = 0; i < 3; i++)
            {
                string a = Pick(from), b = Pick(from); for (int g = 0; g < 40 && (Far(To(a).x, To(a).y, To(b).x, To(b).y) is < 3500 or > 15000 || a == was); g++) { a = Pick(from); b = Pick(from); } was = b; string p = who[(w0 + i) % who.Length]; double far = Far(To(a).x, To(a).y, To(b).x, To(b).y), secs = 35 + far / 125; int fare = 14 + (int)(far / 750); int n = i + 1;
                l.Add(Get($"Fare {n} of 3 is waitin' on ye", p, a, end: () => Speaks(L(p, Pick(FareIn))))); l[^1].Time = -1; l.Add(Go($"Bring {(p is "man" or "woman" ? "yer fare" : Called(p))} to {PlaceSays(b)}", b, "any", secs, late: "\"I'll WALK, so I will.\" And they did", end: () => { int tip = (int)Math.Min(12, r.Clock * .3); r.Pay += fare + tip; Earned(fare + tip); Ashore(p, To(b)); Speaks(L(p, Pick(tip > 5 ? FareGood : FareOut))); }));
            }
            return l;
        }, true);
        Add("meals", "MEALS ON WHEELS", "dolores", 40, "pension", L("dolores", "Five dinners, Dezzie, and they're goin' cold. If ye spill the gravy they'll ring me about it for a week."), L("dolores", "All five fed? One of them's not even on the list. Good man."), r =>
        {
            void Van() => r.Frail = JobMotor("meals", "van", To("pub_strabane"), "the dinner van"); var at = new List<string> { "bookies", "tinnies", "bridge", "lifford", "courthouse", "dogs", "liffordgarda" }; while (at.Count > 5) at.RemoveAt(dice.Next(at.Count)); var l = new List<Step> { In("Get into the dinner van", "meals", Van, check: true) }; double spilt = 0; for (int i = 0; i < 5; i++) { int n = i; string b = at[i]; var s = Go($"Dinner {n + 1} of 5: {PlaceSays(b)}", b, "meals", n == 0 ? 330 : 0, n == 0 ? null : L("The door", Pick(DinnerSay)), Van, late: "Stone cold. Ye could skate on the gravy", end: () => { spilt = r.V; r.Pay += 9; Earned(9); }); s.Tick = dt => { if (r.Since <= dt * 1.5) r.V = spilt; r.BarName = "THE GRAVY"; r.BarGood = true; r.Bar = 1 - r.V; if (r.V >= 1) Fail("It's all over the back of the van. The turnip's on the CEILING"); return false; }; l.Add(s); } return l;
        }, true);
        Add("circuit", "THE KILLEA GRAND PRIX", "jimmy", 0, "race", L("jimmy", "Twenty-five in, and the winner takes the lot. Round by Carrigans and home. Ye in, granda?"), L("jimmy", "Me ma says I've to stop racin' ye. She says it's cruel. To ME."), r => new() {
            In("Get into something quick", "any", check: true), Go("Pull up at the line", "racers", "any", r: 140, end: () => { int stake = Math.Min(money, 25); if (stake > 0) { money -= stake; moneyLast = -stake; moneyT = t; } }),
            new() { Kind = Do.Race, Text = "Down to Carrigans and back up the hill!", Ride = "any", Check = true, Slow = false, On = () => { r.Gates = new[] { To("monreagh"), To("bingo"), To("killea") }; double hard = Math.Min(60, done.GetValueOrDefault("circuit") * 8); int n = 0; foreach (var (id, kind, who, name, quick, paint) in new[] { ("rival1", "subaru", "jimmy", "Jimmy", 495 + hard, 0u), ("rival2", "micra", "shane", "Shane", 475 + hard, 0xb3202cu) }) { var q = JobMotor(id, kind, To("racers"), name, who, paint, 90 + n * 60); q.Quick = q.V = quick; Sent(q, r.Gates); Line(q, -40 - n * 85, (n % 2 == 0 ? 1 : -1) * 20); n++; } }, End = () => r.Pay = 125 } }, true);

        // out of their sight they give up on him sooner than they would another day: there's a job to be got on with
        bool Shaking(double dt) { if (stars > 0 && !hunted && unseen > 2) coolK += dt / Cools[stars] * .6; return false; }

        // the driver out on the road with his hands up, and the car left where it stopped
        void Bail() { var q = run.Cars["run"]; q.Mode = Main.Drive.Parked; var c = q.C.Sim; string who = q.Who; q.Who = null; TakeOut(q.C, KindOf(who)); var w = Actor(who, c.X - Math.Sin(c.Angle) * 34, c.Y + Math.Cos(c.Angle) * 34, c.Angle); w.Go(c.X - Math.Sin(c.Angle) * 260, c.Y + Math.Cos(c.Angle) * 260, 80); At("bump", c.X, c.Y, .8f, .8f); }
        // (tried again from here, there's no car to take it out of: one is left by the road)
        JobCar Wreck(JobRun r) => r.Cars.TryGetValue("run", out var q) ? q : JobMotor("run", "subaru", (r.At?.X ?? px, r.At?.Y ?? py), "his car");
        _ = none;
    }
    /// money that comes in as the job goes on: shown now, though it's paid at the end
    void Earned(int n) { Say($"€{n} on the meter"); At("tick", Him().x, Him().y, .8f, 1.4f); }
    /// a clear spot so far from there, that way
    (double x, double y) Ring(double x, double y, double r, double a) { for (int i = 0; i < 24; i++) { double b = a + (i + 1) / 2 * (i % 2 == 0 ? .2 : -.2), q = r * (1 - i * .02), X = x + Math.Cos(b) * q, Y = y + Math.Sin(b) * q; if (Clear(X, Y, 9) && !feel.Wet(X, Y, 10) && !feel.Under(X, Y, 0)) return (X, Y); } return (x, y); }
    static readonly string[] FareIn = { "No goin' over thirty.", "I'll sit in the front, son, I get sick in the back.", "Mind the seat, I've been at the calvin'.", "Follow that car! ...Ach, I always wanted to say it.", "I've only a fifty. ...I've only a five." }, FareOut = { "Is there a pensioner rate? There should be, YE'RE one.", "That was the scenic route, was it?", "I could've walked. I'm ninety-one." }, FareGood = { "Me LIFE! That was GREAT! Keep the change!", "Are ye here all week?", "I never felt the hip once. I never felt anythin'." }, DinnerSay = { "Is that turnip? AGAIN?", "He's asleep. Leave it on him.", "Ye're not Dolores.", "I'm not on the list, but I'll take it.", "Is there no custard? There's ALWAYS custard." };
    static string PlaceSays(string id) => id switch { "pub_stjohnston" => "the pub in St Johnston", "church" => "the church", "health" => "the health centre", "shop" => "the shop", "garage" => "Hughie's garage", "bridie" => "Bridie's", "green" => "the green", "chapel" => "the chapel in Carrigans", "bingo" => "the bingo hall", "post" => "the post office", "mart" => "the mart", "packie" => "Big Packie's", "bookies" => "over the bookies", "tinnies" => "the Tinnies", "bridge" => "Lifford bridge", "lifford" => "the middle of Lifford", "courthouse" => "the oul' courthouse", "dogs" => "the dog track", "liffordgarda" => "the council offices", _ => id };
}
