#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
index=${1:-0}
case "$index" in
  0) log=shift.log;;
  [1-6]|8|1[0-4]) log="shift-$index.log";;
  7) exec bash mount.sh;;
  9) exec bash picnic.sh;;
  *) echo "Укажите индекс смены от 0 до 14"; exit 2;;
esac
bash build.sh --test
WASH_WALK=1 WASH_SHIFT=1 WASH_ITEMS="$index" .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 800 -screen-height 500 -logFile "$PWD/$log" >/dev/null
grep -E '^\[(shift|walk|item)\]|Dragon state changed|Exception:' "$log" | grep -v 'shift] dirt' | tail -12
python3 verify_shift.py "$log" --index "$index"
