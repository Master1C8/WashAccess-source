#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_PICNIC=1 .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/picnic.log" >/dev/null
grep -E '^\[(picnic|reaction|walk)\]|Exception:|^id .*Picnic' picnic.log | tail -19
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' picnic.log; then exit 1; fi
python3 verify_shift.py picnic.log --picnic
grep -Fq '[WA] Корзинка установлена. В корзинке:' picnic.log
grep -Fq '[WA] Свободные руки. В корзинке:' picnic.log
grep -Eq '^\[WA\] Взять: (Мясо|Виноград|Арбуз|Яйцо)\. (Вверх|Вниз|Влево|Вправо|Точно по центру)' picnic.log
for food in Мясо Виноград Арбуз Яйцо; do
    grep -Fq "[WA] $food в руках." picnic.log || exit 1
done
