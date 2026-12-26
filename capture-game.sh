#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --movie
export WASH_FRAMES=$(mktemp -d "$PWD/.movie-XXXXXX")
echo "$WASH_FRAMES"
WASH_WALK=1 .WashMovieTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 960 -screen-height 540 -logFile "$WASH_FRAMES/game.log" >/dev/null
grep -E '^\[movie\]|Exception:|^\[walk\] (washed|rinsed|stuck)' "$WASH_FRAMES/game.log" | tail -12
if [[ ${WASH_LEG:-0} == 1 ]]; then
  grep -Fq '[leg] complete' "$WASH_FRAMES/game.log"
else
  grep -Fq '[walk] rinsed' "$WASH_FRAMES/game.log"
fi
