using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UniCore.Sound
{
    public class SoundPlayerTests
    {
        private SoundSettings _settings;
        private SoundPlayer _player;
        private readonly List<AudioClip> _clips = new List<AudioClip>();

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<SoundSettings>();
            Add("a");
            Add("b");
            Add("c");
            Add("d");
            Add("half", 0.5f);
            Add("limited", 1f, 2);
            _settings.Entries.Add(new SoundEntry { Name = "empty" });

            var item = new GameObject("Sound");
            item.SetActive(false);
            _player = item.AddComponent<SoundPlayer>();
            _player.Settings = _settings;
            _player.EffectVoiceCount = 3;
            item.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            AudioListener.pause = false;
            UnityEngine.Object.DestroyImmediate(_player.gameObject);
            UnityEngine.Object.DestroyImmediate(_settings);
            foreach (AudioClip clip in _clips)
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }

            _clips.Clear();
        }

        private void Add(string name, float volume = 1f, int max = 0)
        {
            AudioClip clip = AudioClip.Create(name, 44100 * 10, 1, 44100, false);
            _clips.Add(clip);
            _settings.Entries.Add(new SoundEntry { Name = name, Clip = clip, Volume = volume, MaxSimultaneous = max });
        }

        private string[] Playing(bool loop)
        {
            return _player.GetComponents<AudioSource>()
                .Where(source => source.loop == loop && source.isPlaying)
                .Select(source => source.clip.name)
                .OrderBy(name => name)
                .ToArray();
        }

        private AudioSource Source(string clipName)
        {
            return _player.GetComponents<AudioSource>()
                .Single(source => source.isPlaying && source.clip.name == clipName);
        }

        [Test]
        public void PlayEffect_AllBusy_ReplacesOldest()
        {
            _player.PlayEffect("a");
            _player.PlayEffect("b");
            _player.PlayEffect("c");
            _player.PlayEffect("d");

            CollectionAssert.AreEqual(new[] { "b", "c", "d" }, Playing(false));
        }

        [Test]
        public void PlayEffect_OverMaxSimultaneous_ReplacesSameSoundsOldest()
        {
            _player.PlayEffect("a");
            _player.PlayEffect("limited");
            _player.PlayEffect("limited");
            _player.PlayEffect("limited");

            CollectionAssert.AreEqual(new[] { "a", "limited", "limited" }, Playing(false));
        }

        [Test]
        public void Volumes_MultiplyClampAndApplyAtOnce()
        {
            _player.PlayEffect("half");
            _player.PlayMusic("half", 0f);

            _player.EffectVolume = 0.5f;
            _player.MusicVolume = 0.25f;

            var sources = _player.GetComponents<AudioSource>().Where(source => source.isPlaying).ToArray();
            Assert.AreEqual(0.25f, sources.Single(source => !source.loop).volume, 0.001f);
            Assert.AreEqual(0.125f, sources.Single(source => source.loop).volume, 0.001f);
            _player.EffectVolume = 2f;
            _player.MusicVolume = -1f;
            Assert.AreEqual(1f, _player.EffectVolume);
            Assert.AreEqual(0f, _player.MusicVolume);
            Assert.Throws<ArgumentException>(() => _player.MusicVolume = float.NaN);
        }

        [Test]
        public void BadArguments_Throw()
        {
            Assert.Throws<KeyNotFoundException>(() => _player.PlayEffect("nope"));
            Assert.Throws<InvalidOperationException>(() => _player.PlayEffect("empty"));
            Assert.Throws<ArgumentOutOfRangeException>(() => _player.PlayMusic("a", -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _player.StopMusic(float.NaN));
            _player.Settings = null;
            Assert.Throws<InvalidOperationException>(() => _player.PlayEffect("a"));
        }

        [Test]
        public void PlayMusic_CrossFades()
        {
            _player.PlayMusic("a", 0f);
            _player.PlayMusic("b", 1f);

            Assert.AreEqual("b", _player.CurrentMusic);
            _player.Tick(0.25f);
            Assert.AreEqual(0.75f, Source("a").volume, 0.001f);
            Assert.AreEqual(0.25f, Source("b").volume, 0.001f);

            _player.Tick(1f);
            CollectionAssert.AreEqual(new[] { "b" }, Playing(true));
            Assert.AreEqual(1f, Source("b").volume, 0.001f);
        }

        [Test]
        public void PlayMusic_SameAfterStoppedOutside_PlaysAgain()
        {
            _player.PlayMusic("a", 0f);
            Source("a").Stop();

            _player.PlayMusic("a", 0f);

            CollectionAssert.AreEqual(new[] { "a" }, Playing(true));
        }

        [UnityTest]
        public IEnumerator PlayMusic_SameWhilePaused_DoesNotRestart()
        {
            _player.PlayMusic("a", 0f);
            AudioSource source = Source("a");
            source.timeSamples = 44100 * 5;
            yield return null;
            AudioListener.pause = true;

            _player.PlayMusic("a", 0f);

            Assert.That(source.timeSamples, NUnit.Framework.Is.GreaterThanOrEqualTo(44100 * 5));
        }

#if UNITY_EDITOR
        // AudioClip.Create로 만든 클립은 오디오를 다시 켜면 재생할 수 없어, 게임처럼 가져온 파일로 확인합니다.
        [UnityTest]
        public IEnumerator AudioDeviceReset_MusicPlaysAgain()
        {
            const string path = "Assets/UniCoreSoundTest.wav";
            System.IO.File.WriteAllBytes(path, SilentWav(44100 * 10));
            UnityEditor.AssetDatabase.ImportAsset(path);
            try
            {
                var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                _settings.Entries.Add(new SoundEntry { Name = "file", Clip = clip });
                _player.PlayMusic("file", 0f);
                _player.PlayEffect("b");

                AudioSettings.Reset(AudioSettings.GetConfiguration());
                yield return null;
                yield return null;

                CollectionAssert.AreEqual(new[] { clip.name }, Playing(true));
                CollectionAssert.IsEmpty(Playing(false));
            }
            finally
            {
                UnityEditor.AssetDatabase.DeleteAsset(path);
            }
        }

        [UnityTest]
        public IEnumerator AudioDeviceReset_FadingOutMusicEnds([Values] bool isStop)
        {
            string[] paths = { "Assets/UniCoreFadeOut.wav", "Assets/UniCoreFadeIn.wav" };
            try
            {
                foreach (string path in paths)
                {
                    System.IO.File.WriteAllBytes(path, SilentWav(44100 * 10));
                    UnityEditor.AssetDatabase.ImportAsset(path);
                    var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    _settings.Entries.Add(new SoundEntry { Name = clip.name, Clip = clip });
                }

                _player.PlayMusic("UniCoreFadeOut", 0f);
                if (isStop)
                {
                    _player.StopMusic(30f);
                }
                else
                {
                    _player.PlayMusic("UniCoreFadeIn", 30f);
                }

                AudioSettings.Reset(AudioSettings.GetConfiguration());
                yield return null;

                string[] expected = isStop ? new string[0] : new[] { "UniCoreFadeIn" };
                CollectionAssert.AreEqual(expected, Playing(true));
            }
            finally
            {
                foreach (string path in paths)
                {
                    UnityEditor.AssetDatabase.DeleteAsset(path);
                }
            }
        }

        private static byte[] SilentWav(int samples)
        {
            var stream = new System.IO.MemoryStream();
            var writer = new System.IO.BinaryWriter(stream);
            writer.Write("RIFF".ToCharArray());
            writer.Write(36 + samples * 2);
            writer.Write("WAVEfmt ".ToCharArray());
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(44100);
            writer.Write(44100 * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data".ToCharArray());
            writer.Write(samples * 2);
            writer.Write(new byte[samples * 2]);
            return stream.ToArray();
        }
#endif

#if UNITY_EDITOR
        [Test]
        public void OutputGroups_AppliedToSources()
        {
            const string path = "Assets/UniCoreSoundTest.mixer";
            Type controller = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
            var mixer = (AudioMixer)controller.GetMethod("CreateMixerControllerAtPath").Invoke(null, new object[] { path });
            try
            {
                AudioMixerGroup group = mixer.FindMatchingGroups("Master")[0];
                _player.EffectOutput = group;

                _player.PlayEffect("a");
                _player.PlayMusic("b", 0f);

                Assert.AreSame(group, Source("a").outputAudioMixerGroup);
                Assert.IsNull(Source("b").outputAudioMixerGroup);
            }
            finally
            {
                UnityEditor.AssetDatabase.DeleteAsset(path);
            }
        }
#endif

        [Test]
        public void PlayMusic_Same_DoesNothing()
        {
            _player.PlayMusic("a", 1f);
            _player.Tick(0.5f);

            _player.PlayMusic("a", 0f);

            Assert.AreEqual(0.5f, Source("a").volume, 0.001f);
        }

        [Test]
        public void FadeInterrupted_ContinuesFromPresentVolume()
        {
            _player.PlayMusic("a", 0f);
            _player.PlayMusic("b", 1f);
            _player.Tick(0.25f);

            _player.PlayMusic("a", 1f);
            Assert.AreEqual(0.75f, Source("a").volume, 0.001f);
            Assert.AreEqual(0.25f, Source("b").volume, 0.001f);

            _player.StopMusic(1f);
            Assert.IsNull(_player.CurrentMusic);
            Assert.AreEqual(0.75f, Source("a").volume, 0.001f);
            _player.Tick(0.5f);
            Assert.AreEqual(0.375f, Source("a").volume, 0.001f);
            _player.Tick(0.6f);
            CollectionAssert.IsEmpty(Playing(true));
        }

        [Test]
        public void ThirdMusicDuringFade_ReplacesQuieterSource()
        {
            _player.PlayMusic("a", 0f);
            _player.PlayMusic("b", 1f);
            _player.Tick(0.25f);

            _player.PlayMusic("c", 1f);

            CollectionAssert.AreEqual(new[] { "a", "c" }, Playing(true));
            Assert.AreEqual(0.75f, Source("a").volume, 0.001f);
            Assert.AreEqual(0f, Source("c").volume, 0.001f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SilentMusicFadingOut_StopsAtOnce(bool stop)
        {
            _player.PlayMusic("a", 1f);

            if (stop)
            {
                _player.StopMusic(1f);
                CollectionAssert.IsEmpty(Playing(true));
            }
            else
            {
                _player.PlayMusic("b", 1f);
                CollectionAssert.AreEqual(new[] { "b" }, Playing(true));
            }
        }

        [Test]
        public void Disabled_RemembersMusicOnly_NoWarnings()
        {
            var logs = new List<string>();
            Application.LogCallback collect = (message, trace, type) => logs.Add(message);
            _player.PlayMusic("a", 0f);
            _player.gameObject.SetActive(false);
            Application.logMessageReceived += collect;
            try
            {
                _player.PlayEffect("b");
                _player.PlayMusic("c", 0f);
                _player.StopMusic(0f);
                _player.PlayMusic("d", 0f);
                Assert.AreEqual("d", _player.CurrentMusic);
                _player.gameObject.SetActive(true);
            }
            finally
            {
                Application.logMessageReceived -= collect;
            }

            CollectionAssert.IsEmpty(logs);
            CollectionAssert.AreEqual(new[] { "d" }, Playing(true));
            CollectionAssert.IsEmpty(Playing(false));
        }

        [Test]
        public void Disabled_StopMusic_StaysSilentOnEnable()
        {
            _player.PlayMusic("a", 0f);
            _player.enabled = false;
            CollectionAssert.IsEmpty(Playing(true));

            _player.StopMusic();
            _player.enabled = true;

            CollectionAssert.IsEmpty(Playing(true));
        }

        private string[] EffectClips()
        {
            return _player.GetComponents<AudioSource>()
                .Where(source => !source.loop && source.clip != null)
                .Select(source => source.clip.name)
                .OrderBy(name => name)
                .ToArray();
        }

        private IEnumerator PlayOverFrames(params string[] names)
        {
            foreach (string name in names)
            {
                _player.PlayEffect(name);
                yield return null;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ListenerPaused_StealsOldestAndKeepsLimit()
        {
            AudioListener.pause = true;

            yield return PlayOverFrames("a", "limited", "limited", "limited");
            CollectionAssert.AreEqual(new[] { "a", "limited", "limited" }, EffectClips());
            yield return PlayOverFrames("d", "c");

            CollectionAssert.AreEqual(new[] { "c", "d", "limited" }, EffectClips());
        }

        [UnityTest]
        public IEnumerator ListenerPaused_FinishedVoiceIsFree()
        {
            yield return PlayOverFrames("a", "b");
            _player.GetComponents<AudioSource>().Single(source => source.clip != null && source.clip.name == "b").Stop();
            yield return null;
            AudioListener.pause = true;

            yield return PlayOverFrames("c", "d");

            CollectionAssert.AreEqual(new[] { "a", "c", "d" }, EffectClips());
        }

        [Test]
        public void ReEnabled_MusicPlaysAgain()
        {
            _player.PlayMusic("a", 0f);

            _player.gameObject.SetActive(false);
            _player.gameObject.SetActive(true);

            CollectionAssert.AreEqual(new[] { "a" }, Playing(true));
        }

        [Test]
        public void Tick_AndPlayEffect_AllocateNothing()
        {
            _player.PlayMusic("a", 0f);
            _player.PlayMusic("b", 100f);
            _player.Tick(0.01f);
            _player.PlayEffect("a");
            TestDelegate tick = () => _player.Tick(0.01f);
            TestDelegate effect = () => _player.PlayEffect("a");
            tick();
            effect();

            Assert.That(tick, Is.Not.AllocatingGCMemory());
            Assert.That(effect, Is.Not.AllocatingGCMemory());
        }
    }
}
