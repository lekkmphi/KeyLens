#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"

app="$PWD/KeyLens.app"
if [[ -e "$app" ]] && [[ "$(plutil -extract CFBundleIdentifier raw "$app/Contents/Info.plist" 2>/dev/null || true)" != "local.keylens.KeyLens" ]]; then
    echo "The output path already contains an unrelated item. Move it before building." >&2
    exit 1
fi

swift build -c release --product KeyLens --disable-automatic-resolution
bin_dir="$(swift build -c release --show-bin-path)"
swift Scripts/MakeIcon.swift .build/AppIcon.iconset
iconutil -c icns .build/AppIcon.iconset -o .build/AppIcon.icns
plutil -lint Resources/Info.plist
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
install -m 755 "$bin_dir/KeyLens" "$app/Contents/MacOS/KeyLens"
install -m 644 Resources/Info.plist "$app/Contents/Info.plist"
install -m 644 .build/AppIcon.icns "$app/Contents/Resources/AppIcon.icns"
install -m 644 LICENSE "$app/Contents/Resources/LICENSE.txt"
install -m 644 NOTICE "$app/Contents/Resources/NOTICE.txt"
codesign --force --timestamp=none --sign "${CODE_SIGN_IDENTITY:--}" "$app"
codesign --verify --strict "$app"
printf 'Built %s\n' "$app"
