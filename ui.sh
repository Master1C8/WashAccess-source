#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
source_id=$(sed -n 's/^\[WA\] installed .*org\.washaccess\.test\/\([0-9a-f]*\)$/\1/p' shift-14-before-finale.log | head -1)
[[ $source_id =~ ^[0-9a-f]{32}$ ]]
bash build.sh --test
WASH_WALK=1 WASH_UI=1 .WashAccessTest.app/Contents/MacOS/DragNWash \
 -screen-fullscreen 0 -screen-width 1000 -screen-height 680 -logFile "$PWD/ui-fresh.log" >/dev/null
grep -Fq '[ui] fresh done' ui-fresh.log
WASH_WALK=1 WASH_UI=1 WASH_REPLAY_END=1 WASH_REPLAY_PROFILE="$source_id" \
 .WashAccessTest.app/Contents/MacOS/DragNWash -screen-fullscreen 0 -screen-width 1000 -screen-height 680 -logFile "$PWD/ui.log" >/dev/null
grep -E '^\[ui\]|Exception:' ui.log | tail -25
python3 - <<'PY'
import re
from pathlib import Path
log=Path('ui.log').read_text()
fresh=Path('ui-fresh.log').read_text()
assert 'Exception:' not in log+fresh and '[ui] failed' not in log
assert len(re.findall(r'^\[list\]',log,re.M))==6
edits=re.findall(r'^\[edit\] (.+) -> (.+)$',log,re.M)
assert len(edits)==11 and all(a!=b for a,b in edits)
for text in ('Яркость экрана','Общая громкость','Принять, кнопка','Выйти, кнопка'):
    assert '[WA] focus Menu_IntroSettings '+text in fresh,text
for text in ('[WA] Удалить сохранение из слота 1?', 'без возможности восстановления',
             'пройдено смен: 15 из 15','Несохранённые изменения будут отменены',
             '[WA] Пауза.', '[ui] saved','[ui] resumed 3','[ui] resumed 4','[WA] Титры, 1 из','[ui] credits'):
    assert text in log,text
assert log.count('LoadSlot1/LoadSlot1 enabled=True label=Слот 1. пройдено смен: 15 из 15')>=2
print('Проверены начальные настройки, отмена удаления, 17 настроек, пауза и титры')
PY
