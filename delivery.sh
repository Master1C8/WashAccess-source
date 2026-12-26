#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
log=delivery.log
if [[ ${1:-} == reverse ]]; then export WASH_INSERT_FIRST=1; log=delivery-reverse.log; fi
bash build.sh --test
WASH_WALK=1 WASH_MOUNT=1 WASH_DELIVERY=1 .WashAccessTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/$log" >/dev/null
grep -E '^\[delivery\] stored|Exception:|stuck|^id .*Mount|Открыто ящиков|Доставка завершена' "$log" | tail -18
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' "$log"; then exit 1; fi
python3 - "$log" <<'PY'
import re,sys
from pathlib import Path
text=Path(sys.argv[1]).read_text()
first=["Ящик с рамой открыт. Открыто ящиков: 1","Ящик со вставкой открыт. Открыто ящиков: 2"]
if "reverse" in sys.argv[1]:
    first=["Ящик со вставкой открыт. Открыто ящиков: 1","Лом возвращён. Открыто ящиков: 1",
           "Взять: Лом.","Лом в руках. Открыто ящиков: 1","Ящик с рамой открыт. Открыто ящиков: 2"]
if not re.search(r'^\[WA\] Вскрыть ящик .* (Влево|Вправо|Вверх|Вниз|Точно по центру)',text,re.M):
    raise SystemExit("Нет поправки маяка R + O")
offset=0
for event in [*first,"Лом возвращён. Открыто ящиков: 2","Вставка в руках","id BuiltMount value True",
              "Станок собран","id HasMountFrame value True","id PlacedMount value True",
              "Станок на складе. Доставка завершена","[delivery] stored"]:
    offset=text.find(event,offset)
    if offset<0: raise SystemExit("Не подтверждено: "+event)
    offset+=len(event)
PY
