#!/bin/bash
# Makes build/Gtsj (or the folder given): the game as an .exe that needs nothing installed. STATUS.md says what it wants
cd "$(dirname "$0")" && source ../godot-tools/env.sh && mkdir -p build && touch build/.gdignore || exit 1; OUT=${1:-build/Gtsj}; mkdir -p "$OUT/data/valley"
# (a build with a number that is out already would tell everybody who has it to go and get it again, for ever)
MINE=$(sed -n 's/^config\/version="\(.*\)"\r*$/\1/p' project.godot); git fetch -q --tags 2>/dev/null; if [ -z "$MINE" ] || git tag | grep -qx "v$MINE"; then echo "NOT MADE: v$MINE is out already, or there's no number. Put up config/version in project.godot"; exit 1; fi
rm -rf $OUT/Gtsj.exe $OUT/Gtsj.pck $OUT/data_Gtsj_windows_x86_64
"$GODOT" --path . --headless --export-release Windows $OUT/Gtsj.exe 2>&1 | tee build/export.log
# (pictures left out of it only show as errors when it's played)
for p in textures/*.png textures/*.jpg; do grep -q "Storing File: .*imported/$(basename $p)-" build/export.log || { echo "NOT MADE: $p was left out (exclude_filter in export_presets.cfg)"; exit 1; }; done
# (Godot says all is well even when it has left the game's own code out)
if grep -q "^ERROR" build/export.log || [ ! -f $OUT/data_Gtsj_windows_x86_64/Gtsj.dll ]; then echo "NOT MADE: see build/export.log"; exit 1; fi
cp -u data/valley/* $OUT/data/valley/ && cp READ-ME.txt SOUND-CREDITS.md $OUT/ && du -sh $OUT
