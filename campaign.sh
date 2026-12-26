#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p .wash-runs
run=$(mktemp -d "$PWD/.wash-runs/campaign-XXXXXXXX")
echo "$run"
log="$run/campaign.log"
verify=(--campaign)
unset WASH_REPLAY_PROFILE WASH_REPLAY_END WASH_RESUME_VISIT WASH_ONE_VISIT
if [[ $# -gt 0 ]]; then
  [[ "$1" == --resume && ( $# == 2 || ( $# == 3 && "$3" == --one-visit ) ) ]]
  source_profile=$(python3 -B tests/continuation.py "$2" "$run")
  export WASH_REPLAY_PROFILE="${source_profile% *}"
  export WASH_RESUME_VISIT="${source_profile##* }"
  verify+=(--resume)
  if [[ $# == 3 ]]; then
    [[ "$WASH_RESUME_VISIT" -lt 14 ]]
    export WASH_ONE_VISIT=1
    verify+=(--one-visit)
  fi
fi
app=.WashAccessTest.app
git rev-parse HEAD >"$run/revision"
git status --porcelain >"$run/worktree"
shasum -a 256 *.cs *.m build.sh campaign.sh verify_shift.py tests/continuation.py patcher/{Program.cs,Build.csproj} >"$run/sources.sha256"
bash build.sh --test >"$run/build.log" 2>&1
shasum -a 256 -c "$run/sources.sha256" >"$run/input-check"
shasum -a 256 "$app/Contents/Resources/Data/Managed/"{Assembly-CSharp,WashAccess}.dll "$app/Contents/Frameworks/WashVoice.dylib" >"$run/artifacts.sha256"
WASH_WALK=1 WASH_CAMPAIGN=1 "$app/Contents/MacOS/DragNWash" \
  -screen-fullscreen 0 -screen-width 800 -screen-height 500 -logFile "$log" >/dev/null
shasum -a 256 -c "$run/sources.sha256" >>"$run/input-check"
shasum -a 256 -c "$run/artifacts.sha256" >>"$run/input-check"
grep -E '^\[campaign\]|^\[scene\]|Exception:|^\[walk\] stuck|^\[shift\] game DONE' "$log" || true
if [[ -f "$run/source.sha256" ]]; then shasum -a 256 -c "$run/source.sha256" >>"$run/input-check"; fi
python3 -B verify_shift.py "$log" "${verify[@]}" 2>&1 | tee "$run/verification.txt"
