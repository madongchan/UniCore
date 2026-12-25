# UniCore

**게임을 만들 때마다 다시 짜던 코드를, 한 번 제대로 만들어 가져다 쓰는 Unity 라이브러리**

A Unity library for the code you keep rewriting in every game: build it properly once, then reuse it. (Docs are in Korean.)

![Unity 6000.3 이상](https://img.shields.io/badge/Unity-6000.3%2B-222222?logo=unity) ![버전 0.3.1](https://img.shields.io/badge/version-0.3.1-2f6fde) [![MIT 라이선스](https://img.shields.io/badge/license-MIT-2e8b57)](LICENSE.md)

![PressButton을 두 번 눌러 한 번만 실행되고, PopupStack이 팝업 두 개를 열었다가 하나씩 닫고, SpriteClipPlayer가 도트 고양이를 걷고 뛰게 하는 움직이는 그림](Documentation~/images/demo.gif)

저장, 시간, 화면, UI, 소리처럼 장르와 플랫폼에 상관없이 다시 만들게 되는 부분을 담았습니다. 프레임워크가 아니므로 게임 구조를 정하지 않습니다. 필요한 것만 골라 씁니다.

## 기능

### 공통

모든 Unity 게임에서 씁니다.

**저장과 시간**

- [저장 `SaveStore`](Documentation~/save.md): 저장 파일이 깨져 진행 상황을 잃는 일을 백업 복구로 줄입니다. 지우기, 클라우드용 내보내기와 가져오기도 합니다. WebGL은 [설정이 더 필요합니다](Documentation~/save.md#webgl).
- [재사용 대기 시간 `Cooldown`](Documentation~/cooldown.md): 남은 시간과 버튼 진행률을 한곳에서 계산합니다.
- [차는 값 `RefillTimer`](Documentation~/refill-timer.md): 하트처럼 시간이 지나면 차는 값을, 앱을 꺼 둔 동안까지 계산합니다.
- [꺼 둔 시간 `OfflineTimer`](Documentation~/offline-timer.md): 기기 시간을 뒤로 돌려 음수 시간이 나오는 일을 막습니다.

**글자와 규칙**

- [남은 시간 글자 `DurationText`](Documentation~/duration-text.md): 초를 `1:02:03`이나 `1일 2시간`으로 씁니다.
- [큰 수 `AmountText`](Documentation~/amount-text.md): 큰 수를 `1.2만`, `1.2K`처럼 줄여 씁니다.
- [조사 `KoreanParticle`](Documentation~/korean-particle.md): 이름에 따라 "당근을", "해바라기씨를"처럼 조사를 붙입니다.
- [알림 점 `RedDotTree`](Documentation~/red-dot.md): 안쪽 화면의 알림 수를 바깥 버튼까지 합산합니다.
- [가중치 뽑기 `WeightedPicker`](Documentation~/weighted-picker.md): 확률이 다른 항목에서 하나를 뽑고 확률을 알려 줍니다.

**화면과 동작**

- [도트 화면 `PixelGrid`](Documentation~/pixel-grid.md): 도트 칸 크기가 제각각으로 보이는 일을 정수 배율로 막습니다.
- [스프라이트 동작 `SpriteClipPlayer`](Documentation~/sprite-clip.md): 동작을 이름으로 부르고, 한 번짜리 동작이 끝난 때를 알려 줍니다.
- [화면 덮기 `ScreenTransition`](Documentation~/screen-transition.md): 화면을 덮은 뒤 씬을 부르고, 그동안 입력을 막습니다.

**UI**

- [팝업 `PopupStack`](Documentation~/popup.md): 겹친 팝업이 뒤로 가기(Android 뒤로, PC의 Esc, 게임패드 B)에 엉뚱한 순서로 닫히는 일을 막습니다. 확인과 취소 결과를 `await`로 받습니다.
- [누름 버튼 `PressButton`](Documentation~/press-button.md): 연달아 눌러 구매가 두 번 되는 일을 막습니다.
- [입력 막기 `InputBlocker`](Documentation~/input-blocker.md): 여러 곳에서 겹쳐 막아도 모두 풀 때까지 막혀 있습니다.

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
| Unity Editor (Windows, 6000.3.19f1과 6000.7.1f1) | EditMode 793개, PlayMode 175개 통과. 샘플은 두 버전에서 눌러 보는 시험을 통과했습니다 |
| Windows 플레이어 (6000.7.1f1, Mono) | PlayMode 170개 통과(Editor에서만 도는 5개 제외). IL2CPP는 확인하지 않았습니다 |
| Android | 0.2.0에서 가상 기기로 보상형 광고만 확인했습니다(OpenGL ES, 시험용 광고, 보상 한 번 지급). 0.3.0과 실제 폰은 확인하지 않았습니다 |
| macOS, Linux, iOS, WebGL, 콘솔 | 확인하지 않았습니다 |

코드에 플랫폼별 분기는 없습니다. 콘솔은 저장 방식이 따로 있는 경우가 많으므로 `SaveStore`를 쓰기 전에 그 플랫폼의 규정을 확인해야 합니다.

## 설치

Unity 6000.3 이상이 필요합니다. Package Manager에서 **Add package from git URL**을 고르고 아래 주소를 넣습니다.

```
https://github.com/madongchan/UniCore.git#v0.3.1
```

asmdef를 쓰는 게임은 `UniCore`와 `UniCore.Unity`를 참조에 더합니다.

`Packages/manifest.json`에 직접 적어도 됩니다.

```json
"com.madongchan.unicore": "https://github.com/madongchan/UniCore.git#v0.3.1"
```

버전은 git 태그(`v0.3.1`)로 구분합니다. 새 버전을 쓰려면 주소 끝 태그를 바꿉니다. 태그를 바꾸기 전에는 게임에 변화가 없습니다.

## 샘플

Package Manager에서 **UniCore > Samples > 메인 화면**을 **Import**하고 `MainScreen` 씬을 열어 Play를 누릅니다. 차는 하트, 선물과 알림 점, 상점과 확인 팝업, 저장, 화면 덮기를 마우스, 터치, 게임패드로 눌러 볼 수 있습니다. 그림 파일 없이 Unity 내장 리소스만 쓰고, Input Manager와 Input System 어느 설정에서도 동작합니다.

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
        _store = SaveStores.Create<GameData>("game.sav");
        SaveLoadStatus status = _store.Load();
        // 결과를 보기 전에 맡깁니다. 읽지 못한 저장은 쓰지 않고, TryDelete로 지운 뒤에는 다시 씁니다.
        gameObject.AddComponent<SaveRunner>().Add(_store);
        if (status == SaveLoadStatus.TooNew || status == SaveLoadStatus.Unreadable)
        {
            // 파일은 멀쩡하지만 읽지 못해 저장하지 않습니다. 업데이트를 안내하거나 원인을 고쳐야 합니다.
            Debug.LogWarning("저장을 읽지 못함: " + status);
        }
    }

    public void AddGold(int amount)
    {
        _store.Data.gold += amount;
        _store.MarkDirty();
    }

    // 처음부터 다시 하기. 되돌릴 수 없고 더 새 버전의 저장도 지우므로, 플레이어에게 확인받은 뒤에만 부릅니다.
    // 지우지 못하면 false입니다.
    public bool TryResetSave() => _store.TryDelete();
}
```

팝업과 누름 버튼: Canvas에 `PopupStack`을, 꺼 둔 팝업 오브젝트에 `Popup`을, 여는 버튼에 `PressButton`을 붙이고 Inspector에서 `Lobby`에 연결합니다. 라이브러리는 입력을 읽지 않으므로 `Back()`은 뒤로 가기를 받은 게임의 입력 코드가 부릅니다(샘플의 [`SampleInput.cs`](Samples~/MainScreen/SampleInput.cs) 참고). `ScreenTransition`이 화면을 덮는 동안에는 부르지 않습니다.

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
- 저장, 광고 결과, 시간, 도트 배율, 알림 점, 뽑기, 글자 만들기의 계산(`Runtime/Core`)은 `UnityEngine` 없이 컴파일됩니다.
- 0.3.1에서 .NET 시험 695개, Unity EditMode 793개, PlayMode 175개가 모두 통과했습니다. Unity 시험은 6000.3과 6000.7에서 돌렸습니다.

## 들어 있지 않은 것

- 광고 SDK (붙이는 부모 클래스 `RewardedAdBehaviour`만 있습니다)
- 저장 암호화와 조작 방지 (검사값은 깨진 파일을 찾는 용도입니다)
- 클라우드 서비스 연동(`Export`, `TryImport`로 바이트만 주고받습니다), 서버 검증
- 앱이 광고 도중에 종료됐을 때의 보상 복구

## 더 보기

- [이름과 코드 규칙](CONVENTIONS.md)
- [위 움직이는 그림의 소스](Documentation~/demo)
- [변경 기록](CHANGELOG.md)
- [시험 돌리기](Documentation~/testing.md)
- [MIT 라이선스](LICENSE.md)
