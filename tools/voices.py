#!/usr/bin/env python3
"""Real people's voices for the street talk. Needs numpy and ffmpeg. VOICES.md is what they read from, and says how.

  python tools/voices.py script         after changing src/TalkLines.cs: new lines get new numbers (nobody's number ever changes), and VOICES.md is written again
  python tools/voices.py pack FOLDER    makes data/voices.gz out of FOLDER/man/12.m4a, FOLDER/woman/40-51.wav and so on
  python tools/voices.py pack FOLDER --look    only says what it would do

A file called 40-51 has those lines in it, in order, with a gap between them. A file with one number wins over one with many.
A folder is a sort of voice (man, woman, granny, lad, farmer, priest); a second reader of a sort is man2, woman2.
data/voices.gz: for each recording, whose voice, the words, seconds, and an mp3 (src/Sound.cs reads it)."""
import gzip, os, re, struct, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
LINES, LIST, SCRIPT, OUT = (os.path.join(ROOT, *p) for p in (('src', 'TalkLines.cs'), ('tools', 'voices.txt'), ('VOICES.md',), ('data', 'voices.gz')))
VOICES = ('man', 'woman', 'granny', 'lad', 'farmer', 'priest')
RATE, GAP, MOST = 24000, 1.0, 12   # samples a second; a silence this long ends a line; lines to a file
# who says it: what to call them, and whose voices are wanted
WHO = {
    'any': ('Anybody', 'man woman'), 'yarn': ('Two people passing the time', 'man woman'), 'nights': ('Two people late at night', 'man woman'), 'driver': ('A driver, held up', 'man woman'),
    'man': ('A man', 'man'), 'woman': ('A woman', 'woman'), 'granny': ('A granny', 'granny'), 'lad': ('A young lad', 'lad'), 'farmer': ('A farmer', 'farmer'),
    'priest': ('A priest', 'priest'), 'preacher': ('A priest', 'priest'), 'hardman': ('A hard man', 'man'), 'coward': ('A nervous man', 'man'), 'suit': ('A man in a suit', 'man'), 'ra': ('One of the Boys, undercover', 'man'),
    'messages': ('A woman with the shopping', 'woman'), 'gossip': ('A gossip', 'woman'), 'drunk': ('A drunk', 'man woman'), 'tourist': ('A tourist (not from here)', 'man woman'), 'nightout': ('Out for the night', 'woman lad')}
WHEN = {
    'hello': 'Dezzie comes up to them', 'phone': 'on the phone', 'mutter': 'to themselves', 'night': 'to themselves, at night', 'bump': 'Dezzie walks into them', 'fast': 'he flies past in a car', 'jump': 'a car nearly gets them',
    'wanted': 'the guards are after him', 'hurt': "he's in a bad way", 'gun': "he has a gun out", 'aimed': "it's pointed at them", 'spared': 'he lets them go', 'robbed': 'he takes their money', 'brave': 'they stand up to him',
    'shot': 'a gun goes off', 'punch': 'watching a fight', 'hit': 'they get hit', 'body': "somebody's lying there", 'bless': 'over the dead', 'blast': 'something blows up', 'flee': 'running away', 'cower': 'on the ground, hiding',
    'again': 'they remember him', 'gawk': 'come for a look', 'road': "he's standing in front of the car", 'yarn': 'one line each, turn about'}

def spoken():
    """(who, when, words) of every line in TalkLines.cs, in order"""
    src, out, who, when = open(LINES, encoding='utf-8').read(), [], None, None
    for m in re.finditer(r'//[^\n]*|"((?:[^"\\]|\\.)*)"|string\[\]\[\] (\w+)', src):
        if m[2]: who, when = m[2].lower().replace('yarns', 'yarn'), 'yarn'
        elif m[1] is not None:
            s = re.sub(r'\\(.)', r'\1', m[1])
            if re.fullmatch(r'[a-z]+\.[a-z]+', s) and src[:m.start()].endswith('['): who, when = s.split('.')
            else: out.append((who, when, s))
    return out

def listed():
    """number: (still in the game, who, when, words)"""
    if not os.path.exists(LIST): return {}
    rows = (l.rstrip('\n').split('|', 3) for l in open(LIST, encoding='utf-8') if l.strip() and l[0] != '#')
    return {int(n.lstrip('-')): (n[0] != '-', who, when, s) for n, who, when, s in rows}

def script():
    now, old, seen = spoken(), listed(), set(); by = {}
    for who, when, s in now:
        if who not in WHO or when not in WHEN: sys.exit(f'WHO or WHEN in tools/voices.py has nothing for {who}.{when}')
        by.setdefault(s, (who, when))
    rows = {n: (s in by, *by.get(s, (who, when)), s) for n, (_, who, when, s) in old.items()}; seen = {r[3] for r in rows.values()}
    order = list(WHO); fresh = sorted((s for s in by if s not in seen), key=lambda s: order.index(by[s][0]))   # (sorted keeps the order they came in)
    for n, s in enumerate(fresh, max(rows, default=0) + 1): rows[n] = (True, *by[s], s)
    with open(LIST, 'w', encoding='utf-8', newline='\n') as f:
        f.write("# Every line of street talk and its number, for tools/voices.py. Made by it: don't renumber. A number with - before it isn't in the game any more\n")
        for n in sorted(rows): on, who, when, s = rows[n]; f.write(f"{'' if on else '-'}{n}|{who}|{when}|{s}\n")
    # in runs of one sort of person, short enough to do in one go
    files = []
    for n in sorted(rows):
        r = rows[n]
        if not r[0]: files.append(None); continue
        if not files or files[-1] is None or rows[files[-1][-1]][1] != r[1] or files[-1][-1] != n - 1 or len(files[-1]) >= MOST: files.append([])
        files[-1].append(n)
    files = [f for f in files if f]; live = [r for r in rows.values() if r[0]]
    count = {v: sum(v in WHO[r[1]][1].split() for r in live) for v in VOICES}
    with open(SCRIPT, 'w', encoding='utf-8', newline='\n') as f:
        f.write(HEAD.format(all=len(live), table='\n'.join(f'| `{v}` | {count[v]} | {sum(v in WHO[rows[g[0]][1]][1].split() for g in files)} |' for v in VOICES)))
        was = None
        for g in files:
            who = rows[g[0]][1]; name, voices = WHO[who]
            if who != was: f.write(f"\n## {name}\nRead by: {' and '.join(f'`{v}`' for v in voices.split())}\n"); was = who
            f.write(f"\n### File {g[0]}{f'-{g[-1]}' if len(g) > 1 else ''}\n"); when = None
            for n in g:
                if rows[n][2] != when: when = rows[n][2]; f.write(f'\n*{WHEN[when][0].upper() + WHEN[when][1:]}:*\n\n')
                f.write(f'- **{n}** {rows[n][3]}\n')
    print(f'{len(live)} lines, {len(fresh)} of them new, {len(rows) - len(live)} not used any more; {len(files)} files to a full set')

HEAD = """# Voices: the script

<!-- Made by tools/voices.py out of src/TalkLines.cs. Change the lines there, not here. -->

{all} lines for the people in the street. Whatever hasn't been recorded stays as words on the screen, so do as many as you like, in any order.

| Voice | Lines | Files |
|---|---|---|
{table}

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
"""

# ---------------------------------------------------------------- the recordings
def sound(path):
    import numpy as np
    p = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-af', 'highpass=f=80', '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True)
    if p.returncode: raise ValueError(p.stderr.decode(errors='replace').strip().splitlines()[-1])
    return np.frombuffer(p.stdout, dtype='<f4')

def split(d, gap=GAP):
    """where the talking is, in samples: [from, to] for each stretch with no silence as long as gap in it"""
    import numpy as np
    w = RATE // 50; n = len(d) // w
    if n < 5: return []
    e = np.sqrt((d[:n * w].reshape(n, w).astype('f8') ** 2).mean(1)); loud, floor = np.percentile(e, 98), np.percentile(e, 5)
    if loud < 1e-4: return []
    on = np.flatnonzero(e > max(loud * .035, min(floor * 3, loud * .2))); out = []
    for i in on:
        if out and (i - out[-1][1]) * .02 < gap: out[-1][1] = i; out[-1][2] += 1
        else: out.append([i, i, 1])
    return [[max(0, a - 4) * w, min(n, b + 9) * w] for a, b, k in out if k >= 6]   # (less than an eighth of a second of it is a click or a chair). A bit is left on both ends: words start and stop quietly

def ready(d):
    """as loud as the rest at its loudest third of a second, and an mp3"""
    import numpy as np
    d = d.astype('f8'); w = min(RATE // 3, len(d)); c = np.concatenate([[0], np.cumsum(d * d)]); rms = np.sqrt((c[w:] - c[:-w]).max() / w); d *= .2 / max(rms, 1e-6)
    d = np.where(np.abs(d) > .7, np.sign(d) * (.7 + .25 * np.tanh((np.abs(d) - .7) / .25)), d); k = RATE // 100; d[:k] *= np.linspace(0, 1, k); d[-k:] *= np.linspace(1, 0, k)
    p = subprocess.run(['ffmpeg', '-v', 'error', '-f', 'f32le', '-ar', str(RATE), '-ac', '1', '-i', '-', '-c:a', 'libmp3lame', '-b:a', '56k', '-map_metadata', '-1', '-id3v2_version', '0', '-write_id3v1', '0', '-f', 'mp3', '-'], input=d.astype('<f4').tobytes(), capture_output=True, check=True)
    return len(d) / RATE, p.stdout

def pack(folder, look):
    rows, takes, bad = listed(), {}, []
    for voice in sorted(os.listdir(folder)):
        at = os.path.join(folder, voice)
        if not os.path.isdir(at) or voice[0] == '.': continue
        if voice.rstrip('0123456789') not in VOICES: bad.append(f'{voice}/: not a sort of voice ({", ".join(VOICES)})'); continue
        for name in sorted(os.listdir(at)):
            if name[0] == '.': continue
            m = re.match(r'(\d+)(?:\s*[-_]\s*(\d+))?(?!\d)', name)
            if not m: bad.append(f"{voice}/{name}: doesn't start with a number"); continue
            a, b = int(m[1]), int(m[2] or m[1]); want = list(range(a, b + 1)); one = a == b
            if b < a or any(n not in rows for n in want): bad.append(f'{voice}/{name}: no such lines'); continue
            try: d = sound(os.path.join(at, name))
            except ValueError as e: bad.append(f'{voice}/{name}: {e}'); continue
            parts = split(d, 1e9 if one else GAP)
            if len(parts) != len(want): bad.append(f"{voice}/{name}: {len(parts)} lines heard in it, not {len(want)}" + (' (they start at ' + ', '.join(f'{p[0] / RATE:.1f}' for p in parts) + ' s)' if parts else '')); continue
            for n, (x, y) in zip(want, parts):
                if (voice, n) in takes and takes[voice, n][0] == one: bad.append(f'{voice}/{name}: line {n} is in another file too; this one is used')
                if one or not takes.get((voice, n), (False,))[0]: takes[voice, n] = (one, d[x:y].copy())
    takes = {k: v for k, v in takes.items() if rows[k[1]][0]}
    for v in sorted({k[0] for k in takes}): print(f'{v}: {sum(k[0] == v for k in takes)} lines')
    live = [n for n, r in rows.items() if r[0]]; print(f'{len({n for _, n in takes})} of {len(live)} lines have a voice')
    for b in bad: print('LOOK AT', b)
    if look or not takes: return
    keys = sorted(takes)
    with ThreadPoolExecutor() as ex: done = list(ex.map(lambda k: ready(takes[k][1]), keys))
    def text(s):
        b = s.encode(); n = len(b); o = b''
        while n > 127: o += bytes([n & 127 | 128]); n >>= 7
        return o + bytes([n]) + b
    with open(OUT, 'wb') as f, gzip.GzipFile('', 'wb', 9, f, 0) as z:
        for (v, n), (secs, mp3) in zip(keys, done): z.write(text(v) + text(rows[n][3]) + struct.pack('<fi', secs, len(mp3)) + mp3)
    print(f'data/voices.gz: {len(keys)} recordings, {sum(s for s, _ in done):.0f} s, {os.path.getsize(OUT) / 1e6:.1f} MB')

if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if x != '--look']
    if a == ['script']: script()
    elif len(a) == 2 and a[0] == 'pack' and os.path.isdir(a[1]): pack(a[1], '--look' in sys.argv)
    else: sys.exit(__doc__)
