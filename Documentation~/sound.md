[← UniCore](../README.md)

# 소리 (SoundPlayer)

`namespace UniCore.Sound`. 배경음 바꾸기, 효과음, 음량을 다룹니다. 모든 플랫폼에서 씁니다. WebGL에서는 실행해 확인하지 않았습니다.

`Create > UniCore > Sound > Sound Settings`로 에셋을 만들고 이름, 클립, 음량, 동시 재생 수(0이면 제한 없음)를 적은 뒤 `SoundPlayer`에 넣습니다. 없는 이름을 부르면 있는 이름들을 알려 주는 예외가 납니다.

```csharp
using UniCore.Sound;
using UnityEngine;

public class Title : MonoBehaviour
{
    [SerializeField] private SoundPlayer _sound;

    private void Start()
    {
        _sound.MusicVolume = PlayerPrefs.GetFloat("music", 1f);
        _sound.EffectVolume = PlayerPrefs.GetFloat("effect", 1f);
        _sound.PlayMusic("title");
    }

    // 설정 화면의 Slider에 연결합니다.
    public void SetMusicVolume(float volume)
    {
        _sound.MusicVolume = volume;
        PlayerPrefs.SetFloat("music", volume);
    }

    public void OnTap()
    {
        _sound.PlayEffect("tap");
    }
}
```

## AudioMixer에 연결하기

`SoundPlayer`의 Effect Output, Music Output에 AudioMixer 그룹을 넣으면 효과음과 배경음이 그 그룹으로 나갑니다. 비우면 `AudioListener`로 바로 나갑니다. 처음 소리를 낼 때 적용하므로 실행 중에 바꿔 끼우지 않습니다. 스냅샷, 덕킹, 그룹 음량은 AudioMixer에서 다룹니다. 그룹 음량은 `MusicVolume`, `EffectVolume`과 곱해집니다.

## 주의

- 이어폰을 뽑는 등 출력 장치가 바뀌면(`AudioSettings.OnAudioConfigurationChanged`) 배경음은 처음부터 다시 틉니다. 줄어들던 곡은 다시 틀지 않고 끝냅니다. 그때 나던 효과음은 다시 내지 않습니다. 코드에서 `AudioClip.Create`로 만든 클립은 오디오를 다시 켠 뒤 재생되지 않으므로 새로 만들어야 합니다.
- 배경음의 `AudioSource`를 밖에서 멈췄으면 같은 이름으로 `PlayMusic`을 다시 불러 틉니다.
- 음량은 게임에서 저장합니다. 최종 음량은 항목 음량 × `MusicVolume` 또는 `EffectVolume`입니다.
- 효과음 자리(기본 8)가 다 차면 가장 오래된 소리를 바꿉니다.
- 한 프레임에 같은 효과음을 여러 번 부르면 겹쳐서 크게 들립니다. 동시 재생 수를 1로 두면 하나만 남습니다.
- `AudioListener.pause` 동안에는 효과음도 들리지 않습니다. 그동안 부른 효과음은 pause를 풀 때 들리므로, 일시정지 화면에서 소리가 필요하면 `AudioListener.pause` 대신 `timeScale`로 멈춥니다.
- `SoundPlayer`는 씬과 함께 없어집니다. 씬이 바뀌어도 배경음을 이으려면 게임에서 `DontDestroyOnLoad`를 쓰고, 씬마다 새로 생기지 않게 합니다.
- `SoundPlayer`가 꺼져 있으면 `PlayEffect`는 아무것도 하지 않습니다. `PlayMusic`, `StopMusic`은 곡 이름만 기억했다가 켜질 때 처음부터 틉니다.
- 배경음은 겹치며 넘어갑니다. 전환 중에 세 번째 곡을 틀면 둘 중 작게 들리던 곡이 바로 꺼집니다.

## 함께 보기

[누름 버튼](press-button.md)
