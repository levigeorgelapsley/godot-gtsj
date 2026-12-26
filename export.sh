#!/bin/bash
# Makes build/Gtsj (or the folder given): the game as an .exe that needs nothing installed. STATUS.md says what it wants
cd "$(dirname "$0")" && source ../godot-tools/env.sh && mkdir -p build && touch build/.gdignore || exit 1; OUT=${1:-build/Gtsj}; mkdir -p "$OUT/data/valley"
rm -rf $OUT/Gtsj.exe $OUT/Gtsj.pck $OUT/data_Gtsj_windows_x86_64
"$GODOT" --path . --headless --export-release Windows $OUT/Gtsj.exe 2>&1 | tee build/export.log
# (Godot says all is well even when it has left the game's own code out)
if grep -q "^ERROR" build/export.log || [ ! -f $OUT/data_Gtsj_windows_x86_64/Gtsj.dll ]; then echo "NOT MADE: see build/export.log"; exit 1; fi
cp -u data/valley/* $OUT/data/valley/ && cp READ-ME.txt SOUND-CREDITS.md $OUT/ && du -sh $OUT
