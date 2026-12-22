#!/usr/bin/env bash
# Builds XEraBox for one system and packs it into dist/.
#   scripts/publish.sh <rid> [version]
# rid: win-x64 win-arm64 linux-x64 linux-arm64 osx-x64 osx-arm64
# It works from any system: .NET builds for the others too. (The Windows installer needs Inno Setup on Windows.)
set -euo pipefail
rid="${1:?runtime id, e.g. osx-arm64}"
version="${2:-1.0.0}"
root="$(cd "$(dirname "$0")/.." && pwd)"
out="$root/dist/build/$rid"
rm -rf "$out"; mkdir -p "$root/dist"

dotnet publish "$root/src/XemuManager.Avalonia" -c Release -r "$rid" --self-contained -p:Version="$version" -o "$out"

case "$rid" in
  win-*)
    (cd "$out" && zip -qr "$root/dist/XEraBox-$version-$rid.zip" .) ;;
  linux-*)
    chmod +x "$out/XEraBox"
    tar -czf "$root/dist/XEraBox-$version-$rid.tar.gz" -C "$out" . ;;
  osx-*)
    app="$root/dist/build/XEraBox-$rid/XEraBox.app"
    rm -rf "$(dirname "$app")"; mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
    cp -R "$out/." "$app/Contents/MacOS/"
    chmod +x "$app/Contents/MacOS/XEraBox"
    cat > "$app/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleName</key><string>XEraBox</string>
  <key>CFBundleDisplayName</key><string>XEraBox</string>
  <key>CFBundleIdentifier</key><string>io.github.xerabox</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundleExecutable</key><string>XEraBox</string>
  <key>CFBundleIconFile</key><string>appicon</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>LSMinimumSystemVersion</key><string>11.0</string>
  <key>NSHighResolutionCapable</key><true/>
</dict></plist>
PLIST
    [ -f "$root/src/XemuManager.Avalonia/Assets/appicon.icns" ] && cp "$root/src/XemuManager.Avalonia/Assets/appicon.icns" "$app/Contents/Resources/appicon.icns" || true
    (cd "$(dirname "$app")" && zip -qry "$root/dist/XEraBox-$version-macos-${rid#osx-}.zip" XEraBox.app) ;;
  *) echo "unknown runtime id $rid"; exit 1 ;;
esac
echo "done: $(ls "$root"/dist/XEraBox-"$version"-* | tr '\n' ' ')"
