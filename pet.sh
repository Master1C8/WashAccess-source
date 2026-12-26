#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_POSE=1 WASH_PET=1 .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/pet.log" >/dev/null
grep -E '^\[(pet|pose)\]|голов|поглаживание|Exception:' pet.log | tail -16
if grep -Eq 'Exception:|surface unavailable' pet.log; then exit 1; fi
for s in 'Наклоняет шею' 'Голова. Погладить' 'Голова в пределах досягаемости' '[WA] Контакт с головой' '[pet] HeadRubHearts started' '[WA] Дракону нравится поглаживание' '[WA] Контакт с головой потерян'; do
  grep -Fq "$s" pet.log || { echo "Пропущено: $s"; exit 1; }
done
