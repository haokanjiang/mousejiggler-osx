#!/bin/bash
set -euo pipefail

source_dir="$(cd "$(dirname "$0")" && pwd)"
build_dir="$source_dir/build"
app_dir="$build_dir/Mouse Jiggler.app"
dmg_path="$build_dir/MouseJiggler-macOS-universal.dmg"
scratch="$(mktemp -d)"
mount_dir="$scratch/mount"
mounted=0

cleanup() {
    if [[ "$mounted" == 1 ]]; then
        hdiutil detach "$mount_dir" >/dev/null 2>&1 || true
    fi
    rm -rf "$scratch"
}
trap cleanup EXIT

"$source_dir/build.sh" >/dev/null
mkdir -p "$scratch/staging" "$mount_dir"
ditto "$app_dir" "$scratch/staging/Mouse Jiggler.app"
cp "$source_dir/../LICENSE" "$scratch/staging/LICENSE"
ln -s /Applications "$scratch/staging/Applications"
cat > "$scratch/staging/README.txt" <<'EOF'
Mouse Jiggler 3.2.0 — macOS 13+ (Apple Silicon / Intel)

安装 / Install
将 Mouse Jiggler.app 拖入 Applications，然后从“应用程序”打开。
Drag Mouse Jiggler.app to Applications, then open it from Applications.

此安装包未经 Apple 公证。请核对发布页的 SHA256SUMS.txt。仅在确认来源可信且系统允许时，前往「系统设置 → 隐私与安全性」点击「仍要打开」。
This build is not notarized by Apple. Check SHA256SUMS.txt on the release page. If you trust the source and macOS offers it, choose Open Anyway under System Settings > Privacy & Security.

在「系统设置 → 隐私与安全性 → 辅助功能」中允许已安装的 Mouse Jiggler。
Grant Accessibility access to the installed app in System Settings > Privacy & Security > Accessibility.
EOF

hdiutil create -volname "Mouse Jiggler" -srcfolder "$scratch/staging" \
    -fs HFS+ -format UDZO "$scratch/MouseJiggler.dmg" >/dev/null
hdiutil verify "$scratch/MouseJiggler.dmg" >/dev/null
hdiutil attach -readonly -nobrowse -mountpoint "$mount_dir" \
    "$scratch/MouseJiggler.dmg" >/dev/null
mounted=1
codesign --verify --deep --strict "$mount_dir/Mouse Jiggler.app"
xcrun lipo "$mount_dir/Mouse Jiggler.app/Contents/MacOS/MouseJiggler" \
    -verify_arch arm64 x86_64
test "$(readlink "$mount_dir/Applications")" = /Applications
test -f "$mount_dir/README.txt"
hdiutil detach "$mount_dir" >/dev/null
mounted=0
mv -f "$scratch/MouseJiggler.dmg" "$dmg_path"
printf '%s\n' "$dmg_path"