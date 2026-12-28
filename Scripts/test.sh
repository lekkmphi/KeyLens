#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
developer="$(xcode-select -p)"
frameworks="$developer/Library/Developer/Frameworks"
options=()
# Standalone Command Line Tools may omit the framework search path.
if [[ -d "$frameworks/Testing.framework" ]]; then
    options=(-Xswiftc "-F$frameworks" -Xlinker "-F$frameworks" -Xlinker -rpath -Xlinker "$frameworks"
             -Xlinker -rpath -Xlinker "$developer/Library/Developer/usr/lib")
    swift test --disable-xctest "${options[@]}" "$@"
else
    swift test --disable-xctest "$@"
fi
