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
        public void BeforeFlush_ChangeIsSavedByTheSamePause()
        {
            WithRealStore((store, path) =>
            {
                _runner.BeforeFlush += () =>
                {
                    store.Data.Value = 5;
                    store.MarkDirty();
                };
                _runner.OnApplicationPause(true);
                Assert.That(System.IO.File.ReadAllText(path), Does.Contain("\"Value\":5"));
            });
        }

        [Test]
        public void BeforeFlush_OneThrowing_OthersRunAndStoresFlush()
        {
            int calls = 0;
            Action bad = () => throw new InvalidOperationException("before");
            _runner.BeforeFlush += bad;
            _runner.BeforeFlush += () => calls++;
            LogAssert.Expect(LogType.Exception, new Regex("before"));
            _runner.OnApplicationPause(true);
            Assert.That(calls, NUnit.Framework.Is.EqualTo(1));
            Assert.That(_store.Flushes, NUnit.Framework.Is.EqualTo(1));
            _runner.BeforeFlush -= bad;
        }

        [Test]
        public void Remove_FlushesOnceAndStopsTicking()
        {
            Assert.That(_runner.Remove(_store), NUnit.Framework.Is.True);
            Assert.That(_store.Flushes, NUnit.Framework.Is.EqualTo(1));
            _runner.Update();
            _runner.OnApplicationPause(true);
            Assert.That(_store.Ticks, NUnit.Framework.Is.EqualTo(0));
            Assert.That(_store.Flushes, NUnit.Framework.Is.EqualTo(1));
            Assert.That(_runner.Remove(_store), NUnit.Framework.Is.False);
        }

        [Test]
        public void RemoveDuringUpdate_DoesNotBreakTheLoop()
        {
            var other = new FakeStore { OnTick = () => _runner.Remove(_store) };
            _runner.Add(other);
            _runner.Update();
            _runner.Update();
            Assert.That(other.Ticks, NUnit.Framework.Is.EqualTo(2));
        }

        private void WithRealStore(Action<SaveStore<Box>, string> test)
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "unicore-" + Guid.NewGuid().ToString("N"));
            var store = new SaveStore<Box>(new SaveOptions<Box>
            {
                Folder = folder,
                FileName = "game.sav",
                Version = 1,
                Serializer = new JsonUtilitySerializer<Box>(),
                CreateDefault = () => new Box()
            });
            try
            {
                store.Load();
                _runner.Add(store);
                test(store, System.IO.Path.Combine(folder, "game.sav"));
            }
            finally
            {
                _runner.Remove(store);
                if (System.IO.Directory.Exists(folder))
                {
                    System.IO.Directory.Delete(folder, true);
                }
            }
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
