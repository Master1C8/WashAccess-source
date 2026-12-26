#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
source_id=$(python3 - <<'PY'
import re
from pathlib import Path
log=Path("shift-14-before-finale.log").read_text()
print(re.search(r"^\[WA\] installed .*/org\.washaccess\.test/([0-9a-f]{32})$",log,re.M)[1])
PY
)
bash build.sh --test
WASH_WALK=1 WASH_REPLAY_END=1 WASH_REPLAY_PROFILE="$source_id" .WashAccessTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 800 -screen-height 500 -logFile "$PWD/ending.log" >/dev/null
grep -E '^\[scene\]|^\[campaign\]|Exception:|^\[walk\] menu|^Running node|^\[WA\] focus' ending.log | tail -16
python3 verify_shift.py ending.log --ending
