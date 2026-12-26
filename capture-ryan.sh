#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
if env | grep -q '^WASH_'; then echo 'Clear prior WASH_ settings first.' >&2;exit 1;fi
case ${1:---english} in
  --english) app=.WashEnglishMovie.app; mode=--english-movie ;;
  --legacy) app=.WashMovieTest.app; mode=--movie ;;
  *) echo 'Expected --english or --legacy' >&2; exit 2 ;;
esac
bash build.sh "$mode"
[[ ! -e "$app/steam_appid.txt" && ! -L "$app/steam_appid.txt" ]]
export WASH_FRAMES=$(mktemp -d "$PWD/.movie-ryan-XXXXXXXX")
echo "$WASH_FRAMES"
shasum -a 256 "$app"/Contents/Resources/Data/Managed/{WashAccess,Assembly-CSharp,YarnSpinner.Unity}.dll "$app"/Contents/Frameworks/WashVoice.dylib > "$WASH_FRAMES/build.txt"
WASH_WALK=1 WASH_FIXED_FRAMES=1 WASH_FOUR_KEYS=1 WASH_RYAN_LESSON=1 "$app/Contents/MacOS/DragNWash" \
    -screen-fullscreen 0 -screen-width 800 -screen-height 450 -logFile "$WASH_FRAMES/game.log" >/dev/null
# The game writes this file after launch. Keep it with the capture so the
# generated bundle can be signed again without changing the owner's game.
if [[ -f "$app/steam_appid.txt" && ! -L "$app/steam_appid.txt" && ! -e "$WASH_FRAMES/steam_appid.txt" ]]; then
    mv "$app/steam_appid.txt" "$WASH_FRAMES/"
fi
grep -E '^\[lesson\]|^\[four\]|Exception:' "$WASH_FRAMES/game.log" | tail -6
grep -Fq '[four] saved and stopped levelIndex=1' "$WASH_FRAMES/game.log"
grep -Fq '[lesson] end frames=' "$WASH_FRAMES/game.log"
