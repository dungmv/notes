#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"

if [[ ${1:-} == --help || ${1:-} == -h ]]; then
    echo "Usage: $0 [Notes arguments]"
    echo "Build and launch the macOS app with data in target/macos-dev-data."
    echo "Use --data-directory PATH to select another data directory."
    exit 0
fi

app_args=("$@")
has_data_directory=false
while [[ $# -gt 0 ]]; do
    if [[ $1 == --data-directory ]]; then
        if [[ -z ${2:-} || $2 == --* ]]; then
            echo "--data-directory requires a path." >&2
            exit 2
        fi
        has_data_directory=true
        shift
    fi
    shift
done
if [[ $has_data_directory == false ]]; then
    app_args+=(--data-directory "$root/target/macos-dev-data")
fi

"$root/scripts/build-macos-core.sh"
build="$root/target/xcode"
xcodebuild -project "$root/clients/macos/Notes.xcodeproj" -scheme Notes -configuration Release \
    -destination 'platform=macOS,arch=arm64' -derivedDataPath "$build" build

exec "$build/Build/Products/Release/Notes.app/Contents/MacOS/Notes" "${app_args[@]}"
