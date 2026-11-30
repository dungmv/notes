#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"

if [[ $# -ne 0 ]]; then
    echo "Usage: $0" >&2
    exit 2
fi
if [[ -n ${NOTES_MACOS_NOTARY_PROFILE:-} && -z ${NOTES_MACOS_SIGN_IDENTITY:-} ]]; then
    echo "Set NOTES_MACOS_SIGN_IDENTITY before notarizing the disk image." >&2
    exit 2
fi

"$root/scripts/build-macos-core.sh"
output="$root/target/macos-release"
settings=(-destination "generic/platform=macOS" -derivedDataPath "$output/xcode")

if [[ -n ${NOTES_MACOS_SIGN_IDENTITY:-} ]]; then
    # Sign after building so an optional release entitlements file can be used.
    settings+=(CODE_SIGNING_ALLOWED=NO)
fi

xcodebuild -project clients/macos/Notes.xcodeproj -scheme Notes -configuration Release \
    "${settings[@]}" build

app="$output/xcode/Build/Products/Release/Notes.app"
if [[ "$(xcrun lipo -archs "$app/Contents/MacOS/Notes")" != arm64 ]]; then
    echo "Expected an arm64-only Notes.app." >&2
    exit 1
fi
if [[ -n ${NOTES_MACOS_SIGN_IDENTITY:-} ]]; then
    sign=(--force --options runtime --timestamp --sign "$NOTES_MACOS_SIGN_IDENTITY")
    if [[ -n ${NOTES_MACOS_ENTITLEMENTS:-} ]]; then
        sign+=(--entitlements "$NOTES_MACOS_ENTITLEMENTS")
    fi
    codesign "${sign[@]}" "$app"
fi
codesign --verify --strict "$app"
stage="$(mktemp -d "$output/dmg.XXXXXX")"
trap 'rm -rf "$stage"' EXIT
ditto "$app" "$stage/Notes.app"
ln -s /Applications "$stage/Applications"

image="$output/Notes-arm64.dmg"
# hdiutil's automatic filesystem size can underestimate the application bundle.
stage_kib="$(du -sk "$stage" | cut -f 1)"
image_kib="$((stage_kib + 32768))"
hdiutil create -ov -size "${image_kib}k" -fs HFS+ -volname Notes -srcfolder "$stage" -format UDZO "$image"
if [[ -n ${NOTES_MACOS_SIGN_IDENTITY:-} ]]; then
    codesign --force --timestamp --sign "$NOTES_MACOS_SIGN_IDENTITY" "$image"
fi
if [[ -n ${NOTES_MACOS_NOTARY_PROFILE:-} ]]; then
    xcrun notarytool submit "$image" --keychain-profile "$NOTES_MACOS_NOTARY_PROFILE" --wait
    xcrun stapler staple "$image"
fi
hdiutil verify "$image"
echo "$image"
