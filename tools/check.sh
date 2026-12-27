#!/bin/bash
# Builds the game, runs its own tests, and exits 1 if any of them fails (2 if it can't start, 130 if stopped).
#   bash tools/check.sh                 all of them, two at a time if there's memory for it
#   bash tools/check.sh guns jobs-1     only those
#   bash tools/check.sh --baseline      all of them, and keep what they said to compare with later (with names: those again, in the one kept)
#   --one     never two at a time
#   --window  --clicks as well. It opens a window and takes the mouse, so leave the PC alone for it
#   --list    the names
# What each test said is in build/check/last/NAME.txt, and its yes and NO lines, without the numbers, in NAME.marks.
# BASELINE=FOLDER compares with (or keeps) a baseline somewhere else, LIMIT=SECONDS changes every time limit.
# The game never exits with a failure code, so a test is judged by what it prints.
cd "$(dirname "$0")/.." || exit 2

# name | longest it may take, in seconds | goes it gets | what it must say (blank: it has no verdict) | switches
# More than one go: known to fail now and then (STATUS.md). Those are played with nothing beside them: the first half of --jobs failed
# 7 times in 19 by itself and 6 in 8 beside another copy, and the second 1 in 10 and 2 in 7
SHOULD='all as (it|they) should be'
TESTS="
jobs-1     |600|3|^jobs: $SHOULD        |--jobs=1/2
jobs-2     |600|2|^jobs: $SHOULD        |--jobs=2/2
chase      |300|2|^chase: $SHOULD       |--chase --hour=13 --mute
drive      |600|1|                      |--drive=killea,derry
folk       |300|1|                      |--folk --people=60 --cars=40 --mute
rooms      |300|1|^rooms: [1-9][0-9]* tried, 0 wrong|--rooms
guns       |300|1|^guns: $SHOULD        |--guns
seats      |300|1|^seats: $SHOULD       |--seats
talk       |300|1|^talk: $SHOULD        |--talk
nature     |300|1|^nature: $SHOULD      |--nature
trade      |300|1|^trade: $SHOULD       |--trade
smuggle    |300|1|^smuggle: $SHOULD     |--smuggle
border     |300|1|^border: $SHOULD      |--border
border-law |300|1|^border: $SHOULD      |--border=law
border-kit |300|1|^border: $SHOULD      |--border=kit
jack       |300|1|^jack: $SHOULD        |--jack
purse      |300|1|^purse: $SHOULD       |--purse
showroom   |300|1|^showroom: $SHOULD    |--showroom
rise       |300|1|^rise: $SHOULD        |--rise
fall       |300|1|^fall: $SHOULD        |--fall
brawl      |300|1|^brawl: $SHOULD       |--brawl --town=lifford --empty --hour=13
gore       |300|1|                      |--gore --town=lifford --empty --hour=13
pad        |300|1|^pad: $SHOULD         |--pad
hudkeys    |300|1|^hudkeys: $SHOULD, if it now quits by Escape|--hudkeys
ears       |300|1|^ears: $SHOULD        |--ears
walls      |300|1|                      |--walls
check      |300|1|^Derry: .*: all clear |--check
clicks     |300|1|^clicks: $SHOULD      |--clicks
"

trim() { local s=$1; s=${s#"${s%%[![:space:]]*}"}; printf '%s' "${s%"${s##*[![:space:]]}"}"; }
names=(); declare -A limit goes must flags
while IFS='|' read -r n l g m f; do n=$(trim "$n"); [ -n "$n" ] || continue; names+=("$n"); limit[$n]=${LIMIT:-$l} goes[$n]=$g must[$n]=$(trim "$m") flags[$n]=$f; done < <(sed 's/(it|they)/(it\x01they)/g' <<<"$TESTS")
for n in "${names[@]}"; do must[$n]=${must[$n]//$'\x01'/|}; done

most=2 window= keep= want=()
for a in "$@"; do case $a in
    --one) most=1;; --window) window=1;; --baseline) keep=1;; --list) printf '%s\n' "${names[@]}"; exit;;
    -*) sed -n '2,/^cd /{/^#/p}' tools/check.sh; exit 2;;
    *) [ -n "${limit[$a]}" ] || { echo "no test called $a (--list has the names)"; exit 2; }; want+=("$a");;
esac; done
all=; if [ ${#want[@]} = 0 ]; then all=1; for n in "${names[@]}"; do [ $n = clicks ] || want+=($n); done; [ $window ] && want+=(clicks); fi
if [[ " ${want[*]} " == *" clicks "* && ! $window ]]; then echo "clicks needs --window"; exit 2; fi

# (a GODOT that's set already is kept, so that this can be tried with a pretend one)
mine=$GODOT; source ../godot-tools/env.sh || exit 2; GODOT=${mine:-$GODOT}
[ -x "$GODOT" ] || { echo "no Godot at $GODOT"; exit 2; }
out=build/check/last base=${BASELINE:-build/check/baseline}
mkdir -p build && touch build/.gdignore && rm -rf $out && mkdir -p $out || exit 2
tasklist 2>/dev/null | grep -qi '^godot' && echo "NOTE: another Godot is running. It takes memory, and may slow these down"

echo "building"; if ! dotnet build >$out/build.log 2>&1; then grep -E 'error|rror\(s\)' $out/build.log | sort -u | head -20; echo "NOT BUILT: see $out/build.log"; exit 1; fi

# The tests leave his own save alone (JobSave.cs), but a copy is kept, and it's looked at again at the end
save="$APPDATA/Godot/app_userdata/Grand Theft St Johnston"
saved() { cat "$save/gtsj.json" "$save/gtsj.json.old" 2>/dev/null | cksum; }
was=$(saved); for f in gtsj.json gtsj.json.old; do [ -f "$save/$f" ] && { mkdir -p build/check/save && cp -p "$save/$f" build/check/save/ || exit 2; }; done

# Godot's _console.exe starts the game as another program, so the lot has to be stopped, not only the one started here
stop() { local w; w=$(cat /proc/$1/winpid 2>/dev/null); [ -n "$w" ] && taskkill //F //T //PID $w >/dev/null 2>&1; kill -9 $1 2>/dev/null; true; }
halt() { trap '' INT TERM; kill -9 $(jobs -p) 2>/dev/null; wait 2>/dev/null; for f in $out/*.pid; do [ -f "$f" ] && stop $(<"$f") && rm -f "$f"; done; echo "stopped"; exit 130; }
trap halt INT TERM

# only the yes and NO lines, without what's never twice the same: the numbers, what's after them, what was said ("like this"),
# and whether somebody shot is Down, Dead or away (--guns). In --jobs how many times a thing is tried changes too, so there each line is only kept once
marks() { tr -d '\r' <"$1" | grep -E ': (yes|NO)([^A-Za-z]|$)|^  (yes|NO) ' | sed -E 's/(: (yes|NO)).*/\1/; s/\(".*"\)/(said)/; s/[0-9]+([.,][0-9]+)*/#/g; s/, (Calm|Flee|Fight|Down|Rise|Dead|Duty):/, (how he is):/' | sort $([[ $1 == */jobs-* ]] && echo -u); }

# plays one, and leaves what's wrong with it in $why (blank: nothing)
play() {
    local n=$1 f=$2 head="--headless" pid code end; [ $n = clicks ] && head="--disable-vsync"; why=
    "$GODOT" --path . $head --fixed-fps 60 -- ${flags[$n]} >"$f" 2>&1 & pid=$!; echo $pid >$out/$n.pid; end=$((SECONDS + ${limit[$n]}))
    while kill -0 $pid 2>/dev/null; do if ((SECONDS >= end)); then stop $pid; why="still going after ${limit[$n]} s"; break; fi; sleep .3; done
    wait $pid 2>/dev/null; code=$?; rm -f $out/$n.pid; again=1
    if [ ! "$why" ] && [ $code != 0 ]; then why="exit code $code"; fi
    if grep -q Exception "$f"; then why+="${why:+; }Exception"; fi
    if grep -q TROUBLE: "$f"; then why+="${why:+; }TROUBLE"; fi
    [ "$why" ] && again=   # (another go is for the odd NO, not for a crash)
    local no; no=$(grep -cE ': NO([^A-Za-z]|$)|^  NO   |WRONG' "$f"); [ $no != 0 ] && why+="${why:+; }$no NO or WRONG"
    if [ "${must[$n]}" ]; then grep -qE "${must[$n]}" "$f" || why+="${why:+; }no verdict that all is well"; elif [ ! -s "$f" ]; then why+="${why:+; }it said nothing"; fi
    # (the ones that only say what they saw)
    if [[ ! ${must[$n]} || $n = check ]] && grep -qE '^ *(SCRIPT |USER )?ERROR:' "$f"; then why+="${why:+; }ERROR"; fi
}
one() {
    local n=$1 go=1 from=$SECONDS note= why again f=$out/$1.txt
    while play $n $f; [ "$why" ] && [ $again ] && ((go < ${goes[$n]})); do mv $f $out/$n.go$go.txt; note+=" (go $go: $why)"; ((go++)); done
    marks $f >$out/$n.marks
    if [ "$why" ]; then echo "FAIL  $n: $why$note"; grep -nE ': NO([^A-Za-z]|$)|^  NO   |WRONG|TROUBLE:|Exception|^ *(SCRIPT |USER )?ERROR:' $f | head -8 | cut -c1-240 | sed 's/^/        /'
    elif [ "$note" ]; then echo "RETRY $n: passed on go $go$note"; else echo "ok    $n"; fi >$out/$n.result
    sed "1s/\$/  [$((SECONDS - from)) s]/" $out/$n.result
}

# A copy of the game takes 1.5 to 2.5 GB. A second is only started beside another if there's that much free (and twice that if the first
# has only just begun, and hasn't taken its own yet): with too little, Windows starts to swap, and everything on the PC suffers
last=0
room() { local k; k=$(jobs -rp | wc -l); ((k == 0)) && return; ((k < most)) && (($(awk '/^MemFree/ {print $2}' /proc/meminfo) > (SECONDS - last < 20 ? 4800000 : 2600000))); }
echo "running ${#want[@]} tests"; began=$SECONDS
for n in "${want[@]}"; do [ $n = clicks ] && continue; [ ${goes[$n]} = 1 ] || wait; until room; do sleep .5; done; last=$SECONDS; one $n & [ ${goes[$n]} = 1 ] || wait; done; wait
[[ " ${want[*]} " == *" clicks "* ]] && one clicks

# ---------------------------------------------------------------- how it went
count() { cat $out/*.result | grep -c "^$1"; }
bad=$(count FAIL) retried=$(count RETRY) good=$(count ok); lost=$((${#want[@]} - bad - retried - good)); ((bad += lost))
{
    echo "$(git rev-parse --short HEAD)$([ "$(git status --porcelain -- src shaders data main.tscn project.godot Gtsj.csproj)" ] && echo ' and changes not committed'), $(date '+%Y-%m-%d %H:%M'), $((SECONDS - began)) s"
    for n in "${want[@]}"; do cat $out/$n.result 2>/dev/null || echo "FAIL  $n: never finished"; done
} >$out/summary.txt
if [ "$was" != "$(saved)" ]; then echo "HIS SAVE CHANGED while this ran (by a test, or somebody playing). As it was: build/check/save"; ((bad++)); fi

# Against the baseline. A test that passes, but no longer says yes to something it used to, has stopped trying it: that's a failure too
if [ -d "$base" ] && [ ! $keep ]; then
    echo; echo "against the baseline ($(head -1 "$base/summary.txt" 2>/dev/null)):"; same=1
    for n in "${want[@]}"; do
        [ -f "$base/$n.marks" ] && [ -f $out/$n.marks ] || { echo "  $n: nothing to compare"; same=; continue; }
        grep -q ^FAIL "$base/$n.result" && { echo "  $n: failed in the baseline too"; same=; }
        d=$(diff "$base/$n.marks" $out/$n.marks | sed -n 's/^< */    gone: /p; s/^> */    new:  /p'); [ "$d" ] || continue
        echo "  $n:"; cut -c1-200 <<<"$d"; same=
        if ! grep -q ^FAIL $out/$n.result && grep -qE '^    gone: (.*: yes$|yes )' <<<"$d"; then echo "FAIL  $n: it no longer says all it did in the baseline" | tee $out/$n.result >>$out/summary.txt; ((bad++)); fi
    done; [ $same ] && echo "  the same yes and NO lines"
fi
if [ $keep ]; then
    mkdir -p "$base" || exit 2; for n in "${want[@]}"; do for x in txt marks result; do cp $out/$n.$x "$base/" 2>/dev/null || rm -f "$base/$n.$x"; done; done
    if [ $all ]; then cp $out/summary.txt "$base/"; else echo "again: ${want[*]}, from $(head -1 $out/summary.txt)" >>"$base"/summary.txt; fi
    echo "kept as the baseline, in $base"; ((bad)) && echo "THERE ARE FAILURES IN IT. If one is only now and then, do it again: bash tools/check.sh --baseline NAME"
fi
echo; if ((bad)); then echo "$bad FAILED, $((${#want[@]} - bad)) passed ($retried on another go)"; else echo "all passed, $retried of them on another go"; fi; grep -h -E '^(FAIL|RETRY)' $out/summary.txt
exit $((bad > 0))
