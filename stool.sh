#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
WASH_WALK=1 WASH_STOOL=1 .WashAccessTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$PWD/stool.log" >/dev/null
grep -E '^\[stool\] (feet|picked|landed)|Exception:|^\[walk\]|^\[WA\] .*табурет' stool.log | tail -12
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' stool.log; then exit 1; fi
for text in '[stool] picked' 'Табурет в руках' 'Поставить табурет перед мордой. В прицеле' 'Табурет поставлен перед мордой' 'Вы на табурете' 'Опора — табурет' 'Вы сошли с табурета' '[stool] landed'; do
    grep -Fq "$text" stool.log || { echo "Не подтверждено: $text"; exit 1; }
done
