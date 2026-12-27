# Voices: the script

<!-- Made by tools/voices.py out of src/TalkLines.cs. Change the lines there, not here. -->

549 lines for the people in the street. Whatever hasn't been recorded stays as words on the screen, so do as many as you like, in any order.

| Voice | Lines | Files |
|---|---|---|
| `man` | 405 | 37 |
| `woman` | 374 | 35 |
| `granny` | 33 | 3 |
| `lad` | 32 | 4 |
| `farmer` | 21 | 2 |
| `priest` | 23 | 2 |

If there's no `granny`, the `woman` is used instead; if there's no `lad`, `farmer` or `priest`, the `man` is. So one man and one woman doing the "Anybody" lines already covers most of the street.

## How to record
1. A phone is grand. Quiet room, soft furniture, no telly, a hand's length from your mouth.
2. **One recording for each "File" below**, with its lines read in order. Don't say the numbers.
3. **Leave two full seconds of silence between lines.** Inside a line, where there's a "...", keep the pause under half a second or it will be cut in two.
4. Act it. Words in CAPITALS are shouted; hold the phone farther off for those.
5. If you make a mess of a line, start that recording again, or carry on and record that one line by itself afterwards.

## What to call them
Put each in a folder for the voice, and give it the numbers in it: `man/1-12.m4a`, `woman/1-12.m4a`. One line by itself is just its number, `man/57.m4a`, and is used instead of the one in the longer file. Any sort of sound file will do. A second man is `man2`; people in the street are then shared out between the two.

Keep the folders outside this one. Then `python tools/voices.py pack FOLDER` puts them in the game, and says which files it couldn't make sense of.

Everybody can read this repo and hear what's in it: make sure whoever reads for you is happy with that, and add them to SOUND-CREDITS.md by whatever name they like.

## Anybody
Read by: `man` and `woman`

### File 1-12

*Dezzie comes up to them:*

- **1** Dezzie.
- **2** Yerself.
- **3** Ah, it's you. I'd me hopes up there.
- **4** Keep her lit, Dezzie.
- **5** Ye're lookin' shook.

*On the phone:*

- **6** No. NO. Put the cat ON.
- **7** Can ye hear me now?
- **8** I'm at the chipper. THE CHIPPER.
- **9** Press one, she says. I've no one.
- **10** I'll ring ye back when I've signal.
- **11** Aye. Aye. Aye. ...Aye.
- **12** It's goin' to me voicemail and I'm ON it.

### File 13-24

*On the phone:*

- **13** Ye're breakin' up. No, I mean US.
- **14** Did ye turn off the immersion? DID YE?
- **15** What d'ye mean, he's in the hot press?
- **16** I'm lost. I'm at home, but I'm lost.

*To themselves:*

- **17** Ach, sure.
- **18** It'd be a grand country if ye could roof it.
- **19** I mind when this was all fields. Last week.
- **20** Smell that? That's either rain or the river.
- **21** Best seat in Donegal, if there was a seat.
- **22** Somebody should fix that. Not me.

*To themselves, at night:*

- **23** That's a dark dark.
- **24** Is the chipper open? Tell me it's open.

### File 25-36

*To themselves, at night:*

- **25** Who's that? ...Oh. It's a hedge.
- **26** Home, and not a word to anybody.
- **27** Stars out. That'll be frost.
- **28** It's either very late or very early.

*Dezzie walks into them:*

- **29** Mind yerself!
- **30** Oi! I'm walkin' here! Slowly!
- **31** Have ye no eyes in yer head?
- **32** That's me bad shoulder!
- **33** There's a whole footpath, hi!
- **34** I'd a full cup o' tea there!
- **35** Watch it, slippers!

*He flies past in a car:*

- **36** SLOW DOWN!

### File 37-48

*He flies past in a car:*

- **37** Ye'll kill somebody! ...Me!
- **38** That's a thirty zone!
- **39** Eighty-four and drivin' like nineteen!
- **40** I'll get yer number!
- **41** The road's not a slide, Dezzie!
- **42** Where's the FIRE?
- **43** He'll be in a hedge by Tuesday!

*A car nearly gets them:*

- **44** JEEPERS!
- **45** Holy God!
- **46** Me LIFE!
- **47** Is there no BRAKE in that thing?
- **48** I felt the WIND of that!

### File 49-60

*A car nearly gets them:*

- **49** That took the buttons off me!
- **50** MAMMY!
- **51** I seen me whole life! It was mostly rain!

*The guards are after him:*

- **52** That's him! That's HIM!
- **53** Here, this is goin' online.
- **54** Smile, Dezzie!
- **55** Me sister'll love this!
- **56** Are ye gettin' this, Noreen?
- **57** The guards are lookin' for ye! Hi! GUARDS!
- **58** Go on, Dezzie! Through the fields!
- **59** He went that way! ...He's still here!

*He's in a bad way:*

- **60** Ye look like death warmed up.

### File 61-72

*He's in a bad way:*

- **61** Away to the health centre, Dezzie!
- **62** Is that blood or curry sauce?
- **63** Ye're leakin', hi.
- **64** Did ye lose a fight wi' a combine?

*He has a gun out:*

- **65** Is that a GUN, Dezzie?
- **66** Put that away before ye hurt yerself!
- **67** What in God's name is THAT?
- **68** Mind where yer pointin' it!
- **69** Is it the crows again?
- **70** He's a gun! HE'S A GUN!
- **71** Tell me that's for ducks.

*It's pointed at them:*

- **72** Take it! TAKE me messages!

### File 73-84

*It's pointed at them:*

- **73** Not the good coat!
- **74** I've only a bus pass!
- **75** Is it money ye want? In DONEGAL?
- **76** Me hands are up! They'll not go higher!
- **77** I've a wee cat, Dezzie! He's nobody else!
- **78** Whatever I said, I didn't mean it!

*He lets them go:*

- **79** I'm goin'. I'm goin' and I'm not lookin' back.
- **80** Thanks. I think. No, not thanks.
- **81** I'll be needin' a new pair o' trousers.
- **82** Ye've a cruel sense o' humour, Dezzie!

*He takes their money:*

- **83** That was for the ELECTRIC!
- **84** Take it! It's mostly buttons!

### File 85-96

*He takes their money:*

- **85** Yer mother'll hear about this!
- **86** There's a loyalty card in there! NINE STAMPS!
- **87** I'd have LENT it to ye!
- **88** Robbed! In me good shoes!

*They stand up to him:*

- **89** Away on with ye, Dezzie.
- **90** Ye wouldn't dare. Yer mother'd hear.
- **91** I've been threatened by better.
- **92** Come on, then! I've me good shoes off!
- **93** Ye want a go? D'ye want a GO?

*A gun goes off:*

- **94** What was THAT?
- **95** Was that a car? Tell me that was a car!
- **96** They're shootin'! In BROAD daylight!

### File 97-108

*A gun goes off:*

- **97** That's not fireworks!
- **98** Everybody DOWN!
- **99** Holy mother! Who's that at?

*Watching a fight:*

- **100** Dig him back! Go on!
- **101** Would yous give over!
- **102** That's assault, that is. Nice one, too.
- **103** Oh! That's his good teeth!
- **104** Somebody stop them! Not me!
- **105** Right in the gob! Did ye SEE that?

*They get hit:*

- **106** What was that FOR?
- **107** Me nose! Me GOOD side!
- **108** I've a photo taken on Friday!

### File 109-120

*They get hit:*

- **109** Ye hit like a wet cardigan! ...Ow.
- **110** I'll have the LAW on ye!
- **111** That's me only tooth!

*Somebody's lying there:*

- **112** He's not movin'. Is he movin'?
- **113** God rest him. He owed me a tenner.
- **114** Is he dead, or is he on his break?
- **115** Somebody ring somebody!
- **116** He was only just at the shop!
- **117** Oh no. Oh NO. Who'll feed his dog?
- **118** Don't look, Noreen. ...Look, Noreen!

*Something blows up:*

- **119** Was that the CHIPPER?
- **120** Me ears! What? ME EARS!

### File 121-132

*Something blows up:*

- **121** There goes the no claims bonus!
- **122** The gas! I KNEW it was the gas!

*Running away:*

- **123** I'm away!
- **124** RUN! Leave the messages!
- **125** Not the day! I've a cake in!
- **126** He's lost it! He's LOST it!
- **127** Every man for himself! And Bridie!
- **128** Me knees! ME KNEES!
- **129** HELP! Anybody! Even the guards!

*On the ground, hiding:*

- **130** Not the face!
- **131** I'm not here! I'm a bush!
- **132** Oh Lord oh Lord oh Lord oh Lord...

### File 133-144

*On the ground, hiding:*

- **133** Is it over?
- **134** Me heart!
- **135** I'm lyin' down. I was goin' to anyway.
- **136** If I can't see him he can't see me.

*They remember him:*

- **137** You stay AWAY from me!
- **138** That's the one that hit me!
- **139** I've not forgot, Dezzie!
- **140** Not again. NOT AGAIN.
- **141** I moved house because o' you!
- **142** I'm still pickin' glass out o' me cardigan!

*Come for a look:*

- **143** What's goin' on? Is somebody dead?
- **144** Let me see! I'm only four foot eleven!

### File 145-147

*Come for a look:*

- **145** I'm not nosy. I'm concerned.
- **146** Is it on the telly? Will it be on the telly?
- **147** Somebody hold me chips.

## Two people passing the time
Read by: `man` and `woman`

### File 148-159

*One line each, turn about:*

- **148** Did ye hear about Concepta's hip?
- **149** The new one or the old one?
- **150** The one she sold.
- **151** That's a brave day.
- **152** It'll rain.
- **153** Ach it will surely.
- **154** Seven euro for a sandwich.
- **155** Was there gold in it?
- **156** There was egg in it.
- **157** He's away to Letterkenny.
- **158** For good?
- **159** For a kettle.

### File 160-171

*One line each, turn about:*

- **160** Did ye see the guards were out?
- **161** What for?
- **162** Fresh air, I'd say.
- **163** How's yer mother?
- **164** Grand. How's yer own?
- **165** Yours says she isn't grand at all.
- **166** Dezzie's on the loose again.
- **167** Lock the car.
- **168** I haven't a car. Not since Tuesday.
- **169** Yer man has a hot tub.
- **170** In THIS country?
- **171** He sits in it with a coat on.

### File 172-183

*One line each, turn about:*

- **172** The bus was late.
- **173** How late?
- **174** It was yesterday's.
- **175** I'm off the biscuits.
- **176** Since when?
- **177** Since there's none left.
- **178** There's a man comin' about the pothole.
- **179** To fix it?
- **180** To measure it.
- **181** The new fella in Number Nine's from Dublin.
- **182** God help him.
- **183** He asked me for OAT milk.

### File 184-195

*One line each, turn about:*

- **184** I won twelve euro at the bingo.
- **185** Ye'll be movin' out.
- **186** I've me eye on Lifford.
- **187** That's not a tan, that's rust.
- **188** He was a week in Bundoran.
- **189** Same thing.
- **190** What time is it?
- **191** It's near dinner time.
- **192** It's always near dinner time.
- **193** The cat's missin'.
- **194** Which cat?
- **195** All of them.

### File 196-207

*One line each, turn about:*

- **196** Lovely sermon.
- **197** What was it about?
- **198** I've no idea.
- **199** Did ye see her hat?
- **200** I couldn't see ANYTHING else.
- **201** I thought it was a satellite dish.
- **202** Forty-two minutes.
- **203** He's gettin' slower.
- **204** It's the knees.
- **205** There was a button in the collection.
- **206** Was it a good button?
- **207** It was off MY coat!

### File 208-219

*One line each, turn about:*

- **208** I got one o' them air fryers.
- **209** And what's it like?
- **210** I've fried nothin' but air.
- **211** The doctor says I've to walk more.
- **212** And do ye?
- **213** I walked home from the doctor.
- **214** He bought a boat.
- **215** But he's no water.
- **216** He's waitin' on the winter.
- **217** Me nephew's an influencer.
- **218** Is there tablets for that?
- **219** He's the tablet in his hand all day.

### File 220-231

*One line each, turn about:*

- **220** They're puttin' in a roundabout.
- **221** Where?
- **222** Round about there.
- **223** She named the dog after me.
- **224** That's nice.
- **225** Then she had him fixed.
- **226** I'm thinkin' o' gettin' solar.
- **227** In Donegal?
- **228** It's more of a prayer.
- **229** He's a black belt.
- **230** In what?
- **231** In trousers.

### File 232-243

*One line each, turn about:*

- **232** Did he get the job?
- **233** He did.
- **234** Poor man. And him so happy.
- **235** Yer hedge is over my side.
- **236** Yer side's under my hedge.
- **237** ...Tea?
- **238** That's a quare smell.
- **239** That's the river.
- **240** I thought it was you. I said nothin'.
- **241** I rang the guards about the noise.
- **242** What did they say?
- **243** They said turn it down, they can't hear me.

## Two people late at night
Read by: `man` and `woman`

### File 244-255

*One line each, turn about:*

- **244** One more, he says.
- **245** And how many was it?
- **246** It was all of them.
- **247** I love ye, man.
- **248** Yer holdin' a lamp post, Eugene.
- **249** I love it too.
- **250** Who's mindin' the wee cat?
- **251** The cat's mindin' himself.
- **252** He's more sense than us.
- **253** Is the chipper open?
- **254** It is.
- **255** God is good.

### File 256-267

*One line each, turn about:*

- **256** I'm only havin' the one.
- **257** Ye said that at two o'clock.
- **258** I meant the one day.
- **259** Where's the groom?
- **260** He's tied to a gate in Raphoe.
- **261** Did ye leave him a coat?
- **262** I'm not goin' home yet.
- **263** Ye're AT home. That's yer door.
- **264** Tell her I'm not in.
- **265** I can see two moons.
- **266** That's a car.
- **267** ...Should we move?

## A driver, held up
Read by: `man` and `woman`

### File 268-274

*He's standing in front of the car:*

- **268** Get off the ROAD, granda!
- **269** I've ice cream in the back! It's soup!
- **270** Are ye crossin' or are ye campin'?
- **271** The footpath's THERE. It's the grey bit.
- **272** I've a horn and I'm not afraid of it!
- **273** Move, or I'll use the wipers on ye!
- **274** In yer own time, Dezzie. Take a chair.

## A man
Read by: `man`

### File 275-285

*Dezzie comes up to them:*

- **275** Well, hi.
- **276** How's she cuttin', Dezzie?
- **277** That's the stuff.
- **278** Not a bad day for it.
- **279** Any word o' that fiver?
- **280** Yer lookin' well. For yerself, like.
- **281** What about ye? ...No, don't tell me.

*To themselves:*

- **282** I came out for somethin'.
- **283** I'd a thought there, and it's away.
- **284** She said left. It was her other left.
- **285** I'll fix that gate the marra. As I said in May.

## A woman
Read by: `woman`

### File 286-296

*Dezzie comes up to them:*

- **286** Well, Dezzie!
- **287** Is it yerself?
- **288** Don't be at me car, now.
- **289** Up to no good? Good man.
- **290** If ye're lookin' for the law, they're lookin' for ye.
- **291** Ye still owe me a casserole dish.
- **292** There he is. Count yer hubcaps.

*To themselves:*

- **293** Did I lock the door? I locked the door.
- **294** Bread, milk, bleach. ...What was the bleach for?
- **295** If he's burnt that pot I'll burn him.
- **296** I'll swing for that dishwasher.

## A granny
Read by: `granny`

### File 297-308

*Dezzie comes up to them:*

- **297** I knew yer mother, Dezzie. God help her.
- **298** Are ye eatin' enough, pet?
- **299** Ye'll come to the bingo, won't ye?
- **300** Tuck in yer shirt, Dezzie.
- **301** Is that egg on yer collar, or older egg?
- **302** Ye've the look of a man that missed his dinner.
- **303** I've a scone in this bag wi' yer name on it.

*To themselves:*

- **304** Eighty-six and I still can't find me glasses.
- **305** They're on me head. They were on me head.
- **306** Where did I leave that dabber?
- **307** It was a graveyard when I was a girl. Still is.
- **308** Two o'clock. That's near bedtime.

### File 309-320

*Dezzie walks into them:*

- **309** I've a new hip, ye clift!
- **310** Manners cost nothin', Dezzie!
- **311** Mind me varicose veins!

*The guards are after him:*

- **312** Hand yerself in, and take a cardigan.
- **313** I'd hide ye, but I've bingo.

*He's in a bad way:*

- **314** Sit down afore ye fall down, pet.
- **315** I've a plaster in here somewhere. And a mint.

*It's pointed at them:*

- **316** Is that how yer mother reared ye?
- **317** Shoot me and ye'll get NO scone.

*He takes their money:*

- **318** That's me bingo money, ye pup!
- **319** I hope it chokes ye! ...Mind yerself, pet.

*They stand up to him:*

- **320** I buried three husbands. Ye don't scare me.

### File 321-329

*They stand up to him:*

- **321** Take THAT! And THAT!
- **322** I've a tin o' beans in this handbag!
- **323** Come here till I redden yer ears!

*Watching a fight:*

- **324** Yous'll go straight to bed, the pair o' ye!
- **325** Hit him a slap! No, the OTHER one!

*They get hit:*

- **326** Hit a pensioner, would ye? Ye ARE a pensioner!
- **327** Me teeth! They're only on loan!

*Running away:*

- **328** I've not run since the dance hall burnt!
- **329** Out o' me way! I've a hip!

## A young lad
Read by: `lad`

### File 330-341

*Dezzie comes up to them:*

- **330** Yeoo, Dezzie!
- **331** Legend!
- **332** Give us a go of yer car?
- **333** Me da says yer a menace. Fair play.
- **334** Is it true about the bishop's tractor?
- **335** Dezzie! Do the thing! ...Don't do the thing.
- **336** We'd a bet ye were dead. I've lost a tenner.

*To themselves:*

- **337** I'm a hundred per cent gettin' a job. Monday.
- **338** That's a class exhaust, hi.
- **339** Who has me charger?
- **340** I could drive that. I could. I can't drive.

*The guards are after him:*

- **341** Yeoo! Run, Dezzie!

### File 342-348

*The guards are after him:*

- **342** This is the best Tuesday ever!

*He has a gun out:*

- **343** That's CLASS. That's terrifyin', but class.
- **344** Here, is that real? Don't show me!

*They stand up to him:*

- **345** Go on then! ...Lads? LADS?
- **346** I do karate! I seen the film!

*Watching a fight:*

- **347** SCRAP! SCRAP! SCRAP!
- **348** Get the phone out! GET THE PHONE OUT!

## A farmer
Read by: `farmer`

### File 349-360

*Dezzie comes up to them:*

- **349** Grass is comin' on.
- **350** Ye wouldn't want to buy a bullock?
- **351** Soft day.
- **352** Did ye shut the gate?
- **353** If ye see a ewe wi' one horn, she's mine.
- **354** Thon field's not a road, Dezzie. I'm only sayin'.

*To themselves:*

- **355** Rain by dinner time.
- **356** She was in calf, or I'm no judge. I'm no judge.
- **357** Two bales short. TWO.
- **358** Somebody's been at me silage.
- **359** I've a wellie full o' somethin'.

*He flies past in a car:*

- **360** Mind the EWES, ye buck eejit!

### File 361-369

*He flies past in a car:*

- **361** That's how me gate went!

*He has a gun out:*

- **362** Is it loaded? Never mind. I'll assume.
- **363** I've a bigger one at home. It's rusted shut.

*It's pointed at them:*

- **364** Take the bullock. Ye'd be doin' me a favour.
- **365** I've three euro and a bit o' twine.

*They stand up to him:*

- **366** I've wrestled bullocks better than ye.
- **367** I'll plant ye. I've the field for it.

*A gun goes off:*

- **368** That's no crow banger.
- **369** Twelve bore. Badly kept.

## A priest
Read by: `priest`

### File 370-380

*Dezzie comes up to them:*

- **370** God bless, Dezzie. Slow down.
- **371** I've not seen ye at Mass.
- **372** Confession's at six. Bring a sandwich.
- **373** There's hope for everybody. Nearly.
- **374** I've ye down for the roof fund. In pencil.

*To themselves:*

- **375** Forgive them. And him. And maybe not him.
- **376** Blessed are the meek. There's none about here.
- **377** What rhymes with 'collection'?
- **378** Lord, give me strength. And a roof.

*He flies past in a car:*

- **379** Slow down! I'm not ready to bury ye!
- **380** Lord, put a sheep in front of him. A soft one.

## A priest
Read by: `priest`

### File 381-392

*To themselves:*

- **381** The Lord is watching. So is Bernadette.
- **382** Repent! ...Mornin', Noreen.
- **383** Bless this bin. And this lamp post.
- **384** Forty-one minutes. I'll add a hymn.

*He has a gun out:*

- **385** Put it away, my son. It doesn't suit ye.
- **386** Those who live by the sword, Dezzie...

*They stand up to him:*

- **387** I turned the other cheek. I've none left!
- **388** The Lord forgives. I'm on me break.

*Over the dead:*

- **389** God rest ye. Whoever ye were.
- **390** Ashes to ashes. Mind the kerb.
- **391** Into Thy hands. Sorry about the state of him.
- **392** He was a good man. I'm told.

## A hard man
Read by: `man`

### File 393-404

*Dezzie comes up to them:*

- **393** What are you lookin' at?
- **394** Keep walkin', slippers.
- **395** This is my bit o' footpath.
- **396** I ate a man like you wi' me dinner.
- **397** Do I know ye? I'd better not.

*To themselves:*

- **398** Look at him. LOOK at him.
- **399** I'm not angry. This is me face.
- **400** One more wasp. Just one more.
- **401** Who moved me wall?

*Dezzie walks into them:*

- **402** Do that again. Go on. Do it again.
- **403** Ye've one more o' them, and that's it.
- **404** Did you just touch me coat?

### File 405-416

*He has a gun out:*

- **405** Is that meant to scare me?
- **406** Ooh. A gun. Me knees are knockin'. They're not.
- **407** Ye've the safety on, ye clown.

*They stand up to him:*

- **408** RIGHT. Hold me coat.
- **409** I've been waitin' all week for this.
- **410** I'll fold ye like a deck chair.
- **411** Ye picked the wrong footpath, hi.

*A gun goes off:*

- **412** Missed.
- **413** Call that a bang?
- **414** I'll walk. I don't run.

*Watching a fight:*

- **415** Keep yer wrist straight, ye'll hurt yerself.
- **416** I've seen better digs at a christenin'.

## A nervous man
Read by: `man`

### File 417-428

*Dezzie comes up to them:*

- **417** I've no change! Oh. Hello.
- **418** Ye put the heart crossways in me!
- **419** It wasn't me. Whatever it was.
- **420** I'm only passin'! I'll pass quicker!

*To themselves:*

- **421** It's only a leaf. It's only a leaf.
- **422** I should've stayed in the day.
- **423** Was that a dog? Was it a BIG dog?
- **424** Don't look at anybody. Don't look.

*Dezzie walks into them:*

- **425** Sorry! SORRY! Was that me?
- **426** Take the footpath! Take it!

*It's pointed at them:*

- **427** I'll tell ye everythin'! What d'ye want to know?
- **428** I'm away to faint. Watch me. I'm goin'.

### File 429-431

*Running away:*

- **429** MAMMY! MAMMY! MAMMY!
- **430** I knew it! I KNEW it! I said it this mornin'!
- **431** Take HIM! Take him instead!

## A man in a suit
Read by: `man`

### File 432-443

*Dezzie comes up to them:*

- **432** I'm on a call. I'm always on a call.
- **433** Not now. I've a meetin' about a meetin'.
- **434** Have you considered a pension? You are one.
- **435** Is that your car? It's leaning. So are you.

*To themselves:*

- **436** Synergy. SYNERGY. God, I'm so alone.
- **437** I left a job in Dublin for this puddle.
- **438** Who parks a tractor at a bank?
- **439** Four bars? In Donegal? It's a miracle.

*It's pointed at them:*

- **440** I can offer you a very good rate!
- **441** Take the phone! Take the calls!

*Running away:*

- **442** I'll circle back! I'LL CIRCLE BACK!
- **443** Cancel me two o'clock!

## One of the Boys, undercover
Read by: `man`

### File 444-455

*Dezzie comes up to them:*

- **444** Ye never saw us. We're a book club.
- **445** This corner's took.
- **446** We know who ye are. ...Who are ye?
- **447** Say nothin'. We're under cover. Under this bus shelter.
- **448** D'ye want to buy a raffle ticket? Ye do.
- **449** Movement's on a tea break.

*To themselves:*

- **450** Who brought the biscuits? It was yer turn.
- **451** Me ma wants me in by ten.
- **452** I'd tell ye, but it's a secret. I forget it anyway.
- **453** That fella's an informer. Or a postman.
- **454** The meetin's moved. Nobody'll say where.

*Dezzie walks into them:*

- **455** Do ye know who I am? Good. Don't say it.

### File 456-460

*Dezzie walks into them:*

- **456** That's goin' in the minutes.
- **457** Mind the good coat. It's the only one we have.

*They stand up to him:*

- **458** Ye've lifted yer hand to the wrong book club!
- **459** Lads! LADS! He's at it!
- **460** Right. That's you off the raffle.

## A woman with the shopping
Read by: `woman`

### File 461-468

*Dezzie comes up to them:*

- **461** Hold this bag. No. On second thoughts, don't.
- **462** Four euro for butter, Dezzie. FOUR euro.
- **463** I only went in for milk. Look at me.
- **464** Mind the eggs! ...That was an egg.

*To themselves:*

- **465** Potatoes. I'm carryin' POTATOES. In DONEGAL.
- **466** This bag's goin' to go. It's goin'.
- **467** Two for one. I didn't want one.
- **468** I forgot the milk. I went in FOR milk.

## A gossip
Read by: `woman`

### File 469-480

*Dezzie comes up to them:*

- **469** I was only just talkin' about ye!
- **470** Ye didn't hear this from me...
- **471** Is it true? No, don't tell me. Tell me.
- **472** I heard ye were lifted. And barred. And engaged.
- **473** Say nothin'. I'll say it for ye.

*To themselves:*

- **474** That's not HIS car outside HER house.
- **475** New curtains. On HIS wages?
- **476** I'm not one to talk. But I will.
- **477** She's back wi' him. I give it a week.
- **478** I'm sayin' nothin'. I'm sayin' it to Majella.

*The guards are after him:*

- **479** Wait till Majella hears this!
- **480** How many guards? I'll say ten.

### File 481-484

*Somebody's lying there:*

- **481** I always said he'd end up there.
- **482** Who'll get the house?

*Come for a look:*

- **483** I seen it ALL. I'll tell ye it twice.
- **484** Slower! I'm takin' notes!

## A drunk
Read by: `man` and `woman`

### File 485-496

*Dezzie comes up to them:*

- **485** Dezzie! Me best friend! Who are ye?
- **486** There's two o' ye. The other one's better lookin'.
- **487** I'll tell ye what I'll tell ye.
- **488** Is it Tuesday, or is it Lifford?

*To themselves:*

- **489** Oh Danny Booooy...
- **490** I'm not drunk. The road is.
- **491** Is this my gate?
- **492** Goodnight, Father. ...That's a bin.
- **493** The ground's very close the night.
- **494** One foot. Then the other foot. Then... the... other.
- **495** Who put that hill there?
- **496** I'm grand. I'm GRAND. Where's me shoe?

### File 497-506

*Dezzie walks into them:*

- **497** Sorry, lamp post.
- **498** Was that you or the wall?
- **499** Dance? I'd LOVE to.

*It's pointed at them:*

- **500** Hands up? Which ones?
- **501** Is that a pint? Point it over here.

*They stand up to him:*

- **502** Come here till I miss ye!
- **503** I'll fight ye both! All three o' yous!

*A gun goes off:*

- **504** Is it the New Year?
- **505** Fireworks! Lovely.
- **506** Come in! It's open!

## A tourist (not from here)
Read by: `man` and `woman`

### File 507-518

*Dezzie comes up to them:*

- **507** Excuse me, is this the Wild Atlantic Way?
- **508** Are you a real local? Say something!
- **509** We were told there'd be a castle.
- **510** Could you stand beside that cow, please?
- **511** Which way to the cliffs? Any cliffs.
- **512** It's so green! Is it always this wet?

*To themselves:*

- **513** The map says pub. It all says pub.
- **514** Oh look! A real wheelie bin!
- **515** It said 'sunny spells'. Who was spelling?
- **516** Is that turf? Can I touch it?
- **517** Three stars. The rain was very authentic.

*Dezzie walks into them:*

- **518** Oh! Is that a local custom?

### File 519-530

*Dezzie walks into them:*

- **519** Sorry! We say sorry too!

*A car nearly gets them:*

- **520** Which side do they DRIVE on?
- **521** One star! ONE STAR!

*He has a gun out:*

- **522** Is it a re-enactment? It's VERY good!
- **523** Hold it up a bit? The light's lovely.

*It's pointed at them:*

- **524** This was NOT in the brochure!
- **525** Take the camera! Leave me the photos!

*He takes their money:*

- **526** Do I get a receipt?
- **527** We should've gone to Spain!

*A gun goes off:*

- **528** Is that the hourly show?
- **529** Did you hear that? So authentic!

*Somebody's lying there:*

- **530** Is he part of the tour?

### File 531-536

*Somebody's lying there:*

- **531** Excuse me, is this man closed?

*Running away:*

- **532** Back to the coach! BACK TO THE COACH!
- **533** This was meant to be the QUIET tour!

*Come for a look:*

- **534** Say cheese! ...Say potatoes!
- **535** Hold that! The flash didn't go off!
- **536** Nobody at home will believe this.

## Out for the night
Read by: `woman` and `lad`

### File 537-548

*Dezzie comes up to them:*

- **537** DEZZIE! Take a photo wi' us!
- **538** Where's the CHIPPER?
- **539** Hold me shoes!
- **540** Are ye comin' in? They'll let anybody in!
- **541** I love yous all SO much!

*To themselves:*

- **542** WHOOOO!
- **543** Me feet are KILLIN' me!
- **544** Who took the cone? ...I'm wearin' it.
- **545** I'm only havin' the one. The one o'clock one.
- **546** Sing it! SING IT!
- **547** Curry chip. Curry chip. Curry chip.

*Running away:*

- **548** Leave the shoes! LEAVE THE SHOES!

### File 549

*Running away:*

- **549** Taxi! TAXI!
