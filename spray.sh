#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_SPRAY=1 .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/spray.log" >/dev/null
grep -E '^\[(spray|reaction|walk)\]|Exception:' spray.log | tail -10
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' spray.log; then exit 1; fi
grep -Fq '[WA] Вода попала в морду' spray.log
[[ $(grep -Fc '[WA] Дракон отряхивается' spray.log) -ge 2 ]]
