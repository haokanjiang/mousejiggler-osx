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
ln -s /Applications "$scratch/staging/Applications"
cat > "$scratch/staging/README.txt" <<'EOF'
Mouse Jiggler 3.1.0 — macOS 13+ (Apple Silicon / Intel)

安装 / Install
将 Mouse Jiggler.app 拖入 Applications，然后从“应用程序”打开。
Drag Mouse Jiggler.app to Applications, then open it from Applications.

本地构建说明 / Local build notice
此安装包未经 Apple 公证。首次打开若提示“Apple 无法验证”或“已损坏或不完整”：
This build is not notarized. If macOS says it cannot verify the app or that it is damaged:

1. 点“完成”，不要移到废纸篓。打开“系统设置 → 隐私与安全性”，找到 Mouse Jiggler，点“仍要打开”。
   Click Done, then open System Settings > Privacy & Security and click Open Anyway.
2. 如果没有“仍要打开”，确认信任安装包来源后，在终端执行：
   If Open Anyway is not shown, verify the source and run:

   xattr -dr com.apple.quarantine "/Applications/Mouse Jiggler.app"

   然后重新打开应用。正式分发需要 Developer ID 签名和 Apple 公证。
   Open the app again. Public distribution requires Developer ID signing and notarization.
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