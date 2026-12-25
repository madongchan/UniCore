[← UniCore](../README.md)

# 도트 화면 크기 (PixelGrid)

`namespace UniCore.Layout`. 화면에 맞는 정수 배율을 고릅니다. 모든 플랫폼에서 씁니다.

```csharp
using UniCore.Layout;
using UnityEngine;

public class PixelCamera : MonoBehaviour
{
    [SerializeField] private Camera _camera;

    private void Start()
    {
        const float PixelsPerUnit = 16f;
        PixelGrid grid = PixelGrid.Fit(Screen.width, Screen.height, 180, 320);
        _camera.orthographicSize = Screen.height / (2f * grid.Scale * PixelsPerUnit);
        transform.position = new Vector3(PixelGrid.Snap(transform.position.x, PixelsPerUnit), transform.position.y, transform.position.z);
    }
}
```

`Scale`은 최소 크기가 들어가는 가장 큰 정수 배율이고 1보다 작아지지 않습니다. `Width`, `Height`는 화면 크기를 배율로 나눈 값(버림)입니다.

![같은 도트 그림을 2.5배와 2배로 키운 비교. 2.5배는 도트 칸의 크기가 제각각이고 3배는 모두 같다.](images/pixel-grid.png)

## 함께 보기

[안전 영역](safe-area.md) · [스프라이트 동작](sprite-clip.md)
