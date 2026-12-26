#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p .voice-check
python3 - <<'PY'
import pathlib,json
root=pathlib.Path('/Volumes/KINGSTONMAC/old projects/Dragons/localization')
locales=[json.loads(p.read_text())for p in root.glob('*/translation.json')]
assert len(locales)==30
pathlib.Path('.voice-check/lines.json').write_text(json.dumps({d['locale']:d['lines']['yarn:line:c48f59a9'] for d in locales}))
PY
libdir="$PWD/.WashAccessTest.app/Contents/Frameworks"
clang -fobjc-arc -Wno-deprecated-declarations -framework AppKit -framework AVFoundation \
  -I.sherpa1/sherpa_onnx/include -I.voices/fil -L"$libdir" -lsherpa-onnx-c-api -lonnxruntime.1.24.4 \
  -lespeak-ng.1 -Wl,-rpath,"$libdir" voice-check.m Offline.m -o .voice-check/check
.voice-check/check "$PWD/.WashAccessTest.app/Contents/Resources/WashVoices" > .voice-check/results.txt
