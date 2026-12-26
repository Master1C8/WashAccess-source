#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
export WASH_CAST=1
bash build.sh --test
WASH_PROBE=1 .WashCastTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/cast.log" >/dev/null
grep -E '^\[voice\]|^\[cast\]|Exception:|speech failed' cast.log
if grep -Eq 'Exception:|speech failed|No voice for' cast.log; then exit 1; fi
grep -Fq '[cast] dialogue closed' cast.log
for r in 1 2 3; do
  grep -Fq "[cast] role=$r busy=True" cast.log
  grep -Fq "[cast] role=$r busy=False" cast.log
done
