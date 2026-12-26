#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
level=${1:-0}
[[ $level == 0 || $level == 7 ]]
log="$PWD/phone-$level.log"
WASH_WALK=1 WASH_PHONE=1 WASH_ITEMS=$level .WashAccessTest.app/Contents/MacOS/DragNWash \
  -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$log" >/dev/null
grep -E '^\[phone\] (expected|finished)|Exception:|^\[walk\]|Running node|телефон|Телефон' "$log" | tail -15
if grep -Eq 'Exception:|surface unavailable|^\[walk\] stuck' "$log"; then exit 1; fi
for text in 'Телефон не звонит' 'Звонит телефон у окна' 'Телефон. Ответить. В прицеле' '[voice] line=' '[phone] finished'; do
    grep -Fq "$text" "$log" || { echo "Не подтверждено: $text"; exit 1; }
done
node=Ryan_1_PhoneTutorial
if [[ $level == 7 ]]; then node=Conrad_3_PhoneTutorial; fi
grep -Fq "Running node $node" "$log"
