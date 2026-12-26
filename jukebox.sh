#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_JUKE=1 .WashAccessTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/jukebox.log" >/dev/null
grep -E '^\[music\]|^\[walk\]|Музыка |автомат|Exception:' jukebox.log | tail -14
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' jukebox.log; then exit 1; fi
for text in '[WA] Музыка выключена' '[WA] Музыка включена' '[WA] Вода попала в автомат' '[music] sprayed'; do
    grep -Fq "$text" jukebox.log || { echo "Не подтверждено: $text"; exit 1; }
done
