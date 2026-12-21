#!/bin/bash
# Build a production player in isolation. Sign the resulting package separately.
set -euo pipefail
cd "$(dirname "$0")/../.."
case "${1:-apk}" in
    apk) mode=-realmApk ;;
    aab) mode=-realmBundle ;;
    *) echo "Usage: bash Tools/Android/build.sh [apk|aab]" >&2; exit 2 ;;
esac
version=$(awk '/^m_EditorVersion:/ {print $2}' ProjectSettings/ProjectVersion.txt)
unity=${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}
stage=$(mktemp -d "${TMPDIR:-/tmp}/RealmRelease.XXXXXX")
echo "Staging project and build log in $stage"
cp -R Assets Packages ProjectSettings "$stage/"
cp Tools/Android/BuildRelease.cs "$stage/Assets/LastCaravan/Editor/"
cd "$stage"
touch .realm-staging
# Retain all source material in the original project. Only the active
# campaign ships. Guard against silently breaking either legacy mode.
if grep -Eq 'legacy(Caravan|Rescue): 1' Assets/LastCaravan/LastCaravan.unity; then
    echo "Legacy mode enabled. Review the campaign resource list." >&2
    exit 1
fi
mkdir legacy
for name in bg0 bg1 bg2 boss cart cast foes overland fruitWorkers humans orcs raiders woodland workerFemale workerTools; do
    mv Assets/LastCaravan/Resources/Convoy/"$name".* legacy/
done
"$unity" -batchmode -quit -projectPath "$stage" -buildTarget Android \
    -executeMethod BuildRelease.Run "$mode" -logFile "$stage/build.log"
file="$stage/Realm.${1:-apk}"
echo "Intermediate package (requires release signing): $file"
wc -c "$file"
