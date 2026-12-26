#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_POSE=1 .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/pose.log" >/dev/null
grep -E '^\[pose\]|Exception:' pose.log | tail -12
if grep -Eq 'Exception:|surface unavailable' pose.log; then exit 1; fi
for s in 'Поднимает левую переднюю лапу' 'Опускает левую переднюю лапу' 'Наклоняет шею' 'Выпрямляет шею'; do
  grep -Fq "[WA] $s" pose.log || exit 1
done
if [[ ${WASH_ALL_POSES:-0} == 1 ]]; then
  grep -Fq '[pose] finished 8' pose.log
  for s in 'Поднимает левую заднюю лапу' 'Поднимает правую заднюю лапу' 'Поднимает правую переднюю лапу' 'Поднимает хвост' 'Садится' 'Переворачивается'; do
    grep -Fq "[WA] $s" pose.log
  done
fi
