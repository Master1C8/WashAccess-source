#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p .wash-runs
run=$(mktemp -d "$PWD/.wash-runs/campaign-XXXXXXXX")
echo "$run"
log="$run/campaign.log"
app=.WashAccessTest.app
git rev-parse HEAD >"$run/revision"
git status --porcelain >"$run/worktree"
shasum -a 256 *.cs *.m build.sh campaign.sh verify_shift.py patcher/{Program.cs,Build.csproj} >"$run/sources.sha256"
bash build.sh --test >"$run/build.log" 2>&1
shasum -a 256 -c "$run/sources.sha256" >"$run/input-check"
shasum -a 256 "$app/Contents/Resources/Data/Managed/"{Assembly-CSharp,WashAccess}.dll "$app/Contents/Frameworks/WashVoice.dylib" >"$run/artifacts.sha256"
WASH_WALK=1 WASH_CAMPAIGN=1 "$app/Contents/MacOS/DragNWash" \
  -screen-fullscreen 0 -screen-width 800 -screen-height 500 -logFile "$log" >/dev/null
shasum -a 256 -c "$run/sources.sha256" >>"$run/input-check"
shasum -a 256 -c "$run/artifacts.sha256" >>"$run/input-check"
grep -E '^\[campaign\]|^\[scene\]|Exception:|^\[walk\] stuck|^\[shift\] game DONE' "$log" || true
python3 -B verify_shift.py "$log" --campaign 2>&1 | tee "$run/verification.txt"
