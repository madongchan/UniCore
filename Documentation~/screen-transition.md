[← UniCore](../README.md)

# 화면 전환 (ScreenTransition)

`namespace UniCore.Transition`. 화면을 덮고, 일을 하거나 씬을 부른 뒤 다시 엽니다. 모든 플랫폼에서 씁니다.

처음 씬의 최상위 빈 오브젝트에 **UniCore > Transition > Screen Transition**을 붙입니다. `InputBlocker`가 함께 붙고, 진행하는 동안 입력을 막습니다. 덮는 색은 인스펙터의 **Cover Color**입니다.

```csharp
using UniCore.Transition;
using UnityEngine;

public class Title : MonoBehaviour
{
    [SerializeField] private ScreenTransition _transition;

    private void Awake()
    {
        // 씬을 부를 때는 반드시 남겨 둡니다. 처음 씬으로 돌아오면 하나 더 생기므로 한 번만 지나가는 씬에 두세요.
        DontDestroyOnLoad(_transition.gameObject);
    }

    public async void StartGame()
    {
        if (!await _transition.TryLoadAsync("Game"))
        {
            Debug.Log("지금은 넘어갈 수 없습니다.");
        }
    }

    public async void Restart()
    {
        await _transition.TryRunAsync(async () =>
        {
            await Awaitable.NextFrameAsync(); // 여기서 판을 다시 만듭니다.
        });
    }
}
```

`Title`은 씬을 부르면 없어집니다. `TryLoadAsync`를 기다린 뒤에 자신의 것을 쓰려면 `this != null`을 먼저 확인하세요.

## 결과

| 상황 | 결과 |
|---|---|
| 덮고, 일을 마치고, 다 열었음 | `true` |
| 이미 진행 중 | 아무것도 하지 않고 `false` |
| 빌드 목록에 없는 씬 | 덮지 않고 에러 로그와 `false` |
| `work`가 예외를 던짐 | 예외 로그를 남기고 연 뒤 `false` |
| 도중에 전환 오브젝트가 없어짐 | `false`. 덮개도 함께 없어집니다. `work` 중이었다면 `work`가 끝난 뒤에 옵니다 |

`work`가 `null`, 씬 이름이 빔, 페이드 시간이 음수, 오브젝트가 꺼짐, `DontDestroyOnLoad`가 아닌데 `TryLoadAsync`를 부름은 바로 예외입니다.

## 알아 둘 것

- 페이드는 `Time.timeScale`이 0이어도 진행합니다. 한 프레임에 최대 0.05초만 나아가서, 씬을 부른 뒤의 긴 프레임이 페이드를 건너뛰지 않습니다. 20 FPS보다 느리면 그만큼 오래 걸립니다.
- `work`가 끝나지 않으면 덮인 채 남습니다. 네트워크처럼 늦을 수 있는 일은 게임에서 시간 제한을 두세요.
- 씬은 하나만 띄우는 방식으로 부릅니다. 더해 부르기나 진행률 표시는 `TryRunAsync` 안에서 직접 합니다.
- 입력을 막는 범위와 한계는 [입력 막기](input-blocker.md)와 같습니다.
- 진행 중에 오브젝트를 끄면 덮개와 입력 막기가 꺼지고 일은 이어집니다.

부를 때마다 몇 가지 객체를 할당합니다. 쉬는 동안에는 프레임마다 하는 일이 없습니다.
