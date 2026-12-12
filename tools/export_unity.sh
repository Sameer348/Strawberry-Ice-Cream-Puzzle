#!/usr/bin/env bash
# Exports the Unity game into the Flutter project.
#   tools/export_unity.sh android   -> android/unityLibrary
#   tools/export_unity.sh ios       -> ios/unityLibrary (device SDK, for release)
#   tools/export_unity.sh ios-sim   -> ios/unityLibrary (Apple-silicon simulator)
#   tools/export_unity.sh test      -> runs Unity EditMode + PlayMode tests
# Override the editor with UNITY=/path/to/Unity.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity}"
PROJECT="$ROOT/unity_project"
LOGS="$ROOT/build_logs"
mkdir -p "$LOGS"

case "${1:-}" in
  android)
    "$UNITY" -batchmode -quit -projectPath "$PROJECT" -buildTarget Android \
      -executeMethod IceCreamWorld.EditorTools.ExportTools.ExportAndroid \
      -exportPath "$ROOT/android/unityLibrary" -logFile "$LOGS/export_android.log"
    ;;
  ios|ios-sim)
    SIM=""; [ "$1" = "ios-sim" ] && SIM="-iosSimulator"
    "$UNITY" -batchmode -quit -projectPath "$PROJECT" -buildTarget iOS $SIM \
      -executeMethod IceCreamWorld.EditorTools.ExportTools.ExportIos \
      -exportPath "$ROOT/ios/unityLibrary" -logFile "$LOGS/export_ios.log"
    ;;
  test)
    "$UNITY" -batchmode -projectPath "$PROJECT" -runTests -testPlatform EditMode \
      -testResults "$LOGS/unity_editmode.xml" -logFile "$LOGS/unity_editmode.log"
    "$UNITY" -batchmode -projectPath "$PROJECT" -buildTarget Android -runTests -testPlatform PlayMode \
      -testResults "$LOGS/unity_playmode.xml" -logFile "$LOGS/unity_playmode.log"
    ;;
  *)
    echo "usage: $0 android|ios|ios-sim|test" >&2
    exit 2
    ;;
esac
echo "done: $1 (log in $LOGS)"
