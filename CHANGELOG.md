# 변경 기록

## 0.3.1

### 고침

- 개발 빌드와 콘솔에 `Script error (ScreenTransition): Start() can not take parameters.` 에러가 뜨던 문제. 내부 메서드 이름 `Start`를 Unity가 자기 메시지로 읽었습니다. 이름을 `BeginRunAsync`로 바꿨습니다. 동작과 공개 API는 그대로입니다.

## 0.3.0

### 0.2.0에서 올라올 때

- `IRewardedAd`, `FakeRewardedAd`가 `UniCore` 어셈블리로 옮겨졌습니다. 네임스페이스는 그대로입니다. asmdef에서 `UniCore.Unity`만 참조했다면 `UniCore`를 더합니다.
- `ISaveStore`를 직접 구현했다면 `LastError` 속성을 더합니다.
- 저장을 읽은 결과에 `SaveLoadStatus.Unreadable`이 생겼습니다. `TooNew`만 확인하던 곳에서 함께 처리합니다. 파일은 멀쩡하지만 게임 코드(`Migrations`, `Deserialize`, `IsValid`)가 실패한 경우이며, 이때는 저장하지 않습니다.
- `PopupStack.Open`은 켜진 적이 없는 오브젝트의 스택이면 예외를 던집니다. 스택 오브젝트를 켠 뒤에 엽니다(꺼 둔 Canvas 아래에 두었다면 Canvas를 먼저 켭니다).
- `_firstSelected`라는 직렬화 필드를 직접 둔 `Popup` 하위 클래스는 이름이 겹치므로 바꿉니다.

### 추가

- 저장: 지우기 `TryDelete`, 데이터 바꾸기 `Replace`, 클라우드용 `Export`, `TryImport`, `TryPeek`, 결과 알림 `Saved`, `SaveFailed`, 원인 `LoadError`, `ImportError`, `SaveStores.Create`, `SaveRunner.BeforeFlush`, `Remove`
- 시간: 시간이 지나면 차는 값 `RefillTimer`, 저장한 ticks를 받는 `OfflineTimer.Measure`
- 규칙: 알림 점 `RedDotTree`, 남은 시간 글자 `DurationText`, 큰 수 줄여 쓰기 `AmountText`, 가중치 뽑기 `WeightedPicker`, 받침에 맞는 조사 `KoreanParticle`
- 팝업: First Selected(게임패드와 키보드의 선택), 닫기 애니메이션 `PlayCloseAsync`와 `IsClosing`, 확인 결과 `Confirm`, `OpenForResultAsync`
- 팝업: First Selected가 있는 팝업이 맨 위에 있으면 게임패드와 키보드의 선택이 밖으로 나가지 않음
- 화면: 입력 막기 `InputBlocker`, 화면을 덮고 씬을 부르는 `ScreenTransition`
- 광고: SDK를 붙일 때 상속하는 `RewardedAdBehaviour`
- 오브젝트 풀: `Get(position, rotation)`, `Prewarm`
- 소리: 효과음과 배경음의 AudioMixer 그룹
- 스프라이트 동작: `Play(name, isRestart)`
- Package Manager 샘플 "메인 화면"
- Inspector 항목 설명, 공개 항목의 XML 설명, 기능별 문서

### 바뀜

- First Selected가 있는 팝업이 열린 동안 코드로 선택을 팝업 밖에 옮기면 안으로 되돌립니다.
- 메뉴 이름을 맞췄습니다: `Safe Area`, `Sprite Clip Player`, `Create > UniCore > Sound > Sound Settings`, `Create > UniCore > Sprites > Sprite Clip Set`. `SaveRunner`는 `UniCore > Save > Save Runner`에 있습니다. 씬과 에셋은 그대로입니다.
- 잘못 썼을 때의 예외 문구가 고치는 방법을 담은 한국어로 바뀌었습니다.
- `PressButton`이 키보드와 게임패드의 Submit에도 작아졌다가 돌아옵니다.
- `SaveRunner`가 쓰기 실패를 Console에 예외로 남깁니다(성공할 때까지 한 번). 실패를 일부러 만드는 게임 시험은 이 로그를 받습니다.
- 실패한 쓰기는 1, 2, 4초로 간격을 늘려 최대 60초마다 다시 시도합니다.
- `SafeArea`를 Inspector에서 붙이거나 Reset하면 오프셋이 0이 됩니다.
- `SoundSettings`의 빈 새 항목은 음량이 1, `SpriteClipSet`의 빈 새 동작은 초당 프레임 수가 12입니다.
- 팝업의 가상 메서드와 처리기가 던진 예외는 Console에 남기고 `Open`, `Close` 밖으로 내보내지 않습니다.
- `PopupStack`이 없어지면 열려 있던 팝업에 `Closed`가 옵니다. 다른 스택에 남아 있던 꺼진 팝업은 `Open`할 때 그 스택에서 빠지고 `Closed`가 옵니다.
- `OnTaken`에서 예외가 나면 풀이 그 오브젝트를 없앱니다. 그 전에 `Return`했다면 돌려받습니다.
- `OnReturned`의 예외는 `Return`이 던지지 않고 Console에 남깁니다.
- 보상 없이 닫힌 광고는 대기 시간이 지난 뒤의 두 번째 `Tick`에서 `Closed`가 됩니다.
- `Settled` 처리기는 앞의 것이 예외를 던져도 모두 불립니다(둘 이상이면 `AggregateException`).
- 풀에 돌려준 `SpriteClipPlayer`는 `Current`가 null이 되고, 다시 꺼내면 시작 동작부터 재생합니다. 끝난 시작 동작은 껐다 켜도 다시 재생합니다.
- 스프라이트 동작의 예외와 오류 문구가 한국어로 바뀌었고, 없는 소리와 동작 이름의 예외에는 있는 이름 목록이 붙습니다.

### 고침

- 게임 코드 오류(`Migrations`, `Deserialize`, `IsValid`)가 멀쩡한 저장을 깨진 파일로 치우고 기본값으로 덮던 문제
- 파일 이름을 바꾸는 사이에 앱이 죽으면 가장 새 저장을 잃던 문제
- 실패하는 저장을 매초 되풀이하던 문제
- 시계를 뒤로 돌리면 `Cooldown`이 오래 막히던 문제
- 팝업 처리기가 예외를 던지면 다른 처리기와 `CloseAll`이 이어지지 않던 문제
- 부모가 숨겨진 동안 끈 팝업을 다른 스택에서 열 수 없던 문제
- `OnTaken`에서 돌려준 뒤 예외가 나면 다음 `Get`이 어긋나던 문제
- 출력 장치가 바뀌거나 AudioSource를 밖에서 멈춘 뒤 배경음이 조용한 채 남던 문제
- Editor 밖에서 맞지 않던 오브젝트 풀 시험

## 0.2.0

- 시간: `Cooldown`, `OfflineTimer`
- 화면: `PixelGrid`, `SafeArea`
- 스프라이트 동작: `SpriteClip`, `SpriteClipSet`, `SpriteClipPlayer`
- 오브젝트 풀: `PrefabPool<T>`, `IPoolable`
- UI: `Popup`, `PopupStack`, `PressButton`
- 소리: `SoundSettings`, `SoundPlayer`
- 이름과 코드 규칙 문서 `CONVENTIONS.md`
- Unity 기본 패키지 `com.unity.ugui`와 오디오 모듈이 필요합니다

## 0.1.0

- 안전한 저장: `SaveStore<T>`, `SaveRunner`, `JsonUtilitySerializer<T>`
- 보상형 광고 결과를 한 번만 확정: `RewardedAdSettlement`, `IRewardedAd`, `FakeRewardedAd`
