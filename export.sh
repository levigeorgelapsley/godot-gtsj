#!/bin/bash
# Makes build/Gtsj: the game as an .exe that needs nothing installed. STATUS.md says what it wants
cd "$(dirname "$0")" && source ../godot-tools/env.sh && mkdir -p build/Gtsj/data/valley && touch build/.gdignore || exit 1
rm -rf build/Gtsj/Gtsj.exe build/Gtsj/Gtsj.pck build/Gtsj/data_Gtsj_windows_x86_64
"$GODOT" --path . --headless --export-release Windows build/Gtsj/Gtsj.exe 2>&1 | tee build/export.log
# (Godot says all is well even when it has left the game's own code out)
if grep -q "^ERROR" build/export.log || [ ! -f build/Gtsj/data_Gtsj_windows_x86_64/Gtsj.dll ]; then echo "NOT MADE: see build/export.log"; exit 1; fi
cp -u data/valley/* build/Gtsj/data/valley/ && cp READ-ME.txt build/Gtsj/ && du -sh build/Gtsj
