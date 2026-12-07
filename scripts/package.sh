#!/usr/bin/env bash
# Builds release archives into dist/.
#   scripts/package.sh [version] [rid...]
# Without RIDs it builds what this host can package: osx-arm64 and osx-x64 on macOS
# (the .app needs codesign and ditto), win-x64, win-arm64, linux-x64 and linux-arm64 elsewhere.
set -euo pipefail
cd "$(dirname "$0")/.."

version="${1:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/SyxPrompt/SyxPrompt.csproj)}"
shift || true
if [ $# -gt 0 ]; then rids=("$@")
elif [ "$(uname)" = Darwin ]; then rids=(osx-arm64 osx-x64)
else rids=(win-x64 win-arm64 linux-x64 linux-arm64)
fi

dist="$PWD/dist"
mkdir -p "$dist"
for rid in "${rids[@]}"; do
  stage="$dist/stage/$rid"
  rm -rf "$stage"
  name="SyxPrompt-$version-$rid"
  publish() { dotnet publish src/SyxPrompt -c Release -r "$rid" -p:Version="$version" --nologo -v quiet "$@"; }
  case "$rid" in
    osx-*)
      # A plain folder inside the bundle: nothing is extracted to a temp dir at startup.
      app="$stage/SyxPrompt.app/Contents"
      publish -p:PublishSingleFile=false -o "$app/MacOS"
      mkdir -p "$app/Resources"
      cp assets/SyxPrompt.icns "$app/Resources/"
      sed "s/@VERSION@/$version/g" packaging/macos/Info.plist > "$app/Info.plist"
      codesign --force --deep --sign - "$stage/SyxPrompt.app" # ad-hoc: Apple Silicon refuses unsigned code
      ditto -c -k --keepParent "$stage/SyxPrompt.app" "$dist/$name.zip"
      ;;
    win-*)
      publish -o "$stage"
      cp LICENSE "$stage/LICENSE.txt"
      (cd "$stage" && rm -f "$dist/$name.zip" && zip -q -9 "$dist/$name.zip" SyxPrompt.exe LICENSE.txt)
      ;;
    linux-*)
      publish -o "$stage/SyxPrompt"
      cp LICENSE "$stage/SyxPrompt/"
      cp assets/icon.png "$stage/SyxPrompt/syxprompt.png"
      cp packaging/linux/syxprompt.desktop "$stage/SyxPrompt/"
      tar -czf "$dist/$name.tar.gz" -C "$stage" SyxPrompt
      ;;
    *) echo "unsupported RID: $rid" >&2; exit 1 ;;
  esac
  echo "dist/$(cd "$dist" && ls "$name".*)"
done
rm -rf "$dist/stage"
