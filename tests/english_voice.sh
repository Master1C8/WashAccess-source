#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
log="${1:?Pass the English capture log}"
mkdir -p obj
dir=$(mktemp -d "$PWD/obj/speech-XXXXXXXX")
python3 -B - "$log" "$dir/controls.txt" <<'PY'
from pathlib import Path
import re,sys
line,=re.findall(r'^\[take\] \d+ spoken 0 \d+ \d+ (F2 describes .+)$',Path(sys.argv[1]).read_text(),re.M)
for key in ('F3','F4','W, A, S, D','arrow keys','I, J, K, L','Left Control or C','O reports','Enter to yip','Shift T','Escape','Z repeats'):
    if key not in line:raise SystemExit('Missing '+key)
Path(sys.argv[2]).write_text(line)
PY
clang -fobjc-arc -framework AVFoundation -framework Foundation checks/EnglishVoice.m -o "$dir/check"
"$dir/check" "$dir/controls.txt"
