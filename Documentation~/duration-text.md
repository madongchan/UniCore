[← UniCore](../README.md)

# 남은 시간 글자 (DurationText)

`namespace UniCore.Formatting`. 초를 "1:05"나 "2일 3시간"으로 만듭니다. 모든 플랫폼에서 씁니다.

```csharp
using UniCore.Formatting;

DurationText.FormatClock(3723);                              // "1:02:03"
DurationText.FormatClock(0.4);                               // "0:01"
DurationText.FormatLargest(183600, DurationWords.Korean);    // "2일 3시간"

var english = new DurationWords("d", "h", "m", "s");
DurationText.FormatLargest(90, english);                     // "1m 30s"
```

## 자주 하는 실수

- 남은 시간용입니다. 올림하므로 지난 시간(기록, 경과)을 보여 주면 1초 크게 보일 수 있습니다.
- 부를 때마다 문자열을 새로 만듭니다. 매 프레임 부르지 말고 `Math.Ceiling(남은 초)`가 바뀔 때만 부릅니다.

## 동작과 한계

- 마지막으로 보여 주는 단위에서 올림합니다. 1시간 59분 30초를 두 단위로 쓰면 "2시간"입니다.
- 음수는 0입니다. NaN, 무한대, `TimeSpan`보다 긴 값은 예외입니다.
- 언어에 따른 복수형(1 day, 2 days)은 다루지 않습니다.
