#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
level=${1:-1}
case "$level" in
  1) count=6; message="Палка снята";;
  4) count=5; message="Повязка наложена";;
  5) count=2; message="Ботинок снят";;
  *) echo "Укажите индекс смены: 1, 4 или 5"; exit 2;;
esac
log="$PWD/items-$level.log"
bash build.sh --test
WASH_WALK=1 WASH_ITEMS="$level" .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$log" >/dev/null
grep -E "^\[item\]|Exception:|Dragon state changed|$message|stuck" "$log" | tail -13
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' "$log"; then exit 1; fi
grep -Fq "[item] finished $count " "$log"
[[ $(grep -Fc "[WA] $message" "$log") == "$count" ]]
if [[ $level != 4 ]]; then
  [[ $(grep -Fc 'в контейнере.' "$log") -eq $count ]]
  grep -Fq 'Руки свободны. Все предметы убраны' "$log"
  grep -Eq '^\[WA\] Снять (палку|ботинок) номер .* (Вверх|Вниз|Вправо|Влево|Точно по центру)' "$log"
fi
if [[ $level == 5 ]]; then
  grep -Fq 'id HasPhoenixFeather value True' "$log"
  grep -Fq '[WA] Перо феникса на месте' "$log"
fi
if [[ $level == 4 ]]; then
  for text in 'Аптечка открыта. В аптечке осталось повязок: 5' \
    'Повязка возвращена. В аптечке осталось повязок: 5' \
    'Повязка в руках. В аптечке осталось повязок: 0' \
    'Повязка наложена. Повязок наложено: 5 из 5. Все повязки наложены'; do
    grep -Fq "[WA] $text" "$log" || { echo "Не подтверждено: $text"; exit 1; }
  done
  grep -Eq '^\[WA\] Наложить повязку номер .* (Вверх|Вниз|Вправо|Влево|Точно по центру)' "$log"
fi
