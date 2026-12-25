[← UniCore](../README.md)

# 조사 붙이기 (KoreanParticle)

`namespace UniCore.Formatting`. 이름에 맞는 조사를 붙여 "햄스터을(를)" 같은 글자를 없앱니다. 모든 플랫폼에서 씁니다.

```csharp
using UniCore.Formatting;

KoreanParticle.Attach("햄스터", ParticlePair.Object);      // "햄스터를"
KoreanParticle.Attach("서울", ParticlePair.Direction);     // "서울로"
KoreanParticle.Attach("검(+3)", ParticlePair.Subject);     // "검(+3)이"
KoreanParticle.Attach("Tom", ParticlePair.Topic);          // "Tom은(는)"
```

| 값 | 조사 |
|---|---|
| `Object` | 을, 를 |
| `Subject` | 이, 가 |
| `Topic` | 은, 는 |
| `And` | 과, 와 |
| `Direction` | 으로, 로 |

## 자주 하는 실수

- 영어 이름은 읽는 법을 알 수 없어 둘 다 씁니다. 한글 표기가 있으면 그 글자를 넣습니다.
- 낱말이 끝난 문장이 아니라 낱말만 넣습니다.

## 동작과 한계

- 숫자는 한자어("삼", "십", "만")로 읽습니다. "3개"의 "세"처럼 읽는 것은 다루지 않습니다.
- `%`는 "퍼센트"로 읽습니다. 그 밖의 기호와 단위(kg 등)는 둘 다 씁니다.
- 끝의 괄호, 따옴표, 문장 부호, 꾸밈 태그(`</color>`)는 건너뛰고 그 앞 글자를 읽습니다. "햄스터(암컷)"은 "암컷"을 읽습니다.
- 부를 때마다 문자열을 새로 만듭니다.
