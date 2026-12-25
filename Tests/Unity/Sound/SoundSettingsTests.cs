using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace UniCore.Sound
{
    public class SoundSettingsTests
    {
        private SoundSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<SoundSettings>();
            _settings.name = "GameSounds";
            _settings.Entries.Add(new SoundEntry { Name = "hit" });
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_settings);
        }

        [Test]
        public void Find_ReturnsEntry()
        {
            SoundEntry entry = _settings.Find("hit");

            Assert.AreSame(_settings.Entries[0], entry);
            Assert.AreEqual(1f, entry.Volume);
            Assert.AreEqual(0, entry.MaxSimultaneous);
        }

        [Test]
        public void Find_Missing_NamesSoundAndAsset()
        {
            var exception = Assert.Throws<KeyNotFoundException>(() => _settings.Find("boom"));

            StringAssert.Contains("boom", exception.Message);
            StringAssert.Contains("GameSounds", exception.Message);
            Assert.Throws<ArgumentException>(() => _settings.Find(null));
        }

        [Test]
        public void OnValidate_BlankEntry_GetsFullVolume_OthersKept()
        {
            var settings = ScriptableObject.CreateInstance<SoundSettings>();
            settings.Entries.Add(new SoundEntry { Volume = 0f });
            settings.Entries.Add(new SoundEntry { Name = "quiet", Volume = 0f });

            settings.OnValidate();

            Assert.AreEqual(1f, settings.Entries[0].Volume);
            Assert.AreEqual(0f, settings.Entries[1].Volume);
            UnityEngine.Object.DestroyImmediate(settings);
        }

        [Test]
        public void Find_UnknownName_ListsSoundNames()
        {
            var settings = ScriptableObject.CreateInstance<SoundSettings>();
            settings.Entries.Add(new SoundEntry { Name = "tap" });
            settings.Entries.Add(new SoundEntry { Name = "coin" });

            Assert.That(() => settings.Find("tpa"), Throws.TypeOf<System.Collections.Generic.KeyNotFoundException>().With.Message.Contains("tap, coin"));
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
