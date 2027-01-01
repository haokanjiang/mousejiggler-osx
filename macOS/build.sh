#!/bin/bash
set -euo pipefail

source_dir="$(cd "$(dirname "$0")" && pwd)"
build_dir="$source_dir/build"
app_dir="$build_dir/Mouse Jiggler.app"
identity="${MOUSEJIGGLER_SIGNING_IDENTITY:-}"
if [[ -z "$identity" ]]; then
    for previous in "/Applications/Mouse Jiggler.app" "$app_dir"; do
        [[ -d "$previous" ]] || continue
        identity="$(codesign -dv --verbose=4 "$previous" 2>&1 | sed -n 's/^Authority=//p' | head -1 || true)"
        [[ -z "$identity" ]] || break
    done
fi
if [[ -z "$identity" ]]; then
    echo "Set MOUSEJIGGLER_SIGNING_IDENTITY to a stable signing identity (or explicitly use - for ad-hoc builds)." >&2
    exit 1
fi
scratch="$(mktemp -d)"
trap 'rm -rf "$scratch"' EXIT

for arch in arm64 x86_64; do
    xcrun swiftc -O -target "$arch-apple-macos13.0" \
        "$source_dir/AccessWindow.swift" "$source_dir/main.swift" "$source_dir/Interval.swift" "$source_dir/MouseJiggler.swift" -o "$scratch/MouseJiggler-$arch"
done

mkdir -p "$app_dir/Contents/MacOS" "$app_dir/Contents/Resources"
cp "$source_dir/Info.plist" "$app_dir/Contents/Info.plist"
cp -R "$source_dir/"*.lproj "$app_dir/Contents/Resources/"
cp "$source_dir/AppIcon.icns" "$app_dir/Contents/Resources/AppIcon.icns"
xcrun lipo -create "$scratch/MouseJiggler-arm64" "$scratch/MouseJiggler-x86_64" \
    -output "$app_dir/Contents/MacOS/MouseJiggler"
codesign --force --sign "$identity" "$app_dir"
printf '%s\n' "$app_dir"
