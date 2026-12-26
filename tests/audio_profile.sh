#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p .wash-runs
run=$(mktemp -d "$PWD/.wash-runs/acoustics-XXXXXXXX")
echo "$run"
app=.WashAccessTest.app
shasum -a 256 *.cs *.m build.sh patcher/{Program.cs,Build.csproj} >"$run/sources.sha256"
if [[ $# == 2 && "$1" == --reuse ]]; then
  cmp "$2/sources.sha256" "$run/sources.sha256"
  shasum -a 256 -c "$2/artifact.sha256"
  codesign --verify --deep --strict "$app"
else
  [[ $# == 0 ]]
  bash build.sh --test >"$run/build.log" 2>&1 || { tail -10 "$run/build.log"; exit 1; }
fi
shasum -a 256 -c "$run/sources.sha256" >"$run/input-check"
shasum -a 256 "$app/Contents/Resources/Data/Managed/WashAccess.dll" >"$run/artifact.sha256"
exe="$app/Contents/MacOS/DragNWash"
args=(-screen-fullscreen 0 -screen-width 800 -screen-height 500)
WASH_WALK=1 WASH_SOUND=1 WASH_ITEMS=0 WASH_SAVE_TEST=1 "$exe" "${args[@]}" -logFile "$run/audio.log" >/dev/null
grep -E '^\[(sound|acoustics|motion|settings|watchdog|clock)\]|^\[walk\] stuck|Exception:' "$run/audio.log" |tail -8
grep -Fq '[settings] leaving detail=1 room=1' "$run/audio.log"
source_id=$(python3 -B - "$run/audio.log" <<'PY'
from pathlib import Path
import re,sys
log=Path(sys.argv[1]).read_text()
base=(Path.home()/'Library/Application Support/org.washaccess.test').resolve()
profile=Path(re.findall(r'^\[WA\] installed (.+)$',log,re.M)[0])
assert profile.resolve()==profile and profile.parent==base and re.fullmatch('[0-9a-f]{32}',profile.name)
assert (profile/'washaccess-settings-v1.txt').read_text()=='1 1'
print(profile.name)
PY
)
WASH_SMOKE=1 WASH_SETTINGS_FROM="$source_id" "$exe" "${args[@]}" -logFile "$run/reload.log" >/dev/null
grep -F '[settings] loaded detail=1 room=1' "$run/reload.log"
shasum -a 256 -c "$run/artifact.sha256"
python3 -B tests/verify_acoustics.py "$run/audio.log" "$run/reload.log"
