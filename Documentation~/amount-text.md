[← UniCore](../README.md)

# 큰 수 줄여 쓰기 (AmountText)

`namespace UniCore.Formatting`. 재화를 "1.2만"이나 "3.4M"으로 줄여 씁니다. 모든 플랫폼에서 씁니다.

```csharp
using UniCore.Formatting;

AmountText.Format(12000, AmountUnits.Korean);        // "1.2만"
AmountText.Format(9999999, AmountUnits.Korean);      // "999.9만"
AmountText.Format(999999, AmountUnits.Metric);       // "999.9K"
AmountText.Format(12345, AmountUnits.Korean, 2);     // "1.23만"
AmountText.Format(-15999, AmountUnits.Korean);       // "-1.6만"
```

## 자주 하는 실수

- 가격도 버려서 씁니다. 19,999원짜리는 "1.9만"이 되어 19,000을 가진 사람에게 살 수 있어 보입니다. 가격은 전부 쓰거나 소수 자리를 늘립니다.
- 살 수 있는지는 글자가 아니라 원래 수로 비교합니다.
- 부를 때마다 결과 문자열 하나를 새로 만듭니다. 값이 바뀔 때만 부릅니다.

## 동작과 한계

- 늘 작은 쪽으로 버립니다. 음수는 더 작은 쪽(`-15999`는 "-1.6만")입니다.
- 단위는 하나만 씁니다("1억 2,345만"이 아니라 "1.2억").
- 정수 부분은 세 자리마다 쉼표를 넣습니다. 기기 언어 설정과 상관없이 소수점은 `.`입니다.
- 가장 큰 단위(경, T)를 넘으면 그 단위 앞의 숫자가 커집니다.
- 정수(`long` 범위)만 받습니다. `float`, `double` 값은 버릴지 올릴지 정해 `(long)Math.Floor(value)`처럼 바꿔 넣습니다.
