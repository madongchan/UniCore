using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UniCore.Save;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UniCore.Unity.Tests
{
    public class SaveRunnerTests
    {
        private GameObject _owner;
        private SaveRunner _runner;
        private FakeStore _store;

        [SetUp]
        public void SetUp()
        {
            _owner = new GameObject("SaveRunner");
            _runner = _owner.AddComponent<SaveRunner>();
            _store = new FakeStore();
            _runner.Add(_store);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_owner);
        }

        [Test]
        public void Update_TicksWithRealtime()
        {
            double before = Time.realtimeSinceStartupAsDouble;
            _runner.Update();
            Assert.That(_store.Ticks, NUnit.Framework.Is.EqualTo(1));
            Assert.That(_store.LastNow, NUnit.Framework.Is.InRange(before, Time.realtimeSinceStartupAsDouble));
        }

        [Test]
        public void PauseFocusQuitDestroy_Flush()
        {
            _runner.OnApplicationPause(false);
            _runner.OnApplicationFocus(true);
            Assert.That(_store.Flushes, NUnit.Framework.Is.EqualTo(0));
            _runner.OnApplicationPause(true);
            Assert.That(_store.Flushes, NUnit.Framework.Is.EqualTo(1));
            _runner.OnApplicationFocus(false);
            Assert.That(_store.Flushes, NUnit.Framework.Is.EqualTo(2));
            _runner.OnApplicationQuit();
            Assert.That(_store.Flushes, NUnit.Framework.Is.EqualTo(3));
            _runner.OnDestroy();
            Assert.That(_store.Flushes, NUnit.Framework.Is.EqualTo(4));
        }

        [Test]
        public void OneStoreThrowing_DoesNotStopOthers()
        {
            var last = new FakeStore();
            _store.Throw = true;
            _runner.Add(last);
            LogAssert.Expect(LogType.Exception, new Regex("tick"));
            _runner.Update();
            LogAssert.Expect(LogType.Exception, new Regex("flush"));
            _runner.OnApplicationPause(true);
            Assert.That(last.Ticks, NUnit.Framework.Is.EqualTo(1));
            Assert.That(last.Flushes, NUnit.Framework.Is.EqualTo(1));
            _store.Throw = false;
        }

        [Test]
        public void SameStoreTwice_TickedOnce()
        {
            _runner.Add(_store);
            _runner.Update();
            Assert.That(_store.Ticks, NUnit.Framework.Is.EqualTo(1));
            Assert.That(() => _runner.Add(null), Throws.InstanceOf<ArgumentNullException>());
        }

        [Test]
        public void FailingWrite_LoggedOnceUntilItRecovers()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "unicore-" + Guid.NewGuid().ToString("N"));
            bool valid = false;
            var store = new SaveStore<Box>(new SaveOptions<Box>
            {
                Folder = folder,
                FileName = "game.sav",
                Version = 1,
                Serializer = new JsonUtilitySerializer<Box>(),
                CreateDefault = () => new Box(),
                IsValid = _ => valid,
                DelaySeconds = 0
            });
            try
            {
                store.Load();
                _runner.Add(store);
                store.MarkDirty();
                LogAssert.Expect(LogType.Exception, new Regex("IsValid"));
                _runner.Update();
                _runner.OnApplicationPause(true);
                _runner.Update();
                LogAssert.NoUnexpectedReceived();

                valid = true;
                _runner.OnApplicationPause(true);
                _runner.Update();

                valid = false;
                store.MarkDirty();
                LogAssert.Expect(LogType.Exception, new Regex("IsValid"));
                _runner.OnApplicationPause(true);
                valid = true;
            }
            finally
            {
                if (System.IO.Directory.Exists(folder))
                {
                    System.IO.Directory.Delete(folder, true);
                }
            }
        }

        [Serializable]
        private class Box
        {
            public int Value;
        }

        [Test]
        public void Update_DoesNotAllocate()
        {
            _runner.Update();
            TestDelegate update = _runner.Update;
            Assert.That(update, Is.Not.AllocatingGCMemory());
        }
    }
}
