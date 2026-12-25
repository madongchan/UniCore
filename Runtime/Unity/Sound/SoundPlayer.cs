using System;
using UnityEngine;
using UnityEngine.Audio;

namespace UniCore.Sound
{
    /// <summary>효과음과 배경음을 재생합니다. 음량 저장은 게임에서 합니다.</summary>
    [AddComponentMenu("UniCore/Sound/Sound Player")]
    public sealed class SoundPlayer : MonoBehaviour
    {
        private struct Voice
        {
            public AudioSource Source;
            public SoundEntry Entry;
            public long Order;
        }

        private struct Music
        {
            public AudioSource Source;
            public SoundEntry Entry;
            public float Level;
            public float Target;
            public float Speed;
        }

        [Tooltip("재생할 소리 목록. Create > UniCore > Sound > Sound Settings로 만듭니다.")]
        [SerializeField] private SoundSettings _settings;
        [Tooltip("효과음을 동시에 낼 수 있는 수. 처음 소리를 낼 때 만들고 그 뒤에는 바뀌지 않습니다.")]
        [SerializeField, Min(1)] private int _effectVoiceCount = 8;
        [Tooltip("효과음을 보낼 AudioMixer 그룹. 비우면 AudioListener로 바로 나갑니다. 처음 소리를 낼 때 적용합니다.")]
        [SerializeField] private AudioMixerGroup _effectOutput;
        [Tooltip("배경음을 보낼 AudioMixer 그룹. 비우면 AudioListener로 바로 나갑니다. 처음 소리를 낼 때 적용합니다.")]
        [SerializeField] private AudioMixerGroup _musicOutput;

        private readonly Music[] _music = new Music[2];
        private Voice[] _voices;
        private long _order;
        private float _startFadeSeconds;
        private float _musicVolume = 1f;
        private float _effectVolume = 1f;

        internal SoundSettings Settings
        {
            set => _settings = value;
        }

        internal int EffectVoiceCount
        {
            set => _effectVoiceCount = value;
        }

        internal AudioMixerGroup EffectOutput
        {
            set => _effectOutput = value;
        }

        /// <summary>배경음 음량 (0~1). 바로 적용됩니다.</summary>
        public float MusicVolume
        {
            get => _musicVolume;
            set
            {
                _musicVolume = Clamp(value);
                for (int i = 0; i < _music.Length; i++)
                {
                    Apply(i);
                }
            }
        }

        /// <summary>효과음 음량 (0~1). 바로 적용됩니다.</summary>
        public float EffectVolume
        {
            get => _effectVolume;
            set
            {
                _effectVolume = Clamp(value);
                if (_voices == null)
                {
                    return;
                }

                foreach (Voice voice in _voices)
                {
                    if (voice.Entry != null && voice.Source != null)
                    {
                        voice.Source.volume = voice.Entry.Volume * _effectVolume;
                    }
                }
            }
        }

        /// <summary>틀고 있거나, 꺼져 있는 동안이면 켜질 때 틀 배경음 이름. 없으면 null.</summary>
        public string CurrentMusic { get; private set; }

        /// <summary>효과음을 냅니다. 자리가 없으면 가장 오래된 소리를 바꿉니다. 꺼져 있으면 아무 일도 없습니다.</summary>
        public void PlayEffect(string name)
        {
            SoundEntry entry = Find(name);
            if (!isActiveAndEnabled)
            {
                return;
            }

            CreateSources();

            int free = -1;
            int oldest = 0;
            int oldestSame = -1;
            int sameCount = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!IsBusy(_voices[i]))
                {
                    free = i;
                    continue;
                }

                if (_voices[i].Order < _voices[oldest].Order)
                {
                    oldest = i;
                }

                if (_voices[i].Entry == entry)
                {
                    sameCount++;
                    if (oldestSame < 0 || _voices[i].Order < _voices[oldestSame].Order)
                    {
                        oldestSame = i;
                    }
                }
            }

            bool isOverLimit = entry.MaxSimultaneous > 0 && sameCount >= entry.MaxSimultaneous;
            int index = isOverLimit ? oldestSame : free >= 0 ? free : oldest;

            _voices[index].Entry = entry;
            _voices[index].Order = ++_order;
            AudioSource source = _voices[index].Source;
            source.Stop();
            source.clip = entry.Clip;
            source.volume = entry.Volume * _effectVolume;
            source.Play();
        }

        /// <summary>배경음을 바꿉니다. 같은 곡이면 그대로 두되 밖에서 멈췄으면 다시 틀고, 다르면 겹치며 넘어갑니다. 꺼져 있으면 켜질 때 틉니다.</summary>
        public void PlayMusic(string name, float fadeSeconds = 0.5f)
        {
            CheckFade(fadeSeconds);
            SoundEntry entry = Find(name);
            if (name == CurrentMusic)
            {
                // AudioListener.pause 동안에는 isPlaying이 false라 멈췄는지 알 수 없습니다.
                if (isActiveAndEnabled && !AudioListener.pause)
                {
                    PlayStoppedMusic();
                }

                return;
            }

            CurrentMusic = name;
            if (!isActiveAndEnabled)
            {
                _startFadeSeconds = fadeSeconds;
                return;
            }

            StartMusic(entry, fadeSeconds);
        }

        /// <summary>배경음을 서서히 끕니다.</summary>
        public void StopMusic(float fadeSeconds = 0.5f)
        {
            CheckFade(fadeSeconds);
            CurrentMusic = null;
            Fade(0, 0f, fadeSeconds);
            Fade(1, 0f, fadeSeconds);
        }

        private void OnEnable()
        {
            AudioSettings.OnAudioConfigurationChanged += RestoreAfterAudioReset;
            if (CurrentMusic != null)
            {
                StartMusic(Find(CurrentMusic), _startFadeSeconds);
            }
        }

        // 컴포넌트만 꺼도 소리가 멈추게 합니다. 배경음은 이름을 기억했다가 켜질 때 처음부터 틉니다.
        private void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= RestoreAfterAudioReset;
            _startFadeSeconds = 0f;
            if (_voices == null)
            {
                return;
            }

            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i].Entry = null;
                if (_voices[i].Source != null)
                {
                    _voices[i].Source.Stop();
                }
            }

            for (int i = 0; i < _music.Length; i++)
            {
                _music[i].Level = 0f;
                _music[i].Target = 0f;
                StopIfSilent(i);
            }
        }

        // 이어폰을 뽑는 등 출력 장치가 바뀌면 Unity가 모든 소리를 멈춥니다.
        private void RestoreAfterAudioReset(bool isDeviceChanged)
        {
            if (_voices == null)
            {
                return;
            }

            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i].Entry = null;
            }

            PlayStoppedMusic();
        }

        private void PlayStoppedMusic()
        {
            for (int i = 0; i < _music.Length; i++)
            {
                if (_music[i].Entry == null || _music[i].Source.isPlaying)
                {
                    continue;
                }

                if (_music[i].Target > 0f)
                {
                    _music[i].Source.Play();
                }
                else
                {
                    // 줄어들던 곡은 처음부터 되살리지 않고 끝냅니다.
                    _music[i].Level = 0f;
                    StopIfSilent(i);
                }
            }
        }

        private void StartMusic(SoundEntry entry, float fadeSeconds)
        {
            CreateSources();
            int next = IndexFor(entry);
            if (_music[next].Entry != entry)
            {
                _music[next].Entry = entry;
                _music[next].Level = 0f;
                _music[next].Source.Stop();
                _music[next].Source.clip = entry.Clip;
                _music[next].Source.volume = 0f;
                _music[next].Source.Play();
            }

            // 들리지 않던 곡을 먼저 끄고 새 곡을 올립니다.
            Fade(1 - next, 0f, fadeSeconds);
            Fade(next, 1f, fadeSeconds);
        }

        // AudioListener.pause 동안에는 isPlaying이 false라서, 멈추기 전까지 남아 있던 기록으로 판단합니다.
        private static bool IsBusy(in Voice voice)
        {
            return AudioListener.pause ? voice.Entry != null : voice.Source.isPlaying;
        }

        private void ForgetFinishedVoices()
        {
            if (_voices == null || AudioListener.pause)
            {
                return;
            }

            for (int i = 0; i < _voices.Length; i++)
            {
                if (_voices[i].Entry != null && !_voices[i].Source.isPlaying)
                {
                    _voices[i].Entry = null;
                }
            }
        }

        private void Update()
        {
            ForgetFinishedVoices();
            Tick(Time.unscaledDeltaTime);
        }

        internal void Tick(float deltaSeconds)
        {
            for (int i = 0; i < _music.Length; i++)
            {
                if (_music[i].Entry == null || _music[i].Level == _music[i].Target)
                {
                    continue;
                }

                _music[i].Level = Mathf.MoveTowards(_music[i].Level, _music[i].Target, _music[i].Speed * deltaSeconds);
                Apply(i);
                StopIfSilent(i);
            }
        }

        // 같은 곡이 아직 들리면 그 자리, 아니면 빈 자리, 둘 다 쓰는 중이면 더 작게 들리는 자리.
        private int IndexFor(SoundEntry entry)
        {
            for (int i = 0; i < _music.Length; i++)
            {
                if (_music[i].Entry == entry)
                {
                    return i;
                }
            }

            for (int i = 0; i < _music.Length; i++)
            {
                if (_music[i].Entry == null)
                {
                    return i;
                }
            }

            return _music[0].Level * _music[0].Entry.Volume <= _music[1].Level * _music[1].Entry.Volume ? 0 : 1;
        }

        private void Fade(int index, float target, float seconds)
        {
            if (_music[index].Entry == null)
            {
                return;
            }

            _music[index].Target = target;
            if (seconds > 0f)
            {
                _music[index].Speed = Mathf.Abs(target - _music[index].Level) / seconds;
            }
            else
            {
                _music[index].Level = target;
            }

            Apply(index);
            StopIfSilent(index);
        }

        private void Apply(int index)
        {
            if (_music[index].Entry != null && _music[index].Source != null)
            {
                _music[index].Source.volume = _music[index].Level * _music[index].Entry.Volume * _musicVolume;
            }
        }

        private void StopIfSilent(int index)
        {
            if (_music[index].Level > 0f || _music[index].Target > 0f)
            {
                return;
            }

            _music[index].Entry = null;
            if (_music[index].Source != null)
            {
                _music[index].Source.Stop();
                _music[index].Source.clip = null;
            }
        }

        private SoundEntry Find(string name)
        {
            if (_settings == null)
            {
                throw new InvalidOperationException($"'{this.name}'의 SoundPlayer에 SoundSettings가 없습니다.");
            }

            SoundEntry entry = _settings.Find(name);
            if (entry.Clip == null)
            {
                throw new InvalidOperationException($"'{_settings.name}' 에셋의 '{name}' 소리에 AudioClip이 없습니다.");
            }

            return entry;
        }

        // 다른 컴포넌트의 Awake에서 불러도 되도록 처음 쓸 때 만듭니다.
        private void CreateSources()
        {
            if (_voices != null)
            {
                return;
            }

            _voices = new Voice[Mathf.Max(1, _effectVoiceCount)];
            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i].Source = CreateSource(false, _effectOutput);
            }

            for (int i = 0; i < _music.Length; i++)
            {
                _music[i].Source = CreateSource(true, _musicOutput);
            }
        }

        private AudioSource CreateSource(bool isLoop, AudioMixerGroup output)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = isLoop;
            source.outputAudioMixerGroup = output;
            // 켜진 오브젝트에 붙이면 끝날 때까지 재생 중으로 보일 수 있습니다.
            source.Stop();
            return source;
        }

        private static void CheckFade(float fadeSeconds)
        {
            if (!(fadeSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(fadeSeconds), "페이드 시간은 0 이상의 초를 넣으세요.");
            }
        }

        private static float Clamp(float volume)
        {
            if (float.IsNaN(volume))
            {
                throw new ArgumentException("음량은 숫자여야 합니다.", nameof(volume));
            }

            return Mathf.Clamp01(volume);
        }
    }
}
