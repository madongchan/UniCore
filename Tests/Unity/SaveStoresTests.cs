using System;
using System.IO;
using NUnit.Framework;
using UniCore.Save;
using UnityEngine;

namespace UniCore.Unity.Tests
{
    public class SaveStoresTests
    {
        private string _fileName;

        [SetUp]
        public void SetUp()
        {
            _fileName = "unicore-test-" + Guid.NewGuid().ToString("N") + ".sav";
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(Path.Combine(Application.persistentDataPath, _fileName));
        }

        [Test]
        public void Create_SavesUnderPersistentDataPath()
        {
            SaveStore<Box> store = SaveStores.Create<Box>(_fileName);
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.New));
            store.Data.Value = 3;
            store.MarkDirty();
            Assert.That(store.Flush(), Is.True);
            Assert.That(File.ReadAllText(Path.Combine(Application.persistentDataPath, _fileName)), Does.Contain("\"Value\":3"));
        }

        [Test]
        public void Create_CanChangeTheDefaults()
        {
            SaveStore<Box> store = SaveStores.Create<Box>(_fileName, options => options.CreateDefault = () => new Box { Value = 9 });
            store.Load();
            Assert.That(store.Data.Value, Is.EqualTo(9));
        }

        [Serializable]
        private class Box
        {
            public int Value;
        }
    }
}
