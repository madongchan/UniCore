# UniCore 규칙

## 이름

| 대상 | 규칙 | 예 |
|---|---|---|
| namespace와 폴더 | `UniCore.기능`. 폴더 이름도 같게 둔다 | `UniCore.Save` |
| 클래스, 메서드, 프로퍼티, 이벤트 | PascalCase | `SaveStore` |
| 인터페이스 | `I` 접두사 | `IRewardedAd` |
| private, protected 필드 | `_camelCase` | `_deadline` |
| 코드로 넘기는 설정 | `Options` 접미사 | `SaveOptions` |
| 에디터에서 만드는 설정(ScriptableObject) | `Settings` 접미사. 데이터 묶음이면 `Set` | `SoundSettings`, `SpriteClipSet` |
| 매 프레임 돌려 주는 컴포넌트 | `Runner` 접미사 | `SaveRunner` |
| 시험용 가짜 | `Fake` 접두사 | `FakeRewardedAd` |
| 실패할 수 있는 메서드 | `Try` 접두사, `bool`을 돌려준다 | `TryShow` |
| 기다리는 메서드 | `Async` 접미사 | `LoadAsync` |
| 이벤트 | 끝난 일을 뜻하는 과거형 | `Settled` |
| 참, 거짓 | `Is`, `Has`, `Can` 접두사 | `IsReady` |
| 시간 값 | 단위를 붙인다 | `DelaySeconds` |
| 시험 | 클래스는 `대상Tests`, 메서드는 `상황_결과` | `CloseWithoutReward_SettlesClosed` |

- namespace와 폴더는 기능으로 나눕니다. 플랫폼으로 나누지 않고, 플랫폼이 달라도 이름을 바꾸거나 옮기지 않습니다. 기능 하나가 여러 플랫폼에서 쓰일 수 있습니다.
- 클래스 이름은 하는 일과 역할로 짓는다. `Uni` 접두사는 붙이지 않는다.
- `Manager`, `Helper`, `Util`, `Common`은 무슨 일을 하는지 보이지 않으므로 쓰지 않는다.
- namespace 마지막 이름은 Unity 클래스 이름과 겹치지 않게 한다. `UniCore.Time`을 만들면 라이브러리 안에서 `Time.deltaTime`이 컴파일되지 않는다. 그래서 `UniCore.Timing`을 쓴다.

## 코드

- `UniCore` 어셈블리에서는 `UnityEngine`을 쓰지 않는다. Unity가 필요한 코드만 `UniCore.Unity`에 둔다.
- 싱글턴과 바뀌는 static 값을 두지 않는다. 시각은 밖에서 받아 시험할 수 있게 한다.
- 매 프레임 도는 코드는 메모리를 새로 할당하지 않는다.
- 타입 하나에 파일 하나. 공개된 것에는 짧은 한국어 XML 설명을 단다. 다른 주석은 이유가 필요할 때만 쓴다.
- Unity 공식 패키지나 널리 쓰는 라이브러리가 이미 잘하는 기능은 만들지 않는다.
- 기능마다 자동 시험과 `Documentation~` 문서(컴파일되는 예제, 흔한 실수, 한계)를 함께 넣는다.
- `Samples~`를 고치면 `Dev~/check-samples.sh`로 돌려 본다.

## 기능이 지키는 약속

| 약속 | 이유 | 예 |
|---|---|---|
| 엔진이 없어도 되는 규칙은 `UniCore`에 두고, 시각과 난수는 매개변수로 받는다. Unity 코드는 잇기만 한다 | 하루 뒤의 일이나 뽑기 결과를 기다리지 않고 시험하기 위해 | `RefillTimer.TrySpend(ref state, 1, nowUtc)` |
| 게임 코드(처리기, 콜백)가 예외를 던져도 라이브러리 상태는 깨지지 않는다. 남은 일을 모두 마친 뒤 알리고, 처리기 하나가 다른 처리기를 막지 않는다 | 게임의 버그 하나가 저장이나 팝업을 망가진 채로 남기지 않게 | `RewardedAdSettlement.Settled` |
| 잘못 쓰면 바로 던지고 고치는 방법을 한국어로 알린다. 바깥에서 생긴 실패(디스크, 광고, 씬)는 결과나 이벤트로 알리고 조용히 넘기지 않는다 | 코드 실수는 만들 때 드러나야 하고, 바깥 실패는 게임이 대처해야 하므로 | `SaveStore.SaveFailed`, `ScreenTransition.TryLoadAsync` |
| 등록한 것은 해제할 수 있고, 씬에 사는 것은 없어질 때 스스로 정리한다 | 씬을 바꾼 뒤에 없어진 대상을 부르지 않게 | `RedDotTree.Watch`의 `IDisposable`, `PopupStack` |
| 아무 일도 없을 때는 프레임마다 할당하지 않는다. 호출할 때의 할당이 중요하면 문서에 적는다 | 모바일에서 GC 멈춤을 만들지 않게 | `PopupStack.OpenForResultAsync`의 설명 |
| 쉬는 기능은 `Update`에서 일하지 않는다 | 쓰지 않는 기능의 비용을 내지 않게 | `InputBlocker` |
| 바뀌는 static 값을 두지 않는다 | Play를 반복해도 지난 값이 남지 않고, 시험이 서로 영향을 주지 않게 | `PrefabPool<T>`를 게임이 만들어 가짐 |

## 플랫폼

- 어느 플랫폼에서 쓰는지는 문서와 클래스의 XML 설명에 적습니다. 따로 적지 않은 것은 공통입니다.
- 특정 플랫폼의 API를 직접 부르는 코드는 그 플랫폼으로 제한한 별도 어셈블리에 둡니다.
- 직접 실행해 보지 않은 플랫폼은 지원한다고 적지 않습니다.

## 버전

- 버전은 `v0.3.0`처럼 태그로 붙인다. 한 번 올린 태그는 옮기지 않는다.
- 공개된 이름을 바꾸거나 없애면 가운데 숫자를 올리고 CHANGELOG에 적는다. 옛 이름은 한 버전 동안 `[Obsolete]`로 남긴다.
