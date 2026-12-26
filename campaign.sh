#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_CAMPAIGN=1 .WashAccessTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 800 -screen-height 500 -logFile "$PWD/campaign.log" >/dev/null
grep -E '^\[campaign\]|^\[scene\]|Exception:|^\[walk\] stuck|^\[shift\] game DONE' campaign.log
python3 verify_shift.py campaign.log --campaign
