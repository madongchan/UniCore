[← UniCore](../README.md)

# 가중치 뽑기 (WeightedPicker)

`namespace UniCore.Picking`. 가중치에 비례하는 확률로 하나를 뽑습니다. 모든 플랫폼에서 씁니다.

```csharp
using System;
using UniCore.Picking;

public class Gacha
{
    private readonly Random _random = new Random();
    private readonly WeightedPicker<(string Name, double Weight)> _picker =
        new WeightedPicker<(string Name, double Weight)>(
            new[] { ("보통", 79.0), ("희귀", 20.0), ("전설", 1.0) },
            item => item.Weight);

    public string Draw() => _picker.Pick(_random).Name;

    public double LegendChance => _picker.GetChance(2); // 0.01
}
```

`Pick(double)`은 0 이상 1 미만의 값을 받습니다. 서버가 뽑은 값을 그대로 쓰거나 시험에서 결과를 고정할 때 씁니다.

## 자주 하는 실수

- 만든 뒤에 원본 목록이나 가중치를 바꿔도 반영되지 않습니다. 새로 만듭니다.
- `System.Random`은 결과를 예측할 수 있습니다. 돈이 걸린 뽑기는 서버에서 합니다.

## 동작과 한계

- 가중치 0인 항목은 나오지 않습니다. 음수, NaN, 무한대, 합이 0이면 만들 때 예외가 납니다.
- 뽑을 때 메모리를 할당하지 않습니다. 앞에서부터 찾으므로 항목이 수만 개면 느릴 수 있습니다.
- 뽑은 것을 빼는 방식(중복 없는 뽑기)은 없습니다.
