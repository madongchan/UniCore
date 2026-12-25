#!/bin/sh
# 사용법: sh Dev~/check-samples.sh <Unity 실행 파일>
# Samples~는 패키지에서는 컴파일되지 않으므로, 임시 프로젝트에 가져온 것처럼 복사해 눌러 봅니다.
# 임시 프로젝트를 저장소 밖에 두는 것은 '~'가 든 경로에서는 씬의 스크립트 연결이 끊기기 때문입니다.
set -e
unity=$1
[ -n "$unity" ] || { echo "사용법: sh Dev~/check-samples.sh <Unity 실행 파일>"; exit 2; }
repo=$(cd "$(dirname "$0")/.." && pwd)
project=$(mktemp -d)/unicore-samples
mkdir -p "$project/Assets/Samples" "$project/Packages"
cp -r "$repo/Samples~/MainScreen" "$project/Assets/Samples/"
cp -r "$repo/Dev~/sample-check" "$project/Assets/SampleTests"
# Unity는 /d/... 모양의 경로를 읽지 못합니다.
command -v cygpath >/dev/null && { repo=$(cygpath -m "$repo"); project=$(cygpath -m "$project"); }
cat > "$project/Packages/manifest.json" <<JSON
{
  "dependencies": {
    "com.madongchan.unicore": "file:$repo",
    "com.unity.test-framework": "1.6.0"
  }
}
JSON
status=0
"$unity" -batchmode -nographics -projectPath "$project" -runTests -testPlatform PlayMode \
  -testResults "$project/results.xml" -logFile "$project/unity.log" || status=$?
grep -o '<test-run [^>]*' "$project/results.xml" | grep -oE '(total|passed|failed)="[0-9]+"' | tr '\n' ' '
echo
echo "결과와 로그: $project"
exit $status
