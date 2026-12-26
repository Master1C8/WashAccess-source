#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_MANUAL=1 .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/manual.log" >/dev/null
grep -E '^\[manual\]|Exception:|Мастурбация|Контакт установлен|Dragon state changed' manual.log | tail -16
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' manual.log; then exit 1; fi
for s in '[manual] level=1 available=True' '[WA] Мастурбация.' '[WA] Контакт установлен' 'Мастурбация. Подготовка' 'Мастурбация. Прогресс' '[WA] Мастурбация завершена' '[manual] sequence finished'; do
  grep -Fq "$s" manual.log || { echo "Пропущено: $s"; exit 1; }
done
awk '/^\[WA\] Мастурбация завершена/{done=1} done && /^\[voice\] .*role=2$/{heard=1} END{exit !heard}' manual.log
