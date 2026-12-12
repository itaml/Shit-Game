#!/bin/bash
# Builds a disposable test player next to the game. The live Unity project stays untouched.
set -eu
cd "$(dirname "$0")/.."
base="$(mktemp -d "$PWD/.route-XXXXXXXX")"
mv "$base" "$base~"
base="$base~"
project="$base/project"
mkdir -p "$project"/{Assets/{Editor,WINE},Packages,ProjectSettings}
cp ../../../ProjectSettings/{GraphicsSettings.asset,QualitySettings.asset,ProjectSettings.asset,ProjectVersion.txt} "$project/ProjectSettings/"
sed -i '' 's/runInBackground: 0/runInBackground: 1/' "$project/ProjectSettings/ProjectSettings.asset"
cp -R ../../Settings "$project/Assets/"
cp *.cs *.meta *.shader *.mat *.unity "$project/Assets/WINE/"
cp Playtests~/WildRoute.cs Playtests~/FestivalRoute.cs "$project/Assets/WINE/"
cp Playtests~/CellarBuild.cs "$project/Assets/Editor/"
python3 - "$project" <<'PY'
import json,sys
with open('../../../Packages/manifest.json') as source:
    dependencies=json.load(source)['dependencies']
keep={k:v for k,v in dependencies.items() if k.startswith('com.unity.modules.') or k.split('.')[-1] in ('inputsystem','universal','ugui')}
with open(sys.argv[1]+'/Packages/manifest.json','w') as manifest:
    json.dump({'dependencies':keep},manifest)
PY
echo "Results in $base"
unity="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/6000.6.5f1/Unity.app/Contents/MacOS/Unity}"
"$unity" -batchmode -quit -projectPath "$project" -executeMethod CellarBuild.Build -logFile "$base/build.log"
runs="1 2 3 4"
if [ "${WILD_CHECK:-0}" = 1 ]; then runs="1 2"; fi
for n in $runs; do
    WINE_CHECK="$base" "$project/Build/Sunpress Vineyard.app/Contents/MacOS/Sunpress Vineyard" -screen-fullscreen 0 -screen-width 1120 -screen-height 700 -logFile "$base/play-$n.log" > "$base/console-$n.log" 2>&1
    grep 'PASS' "$base/play-$n.log"
done
