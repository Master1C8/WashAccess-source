#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
[[ $# == 0 || ( $# == 1 && "$1" == --speak ) ]]
app=WashAccess.app
[[ $(plutil -extract CFBundleIdentifier raw "$app/Contents/Info.plist") == org.washaccess.prototype ]]
codesign --verify --deep --strict "$app"
dotnet build checks/PlayerTalk --nologo --verbosity quiet
prompt=$(dotnet run --project checks/PlayerTalk --no-build)
[[ -n "$prompt" ]]
echo "PASS player conversation hooks and prompt"
if [[ ${1:-} == --speak ]]; then
    helper=checks/PlayerTalk/bin/narrator
    clang -fobjc-arc -framework AppKit checks/PlayerTalk/narrator.m -o "$helper"
    "$helper" "$PWD/$app/Contents/Frameworks/WashVoice.dylib" "$prompt"
fi
