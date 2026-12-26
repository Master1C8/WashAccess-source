#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash build.sh --test
for i in 0 1 5; do
  log="$PWD/sound-$i.log"
  WASH_WALK=1 WASH_SOUND=1 WASH_ITEMS=$i .WashAccessTest.app/Contents/MacOS/DragNWash \
    -screen-fullscreen 0 -screen-width 900 -screen-height 600 -logFile "$log" >/dev/null
  grep -E '^\[sound\]|Exception:' "$log" | tail -10
  grep -Fq '[sound] skin=' "$log"
  grep -Fq '[sound] passed' "$log"
  if grep -q 'Exception:' "$log"; then exit 1; fi
done
WASH_ALL_POSES=1 bash pose.sh
for layer in Head Tail FrontL FrontR BackL BackR Footing; do
  grep -Fq "[wash-layer] $layer " pose.log || { echo "Не прозвучало: $layer"; exit 1; }
done
bash pet.sh
grep -Fq '[layer] Purr ' pet.log
grep -Fq '[layer] Brush ' pet.log
bash walk.sh
for layer in Brush Water; do
  grep -Fq "[layer] $layer " walk.log || { echo "Не прозвучало: $layer"; exit 1; }
done
bash bucket.sh
grep -Fq '[layer] Bucket ' bucket.log
grep -Fq '[layer] Tap ' bucket.log
