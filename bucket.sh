#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
export WASH_BUCKET=1
log="${1:-$PWD/bucket.log}"
if [[ -e "$log" && $# -gt 0 ]]; then echo "Log already exists" >&2; exit 1; fi
bash build.sh --test
WASH_WALK=1 WASH_SHIFT=1 WASH_ITEMS=0 .WashBucketTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 800 -screen-height 500 -logFile "$log" >/dev/null
grep -E '^\[bucket\]|Exception:|^\[walk\] stuck' "$log" | tail -20
python3 -B tests/verify_bucket.py "$log"
