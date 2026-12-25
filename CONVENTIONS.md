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
- 기능마다 자동 시험과 README 예제를 함께 넣는다.

## 플랫폼

- 어느 플랫폼에서 쓰는지는 문서와 클래스의 XML 설명에 적습니다. 따로 적지 않은 것은 공통입니다.
- 특정 플랫폼의 API를 직접 부르는 코드는 그 플랫폼으로 제한한 별도 어셈블리에 둡니다.
- 직접 실행해 보지 않은 플랫폼은 지원한다고 적지 않습니다.

## 버전

- 버전은 `v0.2.0`처럼 태그로 붙인다. 한 번 올린 태그는 옮기지 않는다.
- 공개된 이름을 바꾸거나 없애면 가운데 숫자를 올리고 CHANGELOG에 적는다. 옛 이름은 한 버전 동안 `[Obsolete]`로 남긴다.
