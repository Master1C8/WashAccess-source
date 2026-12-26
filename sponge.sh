#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_SPONGE=1 .WashAccessTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/sponge.log" >/dev/null
grep -E '^\[sponge\]|^\[WA\] (Губка|В губке)|Контакт с драконом|Exception:|stuck' sponge.log | tail -18
python3 - <<'PY'
import re
from pathlib import Path
log=Path("sponge.log").read_text()
if re.search(r"Exception:|surface unavailable|\[walk\] stuck",log):
    raise SystemExit("Ошибка Unity или остановка движения")
offset=0
for message in ("[WA] Губка сухая", "[WA] Губка намочена. В ведре 40 процентов",
                "Можно дотянуться", "Контакт с драконом", "[WA] В губке мало воды", "[WA] Губка высохла",
                "[WA] Губка намочена. В ведре 30 процентов", "[sponge] refilled"):
    offset=log.find(message,offset)
    if offset<0: raise SystemExit("Не подтверждено: "+message)
    offset+=len(message)
if not re.search(r"^\[WA\] .*Контакт с драконом",log,re.M) or "[sponge] progress" not in log:
    raise SystemExit("Не подтверждены ответ Q или сигнал роста чистоты")
print("Проверено: контакт, очистка, расход воды и повторное смачивание")
PY
