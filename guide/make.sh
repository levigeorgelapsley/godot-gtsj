#!/bin/sh
# guide.html to PLAY-GUIDE.pdf, with the Edge that's in Windows. Run from anywhere
cd "$(dirname "$0")" && D="$(cygpath -m "$PWD")"
"/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless --disable-gpu --user-data-dir="$(cygpath -m "${TMPDIR:-/tmp}")/gtsj-edge" --no-pdf-header-footer --print-to-pdf="$D/../PLAY-GUIDE.pdf" "file:///$D/guide.html"
