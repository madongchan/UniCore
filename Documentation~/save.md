[← UniCore](../README.md)

# 저장 (SaveStore)

`namespace UniCore.Save`. 저장 파일이 깨지면 백업으로 살리고, 데이터 버전을 올립니다. 모든 플랫폼에서 쓰며, 실행해 확인한 곳은 [README](../README.md#확인한-환경)에 있습니다.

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
        if (status == SaveLoadStatus.TooNew)
        {
            // 아무것도 저장되지 않으므로 게임을 멈추고 업데이트를 안내합니다.
            Time.timeScale = 0f;
            updateRequiredPanel.SetActive(true);
            return;
        }

        gameObject.AddComponent<SaveRunner>().Add(_store);
    }

    public void AddGold(int amount)
    {
        _store.Data.gold += amount;
        _store.MarkDirty();
    }
}
```

- `Data`를 바꾼 뒤에는 `MarkDirty()`를 부릅니다. 기본으로 1초 뒤에 씁니다.
- 결제처럼 바로 남겨야 하면 `Flush()`를 부릅니다. `false`면 아직 저장 안 된 것이 있습니다. 예외 때문이면 `LastError`에 원인이 있습니다.
- 쓰기 실패(디스크 부족, 잠긴 파일, 직렬화 예외 등)는 예외로 던지지 않습니다. `LastError`에 남고 `DelaySeconds`(0이면 1초) 뒤에 다시 씁니다. `SaveRunner`는 실패를 Console에 한 번 남깁니다. 화면에 알려야 하면 `LastError`를 확인합니다.
- `MarkDirty()`는 한 프레임에 여러 번 불러도 한 번만 씁니다.
- 장면이 바뀌어 `SaveRunner`가 없어지면 그때 씁니다. 저장소를 계속 쓰려면 `SaveRunner`가 있는 오브젝트에 `DontDestroyOnLoad`를 적용합니다.
- `IsValid`를 주면 불러올 때뿐 아니라 쓰기 직전에도 검사합니다. 통과하지 못한 데이터는 쓰지 않습니다.
- `Load()` 결과: `New`(처음), `Loaded`, `RecoveredFromBackup`(백업으로 살림), `Lost`(쓸 수 있는 파일이 없음), `TooNew`(더 새 버전의 저장. 아무것도 쓰지 않음).
- `RecoveredFromBackup`이나 `Lost`면 `LoadError`에 원인이 있습니다. `Migrations`나 `Deserialize`의 버그도 여기서 보입니다. 원인이 된 파일이 없었으면(이전 실행에서 이미 옮긴 경우 등) `null`입니다.
- `Lost`는 다음 저장에 성공할 때까지 실행할 때마다 다시 나올 수 있습니다.
- 파일을 읽을 수 없으면 `Load()`가 예외를 던집니다. 다시 성공하기 전에는 저장할 수 없습니다.
- 깨진 파일은 `.corrupt-1` 같은 이름으로 최대 3개 남깁니다.
- 데이터 모양을 바꾸면 `Version`을 올리고 `Migrations`에 모든 단계를 넣습니다.
- `Migrations`에서 예외가 나면 그 파일은 깨진 파일로 봅니다. 출시 전에 옛 버전 저장을 불러와 확인합니다.
- `JsonUtility`는 `Dictionary`나 프로퍼티를 저장하지 않습니다. 필요하면 `ISaveSerializer<T>`를 직접 만듭니다.
- `JsonUtilitySerializer<T>`의 `T`는 `[Serializable]`을 붙인 일반 클래스여야 합니다. `List`를 바로 넣으면 내용이 사라지고, `ScriptableObject`는 불러올 수 없습니다.
- 메인 스레드에서만 사용합니다.

## 파일과 복구 순서

저장할 때는 먼저 `game.sav.tmp`에 다 씁니다. 그다음 본 파일이 있으면 이전 백업을 지우고 본 파일을 `game.sav.bak`으로 옮깁니다. 마지막으로 `.tmp`를 본 파일 이름으로 바꿉니다(파일 이름은 위 예제 기준입니다). `Load()`는 `.tmp`를 읽지 않고 본 파일, 백업 순서로 봅니다.

```mermaid
flowchart TD
    A["Load()"] --> M{"본 파일"}
    M -->|정상| L["Loaded"]
    M -->|더 새 버전| T["TooNew<br/>아무것도 쓰지 않음"]
    M -->|없음 또는 깨짐| B{"백업 .bak"}
    B -->|정상| R["RecoveredFromBackup"]
    B -->|더 새 버전| T
    B -->|없음 또는 깨짐| C{"두 파일이 다 없고<br/>.corrupt 파일도 없음"}
    C -->|예| N["New"]
    C -->|아니오| X["Lost"]
```

`TooNew`가 아니면, 읽어 본 파일 가운데 깨진 것은 `.corrupt-1` 같은 이름으로 옮겨 둡니다.

## WebGL

WebGL에서는 실행해 확인하지 않았습니다. Unity 문서에 따르면 `Application.persistentDataPath`는 브라우저의 IndexedDB에 연결되지만, 파일 쓰기가 다음 방문까지 남으려면 웹 템플릿의 설정에서 `autoSyncPersistentDataPath`를 `true`로 둬야 합니다. 그러지 않으면 `JS_FileSystem_Sync()`를 직접 불러 동기화해야 합니다. UniCore는 이 함수를 부르지 않습니다.

```js
config.autoSyncPersistentDataPath = true;
```

## 함께 보기

[시험 돌리기](testing.md) · [보상형 광고](rewarded-ad.md)
