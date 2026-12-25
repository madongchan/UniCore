# 변경 기록

## 0.3.0

### 추가

- `SaveStore.LoadError`: 저장을 백업으로 살렸거나 잃었을 때의 원인
- `SpriteClipPlayer.Play(name, isRestart)`: 재생 중인 동작을 처음부터 다시 재생
- `Popup`의 First Selected: 게임패드와 키보드의 선택을 팝업으로 옮기고, 닫으면 되돌림
- Inspector 항목 설명

### 고침

- 부모가 숨겨진 동안 끈 팝업을 다른 스택에서 열 수 있음
- `OnTaken`에서 돌려준 뒤 예외가 나도 다음 `Get`이 정상
- Editor 밖에서도 맞는 오브젝트 풀 시험

### 바뀐 동작

- `PressButton`이 키보드와 게임패드의 Submit에도 작아졌다가 돌아옴
- `SaveRunner`가 쓰기 실패를 Console에 예외로 남김(성공할 때까지 한 번). 실패를 일부러 만드는 게임 시험은 이 로그를 받음
- `SafeArea`를 Inspector에서 붙이거나 Reset하면 오프셋이 0이 됨
- `SoundSettings`의 빈 새 항목은 음량이 1, `SpriteClipSet`의 빈 새 동작은 초당 프레임 수가 12
- `OnTaken`에서 `Return`한 뒤 예외가 나면 오브젝트가 실제로 풀에 돌아감
- 다른 스택에 남아 있던 꺼진 팝업은 `Open`할 때 그 스택에서 빠지고 `Closed`가 옴
- 스프라이트 동작의 예외와 오류 문구가 한국어로 바뀜
- 없는 소리, 동작 이름의 예외에 있는 이름 목록이 붙음
- `_firstSelected`라는 직렬화 필드를 직접 둔 `Popup` 하위 클래스는 이름이 겹침

### 문서

- 공개 항목의 XML 설명 보강
- 저장, 대기 시간, 꺼 둔 시간, 보상형 광고의 주의점
- 팝업, 누름 버튼, 오브젝트 풀, 소리, 스프라이트 동작, 안전 영역의 실제 게임에서의 주의점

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
