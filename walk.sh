#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/walk.log" >/dev/null
grep -E '^\[walk\]|Dragon state changed|^\[WA\] focus' walk.log | tail -9
if grep -E '^.*Exception:|surface unavailable|speech failed|^\[walk\] stuck' walk.log; then exit 1; fi
for milestone in 'focus Menu_Main' 'Ответ 1 из' 'WalkingToWash -> WaitingOnBeingWashed' 'Губка намочена' '[walk] washed' '[WA] По расчёту струя попадёт в дракона' '[WA] Струя попадает в дракона' '[rinse] foam' '[walk] rinsed'; do
  grep -Fq "$milestone" walk.log || { echo "Не пройдено: $milestone"; exit 1; }
done
python3 - <<'PY'
import re
from pathlib import Path
log=Path("walk.log").read_text()
preview=log.index("[WA] По расчёту струя попадёт в дракона")
impact=log.index("[WA] Струя попадает в дракона")
done=log.index("[walk] rinsed")
if not preview<impact<done:
    raise SystemExit("Нарушен порядок прогноза и попадания")
changes=re.findall(r"^\[rinse\] foam ([\d.]+) -> ([\d.]+)",log[preview:done],re.M)
if not any(float(a)>float(b) for a,b in changes):
    raise SystemExit("Нет сигнала при уменьшении пены")
print("Проверено: прогноз Q, попадание Q и уменьшение пены")
PY
