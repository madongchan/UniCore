[← UniCore](../README.md)

# 저장 (SaveStore)

`namespace UniCore.Save`. 저장 파일이 깨지면 백업으로 살리고, 데이터 버전을 올립니다. 지우기와 클라우드용 내보내기, 가져오기도 합니다. 모든 플랫폼에서 쓰며, 실행해 확인한 곳은 [README](../README.md#확인한-환경)에 있습니다.

## 가장 짧게

```csharp
SaveStore<GameData> save = SaveStores.Create<GameData>("game.sav");
save.Load();
gameObject.AddComponent<SaveRunner>().Add(save);
```

폴더는 `Application.persistentDataPath`, 버전 1, `JsonUtility`, 기본값 `new GameData()`입니다. 다른 값은 `SaveStores.Create<GameData>("game.sav", options => options.Version = 2)`처럼 바꾸거나, 아래처럼 생성자에 모두 넣습니다.

## 전체 예제

```csharp
using System;
using UniCore.Save;
using UnityEngine;

[Serializable]
public class GameData
{
    public int gold;
}

public class GameSave : MonoBehaviour
{
    public GameObject updateRequiredPanel;

    private SaveStore<GameData> _store;

    private void Awake()
    {
        _store = new SaveStore<GameData>(new SaveOptions<GameData>
        {
            Folder = Application.persistentDataPath,
            FileName = "game.sav",
            Version = 1,
            Serializer = new JsonUtilitySerializer<GameData>(),
            CreateDefault = () => new GameData()
        });

        SaveLoadStatus status = _store.Load();
        if (status == SaveLoadStatus.TooNew || status == SaveLoadStatus.Unreadable)
        {
            // 아무것도 저장되지 않으므로 게임을 멈추고 업데이트를 안내합니다.
            Debug.LogException(_store.LastError);
            Time.timeScale = 0f;
            updateRequiredPanel.SetActive(true);
            return;
        }

        _store.SaveFailed += error => Debug.LogWarning("저장 실패: " + error.Message);
        gameObject.AddComponent<SaveRunner>().Add(_store);
    }

    public void AddGold(int amount)
    {
        _store.Data.gold += amount;
        _store.MarkDirty();
    }
}
```

## 저장

- `Data`를 바꾼 뒤에는 `MarkDirty()`를 부릅니다. 기본으로 1초 뒤에 씁니다. 한 프레임에 여러 번 불러도 한 번만 씁니다.
- 결제처럼 바로 남겨야 하면 `Flush()`를 부릅니다. `false`면 아직 저장 안 된 것이 있고, 원인은 `LastError`에 있습니다.
- `Saved`와 `SaveFailed`로 결과를 받습니다. 저장 중 표시, "저장 공간 부족" 안내, 클라우드 올리기에 씁니다. `SaveFailed`는 다시 시도할 때마다 오므로 안내창은 한 번만 띄웁니다.
- 구독자가 예외를 던져도 저장은 끝난 상태이고 나머지 구독자도 불립니다. 예외는 `Flush`를 부른 곳이나 `SaveRunner`의 Console에 나옵니다. `Saved`, `SaveFailed` 안에서 부른 `Flush`는 새로 쓰지 않습니다.
- 쓰기 실패(디스크 부족, 잠긴 파일, 직렬화 예외 등)는 예외로 던지지 않습니다. 1초(`DelaySeconds`가 더 길면 그 시간) 뒤에 다시 쓰고, 실패가 이어지면 2, 4, 8초로 늘려 60초 간격까지 갑니다.
- `IsValid`를 주면 불러올 때뿐 아니라 쓰기 직전에도 검사합니다. 통과하지 못한 데이터는 쓰지 않습니다.

## SaveRunner

- 앱이 뒤로 가거나 꺼질 때, 장면이 바뀌어 `SaveRunner`가 없어질 때 씁니다. 저장소를 계속 쓰려면 `SaveRunner`가 있는 오브젝트에 `DontDestroyOnLoad`를 적용합니다.
- 뒤로 갈 때 남길 값(마지막 접속 시각 등)은 `BeforeFlush`에서 넣습니다. 다른 스크립트의 `OnApplicationPause`는 `SaveRunner`보다 늦게 불릴 수 있고, 그때 바꾼 값은 앱이 꺼지면 사라집니다. 한 번 나갈 때 두 번 이상 불릴 수 있습니다.

```csharp
runner.BeforeFlush += () =>
{
    save.Data.lastSeenTicks = DateTime.UtcNow.Ticks;
    save.MarkDirty();
};
```

- 저장 칸을 바꿀 때는 `runner.Remove(save)`를 부릅니다. 남은 변경을 쓴 뒤 더는 돌보지 않습니다. `Saved` 안에서 `MarkDirty()`한 뒤 바로 `Remove`하면 그 변경은 쓰이지 않습니다. 알림이 끝난 다음에 부릅니다.

## 불러오기 결과

| `Load()` 결과 | 뜻 | 쓰기 |
|---|---|---|
| `New` | 저장이 없어 기본값 | 됨 |
| `Loaded` | 불러옴 | 됨 |
| `RecoveredFromBackup` | 본 파일이 없거나 깨져 백업을 씀 | 됨 |
| `Lost` | 쓸 수 있는 파일이 없어 기본값 | 됨 |
| `TooNew` | 더 새 버전의 저장 | 안 됨 |
| `Unreadable` | 파일은 멀쩡한데 게임 코드가 읽지 못함 | 안 됨 |

- **깨진 파일**은 검사값이 맞지 않는 파일입니다. `.corrupt-1` 같은 이름으로 최대 3개 남깁니다.
- **`Unreadable`** 은 검사값이 맞는데 `Migrations`나 `Deserialize`가 예외를 던지거나 `null`을 돌려주거나, `IsValid`가 `false`인 경우입니다. 대부분 게임 코드의 버그입니다. 파일을 옮기거나 덮어쓰지 않으므로, 고친 버전을 내면 플레이어의 진행이 그대로 돌아옵니다. 본 파일이 그런 상태면 백업이 읽혀도 쓰지 않습니다. 백업으로 이어 가면 본 파일이 밀려 사라지기 때문입니다.
- `RecoveredFromBackup`, `Lost`, `Unreadable`이면 `LoadError`에 원인이 있습니다. 원인이 된 파일이 없었으면(이전 실행에서 이미 옮긴 경우 등) `null`입니다.
- `Lost`는 다음 저장에 성공할 때까지 실행할 때마다 다시 나올 수 있습니다.
- 파일을 읽을 수 없으면 `Load()`가 예외를 던집니다. 다시 성공하기 전에는 저장할 수 없습니다.

## 새로 하기와 데이터 바꾸기

- `TryDelete()`는 본 파일, 백업, 임시 파일, 깨진 파일을 모두 지우고 `Data`를 기본값으로 바꿉니다. 옛 백업이 되살아나지 않습니다. 지우지 못하면 `false`입니다.
- `TooNew`, `Unreadable`에서도 지울 수 있고, 지우면 다시 저장됩니다. 되돌릴 수 없으므로 플레이어가 확인한 뒤에만 부릅니다. 자동으로 부르지 않습니다.
- 백업은 남기고 `Data`만 새 객체로 바꾸려면 `Replace(new GameData())`를 씁니다.

## 클라우드 저장

UniCore는 서버와 통신하지 않습니다. 올리고 내려받는 코드는 게임이 맡고, 주고받을 내용만 만듭니다.

```csharp
byte[] upload = save.Export();

// 내려받은 내용을 보여 주고 고르게 합니다.
if (save.TryPeek(downloaded, out GameData cloud))
{
    Debug.Log($"클라우드 {cloud.gold} / 이 기기 {save.Data.gold}");
}

if (!save.TryImport(downloaded, out SaveImportResult result))
{
    Debug.LogWarning("가져오지 못함: " + result);
}
```

- `TryImport`는 검사값, 버전, `Migrations`, `IsValid`를 모두 통과해야 바꿉니다. 실패하면 파일과 `Data`는 그대로입니다. 직전 저장은 백업으로 남습니다.
- 성공하면 `Data`가 새 객체입니다. 예전 참조를 잡아 둔 화면은 다시 읽습니다.
- `result`: `Imported`, `Damaged`, `TooNew`(앱 업데이트 안내), `Unreadable`(`ImportError` 확인), `ReadOnly`(지금 저장이 `TooNew`/`Unreadable`), `WriteFailed`.
- `TooNew`, `Unreadable`일 때 `Export()`는 예외입니다. 기본값을 올려 클라우드의 진행을 덮지 않게 하기 위해서입니다.
- 검사값은 손상만 알아냅니다. 사용자가 일부러 고친 것은 막지 못합니다.
- 검사값은 본문만 덮습니다. 머리글의 버전 숫자가 손상되어 커지면 깨진 파일이 아니라 `TooNew`로 보입니다.

## 주의

- `Unreadable`을 `New`처럼 다루거나, `Load()` 결과를 보지 않고 결제 보상을 주지 않습니다. 저장되지 않습니다.
- 데이터 모양을 바꾸면 `Version`을 올리고 `Migrations`에 모든 단계를 넣습니다. 출시 전에 옛 버전 저장을 불러와 확인합니다.
- `JsonUtility`는 `Dictionary`, 프로퍼티, `DateTime`을 저장하지 않습니다. 필요하면 `ISaveSerializer<T>`를 직접 만듭니다.
- `JsonUtilitySerializer<T>`의 `T`는 `[Serializable]`을 붙인 일반 클래스여야 합니다. `List`를 바로 넣으면 내용이 사라지고, `ScriptableObject`는 불러올 수 없습니다.
- 같은 파일에 저장소를 두 개 만들지 않습니다. 메인 스레드에서만 사용합니다.

## 비용

저장은 `Flush`나 `Tick`을 부른 스레드(보통 메인 스레드)에서 끝까지 합니다. 직렬화, 검사값 계산, 파일 쓰기, fsync가 모두 그 프레임에 들어갑니다. 스레드를 쓰지 않는 이유는 앱이 꺼지기 직전의 저장이 끝났다고 말할 수 있어야 하기 때문입니다.

개발 PC(Windows, .NET, SSD)에서 직렬화를 빼고 잰 값입니다. 휴대폰과 Unity 런타임에서는 재지 않았습니다.

| 내용 크기 | 파일 배열 만들기와 검사값 | 파일 쓰기와 fsync | 할당(파일 배열 만들기) |
|---|---|---|---|
| 4 KB | 0.01 ms | 2.0 ms | 6 KB |
| 100 KB | 0.3 ms | 2.2 ms | 100 KB |
| 1 MB | 3.5 ms | 3.4 ms | 1 MB |

- 여기에 직렬화 결과 문자열(`JsonUtility`는 글자당 2바이트)과 직렬화 시간이 더해집니다.
- 자주 바뀌는 게임은 `DelaySeconds`를 늘리고, 전투 중처럼 끊기면 안 되는 구간에서는 `Flush`를 부르지 않습니다.

## 파일과 복구 순서

저장할 때는 먼저 `game.sav.tmp`에 다 씁니다. 그다음 본 파일이 있으면 이전 백업을 지우고 본 파일을 `game.sav.bak`으로 옮깁니다. 마지막으로 `.tmp`를 본 파일 이름으로 바꿉니다(파일 이름은 위 예제 기준입니다). 옛 백업은 `game.sav.old`에 잠시 두었다가 마지막 단계까지 성공하면 지웁니다. 중간에 실패하면 본 파일과 백업을 되돌리고 `.tmp`를 지웁니다. 이름을 바꾸는 사이에 앱이 죽어 본 파일이 없거나 깨졌는데 `.tmp`의 검사값이 맞으면, `Load()`가 `.tmp`를 본 파일로 씁니다. `.tmp`는 백업보다 새 저장이기 때문입니다. 파일 내용은 디스크까지 내려보내지만, 폴더의 이름 변경까지 보장하는 방법은 C#에 없습니다.

```mermaid
flowchart TD
    A["Load()"] --> P{"본 파일 없거나 깨짐,<br/>.tmp 검사값 맞음"}
    P -->|예| Q[".tmp를 본 파일로"]
    P -->|아니오| M
    Q --> M{"본 파일"}
    M -->|정상| L["Loaded"]
    M -->|더 새 버전| T["TooNew<br/>아무것도 쓰지 않음"]
    M -->|게임 코드가 못 읽음| U["Unreadable<br/>아무것도 쓰지 않음"]
    M -->|없음 또는 깨짐| B{"백업 .bak"}
    B -->|정상| R["RecoveredFromBackup"]
    B -->|더 새 버전| T
    B -->|게임 코드가 못 읽음| U
    B -->|없음 또는 깨짐| C{"두 파일이 다 없고<br/>.corrupt 파일도 없음"}
    C -->|예| N["New"]
    C -->|아니오| X["Lost"]
```

`TooNew`와 `Unreadable`이 아니면, 읽어 본 파일 가운데 깨진 것은 `.corrupt-1` 같은 이름으로 옮겨 둡니다.

## WebGL

WebGL에서는 실행해 확인하지 않았습니다. Unity 문서에 따르면 `Application.persistentDataPath`는 브라우저의 IndexedDB에 연결되지만, 파일 쓰기가 다음 방문까지 남으려면 웹 템플릿의 설정에서 `autoSyncPersistentDataPath`를 `true`로 둬야 합니다. 그러지 않으면 `JS_FileSystem_Sync()`를 직접 불러 동기화해야 합니다. UniCore는 이 함수를 부르지 않습니다.

```js
config.autoSyncPersistentDataPath = true;
```

## 함께 보기

[꺼 둔 시간](offline-timer.md) · [시험 돌리기](testing.md) · [보상형 광고](rewarded-ad.md)
