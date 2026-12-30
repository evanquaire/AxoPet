#!/usr/bin/env bash
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
APP_NAME="AxoPet"
APP_BUNDLE="${PROJECT_DIR}/${APP_NAME}.app"

cd "${PROJECT_DIR}"

UNIVERSAL=false
if [ "${1:-}" = "--universal" ]; then
    UNIVERSAL=true
fi

echo "Building ${APP_NAME} (release, universal=${UNIVERSAL})..."
rm -rf "${APP_BUNDLE}"
mkdir -p "${APP_BUNDLE}/Contents/MacOS"
mkdir -p "${APP_BUNDLE}/Contents/Resources"
MODULE_CACHE="/tmp/axopet_module_cache"
mkdir -p "${MODULE_CACHE}"

COMMON_FLAGS=(
    -O -whole-module-optimization
    -module-cache-path "${MODULE_CACHE}"
    -framework AppKit
    -framework SwiftUI
    -framework CoreGraphics
    -framework QuartzCore
    -framework Carbon
)

if [ "${UNIVERSAL}" = true ]; then
    SDK_PATH="$(xcrun --show-sdk-path)"
    BIN_ARM64="/tmp/${APP_NAME}_arm64"
    BIN_X86="/tmp/${APP_NAME}_x86_64"
    swiftc "${COMMON_FLAGS[@]}" -sdk "${SDK_PATH}" -target arm64-apple-macos13.0 \
        "${PROJECT_DIR}/Sources/AxoPet/"*.swift -o "${BIN_ARM64}"
    swiftc "${COMMON_FLAGS[@]}" -sdk "${SDK_PATH}" -target x86_64-apple-macos13.0 \
        "${PROJECT_DIR}/Sources/AxoPet/"*.swift -o "${BIN_X86}"
    lipo -create "${BIN_ARM64}" "${BIN_X86}" -output "${APP_BUNDLE}/Contents/MacOS/${APP_NAME}"
    rm -f "${BIN_ARM64}" "${BIN_X86}"
else
    swiftc "${COMMON_FLAGS[@]}" \
        "${PROJECT_DIR}/Sources/AxoPet/"*.swift \
        -o "${APP_BUNDLE}/Contents/MacOS/${APP_NAME}"
fi

chmod +x "${APP_BUNDLE}/Contents/MacOS/${APP_NAME}"

# Bundle Krita-exported pixel-art spritesheets (pet + UI icons)
if [ -f "${PROJECT_DIR}/assets/axolotl_spritesheet.png" ]; then
    cp "${PROJECT_DIR}/assets/axolotl_spritesheet.png" "${APP_BUNDLE}/Contents/Resources/axolotl_spritesheet.png"
fi
if [ -f "${PROJECT_DIR}/assets/activities_spritesheet.png" ]; then
    cp "${PROJECT_DIR}/assets/activities_spritesheet.png" "${APP_BUNDLE}/Contents/Resources/activities_spritesheet.png"
fi
if [ -f "${PROJECT_DIR}/assets/ui_icons.png" ]; then
    cp "${PROJECT_DIR}/assets/ui_icons.png" "${APP_BUNDLE}/Contents/Resources/ui_icons.png"
fi
if [ -f "${PROJECT_DIR}/assets/nav_icons.png" ]; then
    cp "${PROJECT_DIR}/assets/nav_icons.png" "${APP_BUNDLE}/Contents/Resources/nav_icons.png"
fi
if [ -f "${PROJECT_DIR}/assets/cosmetics.png" ]; then
    cp "${PROJECT_DIR}/assets/cosmetics.png" "${APP_BUNDLE}/Contents/Resources/cosmetics.png"
fi
if [ -d "${PROJECT_DIR}/assets/sfx" ]; then
    mkdir -p "${APP_BUNDLE}/Contents/Resources/sfx"
    cp "${PROJECT_DIR}/assets/sfx/"*.wav "${APP_BUNDLE}/Contents/Resources/sfx/"
fi

cat > "${APP_BUNDLE}/Contents/Info.plist" << 'EOF'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key>
    <string>fr</string>
    <key>CFBundleExecutable</key>
    <string>AxoPet</string>
    <key>CFBundleIdentifier</key>
    <string>com.evanquaire.axopet</string>
    <key>CFBundleInfoDictionaryVersion</key>
    <string>6.0</string>
    <key>CFBundleName</key>
    <string>AxoPet</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>6.0</string>
    <key>CFBundleVersion</key>
    <string>6</string>
    <key>LSMinimumSystemVersion</key>
    <string>13.0</string>
    <key>LSUIElement</key>
    <true/>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
EOF

# Ad-hoc codesign so macOS Apple Silicon never treats the bundle as structurally invalid
codesign --force --deep --sign - "${APP_BUNDLE}"

echo "Done! Launch with: open \"${APP_BUNDLE}\""
