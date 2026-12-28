#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."

version="$(plutil -extract CFBundleShortVersionString raw Resources/Info.plist)"
identifier="$(plutil -extract CFBundleIdentifier raw Resources/Info.plist)"
mkdir -p .build dist
stage="$(mktemp -d "$PWD/.build/installer.XXXXXXXX")"
app="$stage/root/KeyLens.app"
output="$PWD/dist/KeyLens-$version-macOS-universal.pkg"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"

for arch in arm64 x86_64; do
    triple="$arch-apple-macosx13.0"
    args=(-c release --triple "$triple" --scratch-path "$PWD/.build/pkg-$arch")
    swift build "${args[@]}" --product KeyLens --disable-automatic-resolution \
        -Xswiftc -file-prefix-map -Xswiftc "$PWD=." -Xswiftc -gnone
    bin="$(swift build "${args[@]}" --show-bin-path)"
    cp "$bin/KeyLens" "$stage/$arch"
done
binary="$app/Contents/MacOS/KeyLens"
lipo -create "$stage/arm64" "$stage/x86_64" -output "$binary"
strip -S "$binary"
swift Scripts/MakeIcon.swift "$stage/AppIcon.iconset"
iconutil -c icns "$stage/AppIcon.iconset" -o "$app/Contents/Resources/AppIcon.icns"
install -m 644 Resources/Info.plist "$app/Contents/Info.plist"
install -m 644 LICENSE "$app/Contents/Resources/LICENSE.txt"
install -m 644 NOTICE "$app/Contents/Resources/NOTICE.txt"
codesign --force --timestamp=none --sign - "$app"
codesign --verify --strict --all-architectures "$app"
pkgbuild --analyze --root "$stage/root" "$stage/components.plist"
plutil -replace 0.BundleIsRelocatable -bool NO "$stage/components.plist"
pkgbuild --root "$stage/root" --component-plist "$stage/components.plist" --ownership recommended \
    --install-location /Applications --identifier "$identifier.pkg" --version "$version" "$stage/app.pkg"
pkgutil --expand-full "$stage/app.pkg" "$stage/verify"
payload="$stage/verify/Payload/KeyLens.app"
codesign --verify --strict --all-architectures "$payload"
lipo "$payload/Contents/MacOS/KeyLens" -verify_arch arm64 x86_64
cmp "$binary" "$payload/Contents/MacOS/KeyLens"
cmp LICENSE "$payload/Contents/Resources/LICENSE.txt"
cmp NOTICE "$payload/Contents/Resources/NOTICE.txt"
mv "$stage/app.pkg" "$output"
(cd dist && shasum -a 256 "$(basename "$output")" > "$(basename "$output").sha256")
echo "Verified $output"
