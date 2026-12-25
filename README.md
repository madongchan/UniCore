# UniCore

**게임을 만들 때마다 다시 짜던 코드를, 한 번 제대로 만들어 가져다 쓰는 Unity 라이브러리**

A Unity library for the code you keep rewriting in every game: build it properly once, then reuse it. (Docs are in Korean.)

![Unity 6000.3 이상](https://img.shields.io/badge/Unity-6000.3%2B-222222?logo=unity) ![버전 0.3.0](https://img.shields.io/badge/version-0.3.0-2f6fde) [![MIT 라이선스](https://img.shields.io/badge/license-MIT-2e8b57)](LICENSE.md)

![PressButton을 두 번 눌러 한 번만 실행되고, PopupStack이 팝업 두 개를 열었다가 하나씩 닫고, SpriteClipPlayer가 도트 고양이를 걷고 뛰게 하는 움직이는 그림](Documentation~/images/demo.gif)

저장, 시간, 화면, UI, 소리처럼 장르와 플랫폼에 상관없이 다시 만들게 되는 부분을 담았습니다. 프레임워크가 아니므로 게임 구조를 정하지 않습니다. 필요한 것만 골라 씁니다.

## 기능

### 공통

모든 Unity 게임에서 씁니다.

**저장과 시간**

- [저장 `SaveStore`](Documentation~/save.md): 저장 파일이 깨져 진행 상황을 잃는 일을 백업 복구로 줄입니다. WebGL은 [설정이 더 필요합니다](Documentation~/save.md#webgl).
- [재사용 대기 시간 `Cooldown`](Documentation~/cooldown.md): 남은 시간과 버튼 진행률을 한곳에서 계산합니다.
- [꺼 둔 시간 `OfflineTimer`](Documentation~/offline-timer.md): 기기 시간을 뒤로 돌려 음수 시간이 나오는 일을 막습니다.

**화면과 동작**

- [도트 화면 `PixelGrid`](Documentation~/pixel-grid.md): 도트 칸 크기가 제각각으로 보이는 일을 정수 배율로 막습니다.
- [스프라이트 동작 `SpriteClipPlayer`](Documentation~/sprite-clip.md): 동작을 이름으로 부르고, 한 번짜리 동작이 끝난 때를 알려 줍니다.

**UI**

- [팝업 `PopupStack`](Documentation~/popup.md): 겹친 팝업이 뒤로 가기(Android 뒤로, PC의 Esc, 게임패드 B)에 엉뚱한 순서로 닫히는 일을 막습니다.
- [누름 버튼 `PressButton`](Documentation~/press-button.md): 연달아 눌러 구매가 두 번 되는 일을 막습니다.

**오브젝트와 소리**

- [오브젝트 풀 `PrefabPool`](Documentation~/prefab-pool.md): 총알처럼 자주 생기는 것을 매번 만들고 없애지 않습니다.
- [소리 `SoundPlayer`](Documentation~/sound.md): 효과음이 한없이 겹치거나 배경음이 뚝 끊기는 일을 막습니다.

### 모바일

모바일에서 쓰는 기능입니다. 다른 플랫폼에서도 컴파일됩니다.

- [안전 영역 `SafeArea`](Documentation~/safe-area.md): UI가 노치에 가려지는 일을 막습니다. 안전 영역이 화면 전체인 PC에서는 아무것도 바꾸지 않습니다.
- [보상형 광고 `RewardedAdSettlement`](Documentation~/rewarded-ad.md): 보상이 두 번 지급되거나, 늦게 온 보상 알림을 놓치는 일을 막습니다.

PC에서만 쓰는 기능은 아직 없고, 나중에 더합니다.

## 확인한 환경

| 환경 | 상태 |
|---|---|
| Windows 플레이어 (Mono) | 0.2.0에서 확인: PlayMode 시험 59개 통과. EditMode 시험 144개를 옮겨 돌리면 141개 통과(남은 3개는 Editor의 즉시 파괴를 전제한 풀 시험). IL2CPP는 확인하지 않았습니다 |
| Unity Editor (Windows) | 자동 시험 통과 |
| Android | 가상 기기에서 보상형 광고만 확인했습니다(OpenGL ES, 시험용 광고, 보상 한 번 지급). 나머지 기능과 실제 폰은 확인하지 않았습니다 |
| macOS, Linux, iOS, WebGL, 콘솔 | 확인하지 않았습니다 |

코드에 플랫폼별 분기는 없습니다. 콘솔은 저장 방식이 따로 있는 경우가 많으므로 `SaveStore`를 쓰기 전에 그 플랫폼의 규정을 확인해야 합니다.

## 설치

Unity 6000.3 이상이 필요합니다. Package Manager에서 **Add package from git URL**을 고르고 아래 주소를 넣습니다.

```
https://github.com/madongchan/UniCore.git#v0.3.0
```

`Packages/manifest.json`에 직접 적어도 됩니다.

```json
"com.madongchan.unicore": "https://github.com/madongchan/UniCore.git#v0.3.0"
```

버전은 git 태그(`v0.3.0`)로 구분합니다. 새 버전을 쓰려면 주소 끝 태그를 바꿉니다. 태그를 바꾸기 전에는 게임에 변화가 없습니다.

## 짧게 써 보기

저장: 값을 바꾸고 `MarkDirty()`를 부르면 `SaveRunner`가 알아서 씁니다. 게임이 일시정지되거나 포커스를 잃거나 꺼질 때도 씁니다.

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

        if (_store.Load() == SaveLoadStatus.TooNew)
        {
            // 더 새 버전의 저장입니다. 게임을 멈추고 업데이트를 안내해야 합니다.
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

팝업과 누름 버튼: 라이브러리는 입력을 읽지 않습니다. 뒤로 가기를 받은 게임 코드가 `Back()`을 부릅니다.

```csharp
using UniCore.UI;
using UnityEngine;

public class Lobby : MonoBehaviour
{
    [SerializeField] private PopupStack _stack;
    [SerializeField] private Popup _shop;
    [SerializeField] private PressButton _openShop;

    private void Awake() => _openShop.onClick.AddListener(() => _stack.Open(_shop));

    public void Back() => _stack.HandleBack();
}
```

## 믿고 쓸 수 있는 근거

- 외부 패키지를 쓰지 않습니다. 의존성은 Unity의 uGUI, 오디오, JSON 직렬화뿐입니다.
- 저장, 광고 결과, 시간, 도트 배율의 핵심 계산(`Runtime/Core`)은 `UnityEngine` 없이 컴파일됩니다.
- 0.3.0에서 .NET 시험 121개, Unity EditMode 208개, PlayMode 76개가 모두 통과했습니다. Unity 시험은 6000.3과 6000.7에서 돌렸습니다.

## 들어 있지 않은 것

- 광고 SDK 연동
- 저장 암호화와 조작 방지 (검사값은 깨진 파일을 찾는 용도입니다)
- 클라우드 저장, 서버 검증
- 앱이 광고 도중에 종료됐을 때의 보상 복구

## 더 보기

- [이름과 코드 규칙](CONVENTIONS.md)
- [위 움직이는 그림의 소스](Documentation~/demo)
- [변경 기록](CHANGELOG.md)
- [시험 돌리기](Documentation~/testing.md)
- [MIT 라이선스](LICENSE.md)
