#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --demo
WASH_DEMO_CHECK=1 WashDemo.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 1000 -screen-height 600 -logFile "$PWD/demo.log" >/dev/null
grep -E '^\[demo\]|Exception:|^\[walk\] (washed|rinsed|stuck)' demo.log | tail -18
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' demo.log; then exit 1; fi
for i in {0..7}; do grep -Fq "[demo] frame $i " demo.log; done
grep -Fq '[walk] rinsed' demo.log
