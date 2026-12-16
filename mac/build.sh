#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
case "$(uname -m)" in
  arm64) arch=arm64 ;;
  x86_64) arch=x64 ;;
  *) exit 1 ;;
esac
out="$(mktemp -d)"
app="$out/Dinoside.app"
bin="$app/Contents/MacOS"
res="$app/Contents/Resources"
mkdir -p "$bin" "$res" "$out/Dinoside.iconset"
dotnet publish mac/Dinoside.csproj -c Release -r "osx-$arch" --self-contained true \
  -p:PublishSingleFile=true -p:DebugType=None -o "$out/publish"
cp "$out/publish/Dinoside" "$out/publish/"*.dylib "$bin/"
for notice in "$out/publish/"*.txt; do
  if [[ -f "$notice" ]]; then cp "$notice" "$res/"; fi
done
cp mac/Info.plist "$app/Contents/"
cp "$HOME/.nuget/packages/skiasharp/3.119.1/LICENSE.txt" "$res/SkiaSharp.txt"
for n in 16 32 128 256 512; do
  sips -z "$n" "$n" docs/assets/icon.png --out "$out/Dinoside.iconset/icon_${n}x$n.png" >/dev/null
  sips -z "$((2*n))" "$((2*n))" docs/assets/icon.png --out "$out/Dinoside.iconset/icon_${n}x$n@2x.png" >/dev/null
done
iconutil -c icns "$out/Dinoside.iconset" -o "$res/Dinoside.icns"
for lib in "$bin"/*.dylib "$bin/createdump"; do
  if [[ -f "$lib" ]]; then codesign --force --sign - "$lib"; fi
done
codesign --force --sign - "$app"
codesign --verify --deep --strict "$app"
mkdir -p mac/bin
zip="mac/bin/Dinoside-macOS-$arch.zip"
ditto -c -k --keepParent "$app" "$zip"
# Verify the actual archive, including resource seals and executable permissions.
ditto -x -k "$zip" "$out/unpacked"
bundle="$out/unpacked/Dinoside.app"
codesign --verify --deep --strict "$bundle"
"$bundle/Contents/MacOS/Dinoside" --smoke
codesign --verify --deep --strict "$bundle"
shasum -a 256 "$zip"
