#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_MOUNT=1 .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/mount.log" >/dev/null
grep -E '^\[mount\]|Exception:|stuck|Dragon state changed|^\[walk\]|^id .*Mount' mount.log | tail -12
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' mount.log; then exit 1; fi
python3 verify_shift.py mount.log --mount
grep -Fq '[WA] Станок в руках. Установите станок у дракона' mount.log
if [[ ${WASH_DENIAL:-0} == 1 ]]; then
  grep -Fq '[WA] Дракон отказался. Снимите станок' mount.log
  grep -Fq '[mount] returned after refusal' mount.log
  grep -Fq '[WA] Станок возвращён на склад' mount.log
fi
