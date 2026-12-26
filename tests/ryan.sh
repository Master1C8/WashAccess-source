#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
if env | grep -q '^WASH_'; then
    echo 'Run without pre-existing WASH_ diagnostic settings.' >&2
    exit 1
fi
mkdir -p .wash-runs
r=$(mktemp -d "$PWD/.wash-runs/ryan-XXXXXXXX")
echo "$r"
bash build.sh --test
app=.WashAccessTest.app
shasum -a 256 "$app"/Contents/Resources/Data/Managed/{WashAccess,Assembly-CSharp}.dll > "$r/build.txt"
WASH_WALK=1 WASH_FIXED_FRAMES=1 WASH_FOUR_KEYS=1 "$app/Contents/MacOS/DragNWash" \
  -screen-fullscreen 0 -screen-width 640 -screen-height 400 -logFile "$r/game.log" >/dev/null
python3 -B tests/verify_ryan.py "$r/game.log"
