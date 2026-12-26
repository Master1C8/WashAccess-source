#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
export WASH_BUCKET=1
bash build.sh --test
WASH_WALK=1 WASH_SHIFT=1 WASH_ITEMS=0 .WashBucketTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 800 -screen-height 500 -logFile "$PWD/bucket.log" >/dev/null
grep -E '^\[bucket\]|Exception:|^\[walk\] stuck' bucket.log | tail -20
python3 - <<'PY'
import re
from pathlib import Path
log=Path("bucket.log").read_text()
if re.search(r'Exception:|surface unavailable|\[walk\] stuck',log):
    raise SystemExit("Ошибка Unity или остановка движения")
places=set(re.findall(r"^\[bucket\] heard (.+)$",log,re.M))
if len(places)!=5:
    raise SystemExit(f"Найдено мест: {len(places)} из 5")
offset=0
for text in ("[WA] Ведро у головы, со стороны крана. В ведре 50 процентов воды",
             "[WA] Ведро в руках. В ведре 50 процентов воды",
             "[bucket] ready под краном", "[WA] Ведро поставлено под краном",
             "[WA] Ведро наполнено", "[WA] Ведро в руках. В ведре 100 процентов воды",
             "[bucket] ready у головы", "[WA] Ведро поставлено у головы",
             "[WA] Губка намочена. В ведре 90 процентов воды", "[bucket] sponge full"):
    offset=log.find(text,offset)
    if offset<0: raise SystemExit("Не подтверждено: "+text)
    offset+=len(text)
print("Проверено: 5 мест, кран, перенос и смачивание губки")
PY
