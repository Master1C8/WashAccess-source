#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
WASH_CAST=1 bash build.sh --test
WASH_WALK=1 WASH_SPINNER=1 .WashCastTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/spinner.log" >/dev/null
grep -E '^\[spinner\]|^\[walk\]|Спиннер|спиннер|Exception:' spinner.log | tail -12
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' spinner.log; then exit 1; fi
grep -Fq '[WA] Дракон смотрит на спиннер' spinner.log
grep -Fq '[WA] Спиннер возвращён' spinner.log
