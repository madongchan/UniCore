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
    }
}
