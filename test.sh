#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
run(){
  ".WashAccessTest.app/Contents/MacOS/DragNWash" -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/$1.log" >/dev/null
  if grep -E 'at WashAccess\.|surface unavailable|speech failed' "$1.log"; then exit 1; fi
}
WASH_SMOKE=1 run voice
grep -q 'voice=True' voice.log
WASH_PROBE=1 run route
grep -q 'focus Menu_Main' route.log
grep -q 'mesh ' route.log
grep -q 'Ответ 1 из' route.log
grep -q 'dirty=[1-9]' route.log
grep -q 'progress=True' route.log
grep -q 'contact phase=0 state=2' route.log
grep -q 'contact phase=[1-4] state=3' route.log
grep -q 'contact phase=[5-7] state=1' route.log
echo "OK"
