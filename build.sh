#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
src="$HOME/Documents/DragNWash.app"
app="$PWD/WashAccess.app"
if [[ ${1:-} == --test ]]; then app="$PWD/.WashAccessTest.app"; fi
if [[ ${1:-} == --test && ${WASH_CAST:-} == 1 ]]; then app="$PWD/.WashCastTest.app"; fi
if [[ ${1:-} == --test && ${WASH_BUCKET:-} == 1 ]]; then app="$PWD/.WashBucketTest.app"; fi
if [[ ${1:-} == --demo ]]; then app="$PWD/WashDemo.app"; fi
if [[ ${1:-} == --movie ]]; then app="$PWD/.WashMovieTest.app"; fi
english=0
case ${1:-} in
  --english) english=1;app="$PWD/WashAccess English.app";;
  --guided-movie) english=1;app="$PWD/.WashGuidedMovie.app";;
  --english-movie) english=1;app="$PWD/.WashEnglishMovie.app";;
esac
data=Contents/Resources/Data
lib="$src/$data/Managed"
dst="$app/$data/Managed"
if [[ ! -d "$app" ]]; then cp -cR "$src" "$app"; fi
[[ ! -L "$app" && ! "$src" -ef "$app" && ! "$dst" -ef "$lib" ]]
id=org.washaccess.prototype
if [[ ${1:-} == --test ]]; then id=org.washaccess.test; fi
if [[ ${1:-} == --demo ]]; then id=org.washaccess.demo; fi
if [[ ${1:-} == --movie ]]; then id=org.washaccess.movie; fi
if ((english)); then
  id=org.washaccess.english
  if [[ $1 == --guided-movie ]]; then id=org.washaccess.english.guided; fi
  if [[ $1 == --english-movie ]]; then id=org.washaccess.english.movie; fi
  backup="$src/Contents/Resources/VNRevival/dragons-vnrevival/original-backup"
  [[ "$(shasum -a 256 "$backup/Managed/Assembly-CSharp.dll" | cut -d' ' -f1)" == 8d626ba9a9c7829dd84a652a233fdfd22edbdc9ca824673193d9a15e82815377 ]]
  mkdir -p obj/english
  cp -cR "$lib/." obj/english/
  lib="$PWD/obj/english"
  cp -c "$backup/Managed/"{Assembly-CSharp,YarnSpinner.Unity}.dll "$lib/"
  cp -c "$backup"/level{0..7} "$backup"/sharedassets{0..2}.assets "$app/$data/"
fi
plutil -replace CFBundleIdentifier -string "$id" "$app/Contents/Info.plist"
plutil -replace CFBundleName -string WashAccess "$app/Contents/Info.plist"
if [[ ${1:-} == --demo ]]; then plutil -replace CFBundleName -string WashDemo "$app/Contents/Info.plist"; fi
v="$app/Contents/Resources/WashVoices"
libdir="$app/Contents/Frameworks"
if ((english)); then
  plutil -replace CFBundleName -string "WashAccess English" "$app/Contents/Info.plist"
  clang -dynamiclib -fobjc-arc -framework AVFoundation -framework Foundation EnglishVoice.m -o "$libdir/WashVoice.dylib"
else
mkdir -p "$v/fil"
for name in denis dmitri ruslan; do
  folder="vits-piper-ru_RU-$name-medium"
  if [[ ! -d "$v/$folder" ]]; then cp -cR ".voices/$folder" "$v"; fi
done
if [[ ! -d "$v/espeak-ng-data" ]]; then cp -cR .espeak/espeakng_loader/espeak-ng-data "$v"; fi
cp -c .voices/fil/{model_quantized.onnx,vocab.json} "$v/fil/"
cp -c .sherpa1/sherpa_onnx/lib/{libsherpa-onnx-c-api.dylib,libonnxruntime.1.24.4.dylib} .espeak/espeakng_loader/libespeak-ng.1.dylib "$libdir/"
clang -dynamiclib -fobjc-arc -Wno-deprecated-declarations -framework AppKit -framework AVFoundation \
  -I.sherpa1/sherpa_onnx/include -I.voices/fil -L"$libdir" -lsherpa-onnx-c-api -lonnxruntime.1.24.4 \
  -lespeak-ng.1 -Wl,-rpath,@loader_path Voice.m Offline.m -o "$libdir/WashVoice.dylib"
fi
sdk=$(dotnet --list-sdks | tail -1 | awk -F'[][]' '{print $2}')
refs=()
refs+=("-r:$lib/com.naelstrof-raliv.fluid-rendering-for-games.dll")
refs+=("-r:$lib/com.gator-dragon-games.physics-audio.dll")
if [[ ${1:-} == --test ]]; then refs+=("-define:TEST_BUILD"); fi
if ((english)); then refs+=("-define:ENGLISH_BUILD"); fi
if [[ ${1:-} == --movie || ${1:-} == --guided-movie || ${1:-} == --english-movie ]]; then
  refs+=("-define:TEST_BUILD,MOVIE_BUILD" "-r:$lib/UnityEngine.ScreenCaptureModule.dll" "-r:$lib/UnityEngine.ImageConversionModule.dll")
fi
if [[ ${1:-} == --demo ]]; then
  refs+=("-define:TEST_BUILD,DEMO_BUILD" "-r:$lib/UnityEngine.IMGUIModule.dll" "-r:$lib/UnityEngine.ScreenCaptureModule.dll" "-r:$lib/UnityEngine.ImageConversionModule.dll")
fi
for name in mscorlib netstandard System System.Core UnityEngine.{CoreModule,AnimationModule,AudioModule,UI,UIModule,PhysicsModule,InputLegacyModule,TextRenderingModule,AnimationModule} Unity.InputSystem Unity.TextMeshPro Assembly-CSharp YarnSpinner{,.Unity}; do
  refs+=("-r:$lib/$name.dll")
done
dotnet "$sdk/$(dotnet --version)/Roslyn/bincore/csc.dll" -nologo -target:library -nostdlib -optimize+ "${refs[@]}" -out:"$dst/WashAccess.dll" *.cs
dotnet run --project patcher -- "$lib" "$dst"
codesign --force --deep --sign - "$app"
if [[ "$app" == "$PWD/WashAccess.app" ]]; then
  bash checks/PlayerTalk/check.sh
elif [[ "$app" == "$PWD/WashAccess English.app" ]]; then
  codesign --verify --deep --strict "$app"
  dotnet run --project checks/PlayerTalk -- --english >/dev/null
else
  codesign --verify --deep "$app"
fi
