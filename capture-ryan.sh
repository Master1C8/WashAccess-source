#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
if env | grep -q '^WASH_'; then echo 'Clear prior WASH_ settings first.' >&2;exit 1;fi
bash build.sh --movie
export WASH_FRAMES=$(mktemp -d "$PWD/.movie-ryan-XXXXXXXX")
echo "$WASH_FRAMES"
app=.WashMovieTest.app
shasum -a 256 "$app"/Contents/Resources/Data/Managed/{WashAccess,Assembly-CSharp}.dll > "$WASH_FRAMES/build.txt"
WASH_WALK=1 WASH_FIXED_FRAMES=1 WASH_FOUR_KEYS=1 WASH_RYAN_LESSON=1 "$app/Contents/MacOS/DragNWash" \
    -screen-fullscreen 0 -screen-width 800 -screen-height 450 -logFile "$WASH_FRAMES/game.log" >/dev/null
grep -E '^\[lesson\]|^\[four\]|Exception:' "$WASH_FRAMES/game.log" | tail -6
grep -Fq '[four] saved and stopped levelIndex=1' "$WASH_FRAMES/game.log"
grep -Fq '[lesson] end frames=' "$WASH_FRAMES/game.log"
