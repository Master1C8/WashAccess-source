#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_CLIMB=1 .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/climb.log" >/dev/null
grep -E '^\[climb\]|Exception:|stuck' climb.log | tail -25
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' climb.log; then exit 1; fi
for message in '[WA] Вы на драконе' '[WA] На драконе. Впереди' '[climb] reached back' '[climb] returned to tail' '[WA] Край' '[WA] Вы сошли с дракона' '[climb] landed'; do
  grep -Fq "$message" climb.log || { echo "Не пройдено: $message"; exit 1; }
done
