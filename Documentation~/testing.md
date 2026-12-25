[← UniCore](../README.md)

# 시험 돌리기

.NET 시험과 Unity 시험을 돌리는 방법입니다.

- .NET: `dotnet test Dotnet~` (.NET 11 SDK 필요)
- Unity: `Dev~` 폴더를 Unity 6000.3.19f1로 열고 Test Runner에서 EditMode 시험을 돌립니다.

`Dev~` 폴더 안에서는 PlayMode 시험이 시작되지 않고 Editor가 끝나지 않을 때가 있습니다. 그러면 이름에 `~`가 없는 폴더에 빈 프로젝트를 만들어 돌립니다.

1. 새 폴더에 `Assets`, `Packages`, `ProjectSettings`를 만듭니다.
2. `Dev~/ProjectSettings/ProjectVersion.txt`를 `ProjectSettings`에 복사합니다.
3. `Dev~/Packages/manifest.json`을 `Packages`에 복사하고 `file:../..`를 패키지 폴더의 절대 경로로 바꿉니다.
4. `Unity -batchmode -nographics -projectPath <폴더> -runTests -testPlatform PlayMode -testResults <xml> -logFile <log>` (`-quit` 없이)

`Dev~`에서 EditMode를 돌릴 때도 빈 `Dev~/Assets` 폴더가 있어야 합니다.

## 샘플

`Samples~`는 패키지에서는 컴파일되지 않습니다. `sh Dev~/check-samples.sh <Unity 실행 파일>`이 임시 프로젝트에 샘플을 복사해 PlayMode 시험으로 눌러 봅니다. 시험 코드는 `Dev~/sample-check`에 있습니다.
