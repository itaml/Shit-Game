#!/bin/bash
# Keep Unity's temporary project, settings and build outputs inside Assets/Ivan.
set -euo pipefail
base=$(cd "$(dirname "$0")/.." && pwd)
root=$(cd "$base/../.." && pwd)
version=$(awk '/^m_EditorVersion:/{print $2}' "$root/ProjectSettings/ProjectVersion.txt")
editor="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"
mkdir -p "$base/.checks~"
scratch=$(mktemp -d "$base/.checks~/run.XXXXXX")
trap 'rm -rf "$scratch"' EXIT
project="$scratch/project"
mkdir -p "$project/Assets/Ivan/Editor"
cp -R "$root/Packages" "$root/ProjectSettings" "$project/"
cp -R "$root/Assets/Settings" "$root/Assets/Settings.meta" "$project/Assets/"
cp -R "$base/Runtime" "$base/Resources" "$base"/{Runtime,Resources}.meta "$base"/Recovery* "$project/Assets/Ivan/"
cp "$base.meta" "$project/Assets/"
cp "$base/Verification~/RecoveryBuild.cs" "$project/Assets/Ivan/Editor/"
mode=${1:-build}
case "$mode" in
  check|profile) cp "$base/Verification~/RecoverySmoke.cs" "$project/Assets/Ivan/Runtime/" ;;
  build) ;;
  *) echo "Use build, check or profile"; exit 1 ;;
esac
"$editor" -batchmode -quit -buildTarget StandaloneOSX -projectPath "$project" -executeMethod Ivan.Recovery.Editor.RecoveryBuild.Build -logFile "$scratch/build.log" || { tail -60 "$scratch/build.log"; exit 1; }
if [[ "$mode" != build ]]; then
  cd "$scratch"
  graphics=headless
  if [[ "$mode" == profile ]]; then graphics=render; fi
  bash "$base/Verification~/run-smoke.sh" "$graphics"
else
  mkdir -p "$base/Build~/Recovery.app"
  rsync -a --delete "$project/Build/Recovery.app/" "$base/Build~/Recovery.app/"
  echo "$base/Build~/Recovery.app"
fi
