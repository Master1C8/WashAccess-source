#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
WASH_CAST=1 bash build.sh --test
mkdir -p inventory
for i in {0..14}; do
  log="$PWD/inventory/$i.log"
  WASH_WALK=1 WASH_INVENTORY=1 WASH_ITEMS=$i .WashCastTest.app/Contents/MacOS/DragNWash \
    -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$log" >/dev/null
  grep -Fq "[inventory] index=$i tools=" "$log" || echo "Не проверен индекс $i"
done
python3 - <<'PY'
from pathlib import Path
import re
all_tools=set()
for i in range(15):
    log=Path(f"inventory/{i}.log").read_text()
    m=re.search(rf"^\[inventory\] index={i} tools=(.*)",log,re.M)
    if not m or 'Exception:' in log: raise SystemExit(f"Проверьте inventory/{i}.log")
    all_tools.update(m[1].split(','))
    for line in log.splitlines():
        if line.startswith("[inventory] ") and re.search("LightToggle|FellatioStraps .*active=True|Трава ",line):print(i,line)
print(len(all_tools),sorted(all_tools))
PY
