using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UniCore.Pooling
{
    public class PrefabPoolPlayTests
    {
        private PoolableProbe _prefab;
        private PrefabPool<PoolableProbe> _pool;

        [SetUp]
        public void SetUp()
        {
            _prefab = new GameObject("Prefab").AddComponent<PoolableProbe>();
            _pool = new PrefabPool<PoolableProbe>(_prefab);
        }

        [TearDown]
        public void TearDown()
        {
            PoolableProbe.WhenAnyEnabled = null;
            _pool.Dispose();
            UnityEngine.Object.DestroyImmediate(_prefab.gameObject);
        }

        [Test]
        public void GetAtPose_AppliedBeforeSwitchedOn_NewAndReused()
        {
            var position = new Vector3(3f, 4f, 5f);
            Quaternion rotation = Quaternion.Euler(0f, 90f, 0f);
            var seen = new List<Vector3>();
            PoolableProbe.WhenAnyEnabled = probe => seen.Add(probe.transform.position);

            PoolableProbe item = _pool.Get(position, rotation);
            Assert.That(Quaternion.Angle(item.transform.rotation, rotation), NUnit.Framework.Is.LessThan(0.1f));
            _pool.Return(item);
            Assert.AreSame(item, _pool.Get(-position, Quaternion.identity));

            CollectionAssert.AreEqual(new[] { position, -position }, seen);
            Assert.That(Quaternion.Angle(item.transform.rotation, Quaternion.identity), NUnit.Framework.Is.LessThan(0.1f));
        }

        [UnityTest]
        public IEnumerator OnTakenThrows_ObjectDestroyedAndPoolUsable()
        {
            PoolableProbe first = _pool.Get();
            _pool.Return(first);
            first.WhenTaken = () => throw new InvalidOperationException("taken");

            Assert.Throws<InvalidOperationException>(() => _pool.Get());

            Assert.AreEqual(0, _pool.ActiveCount);
            Assert.AreEqual(0, _pool.InactiveCount);
            yield return null;
            Assert.IsTrue(first == null);
            Assert.AreEqual(1, _pool.Get().Taken);
        }

        [Test]
        public void OnReturnedThrows_OthersStillCalledAndObjectKept()
        {
            _prefab.gameObject.AddComponent<PoolableProbe>();
            PoolableProbe item = _pool.Get();
            PoolableProbe[] probes = item.GetComponents<PoolableProbe>();
            probes[0].WhenReturned = () => throw new InvalidOperationException("returned");
            LogAssert.Expect(LogType.Exception, new Regex("returned"));

            _pool.Return(item);

            Assert.AreEqual(1, probes[1].Returned);
            Assert.AreEqual(1, _pool.InactiveCount);
        }

        [Test]
        public void Prewarm_AddsInactiveUpToMax()
        {
            using (var pool = new PrefabPool<PoolableProbe>(_prefab, null, 0, 5))
            {
                pool.Prewarm(2);
                Assert.AreEqual(2, pool.InactiveCount);

                pool.Prewarm(10);
                Assert.AreEqual(5, pool.InactiveCount);
                Assert.AreEqual(0, pool.ActiveCount);
                Assert.Throws<ArgumentOutOfRangeException>(() => pool.Prewarm(-1));
            }
        }

        [Test]
        public void GetAndReturn_NotifiesPoolable()
        {
            PoolableProbe item = _pool.Get();
            Assert.AreEqual(1, item.Taken);
            Assert.AreEqual(0, item.Returned);

            _pool.Return(item);

            Assert.AreEqual(1, item.Returned);
        }

        [Test]
        public void Prewarm_DoesNotNotify()
        {
            using (var pool = new PrefabPool<PoolableProbe>(_prefab, null, 1))
            {
                PoolableProbe item = pool.Get();

                Assert.AreEqual(1, item.Taken);
                Assert.AreEqual(0, item.Returned);
            }
        }

        [Test]
        public void GetInsideOnReturned_GivesAnotherObject()
        {
            PoolableProbe item = _pool.Get();
            PoolableProbe other = null;
            item.WhenReturned = () => other = _pool.Get();

            _pool.Return(item);

            Assert.AreNotSame(item, other);
            Assert.AreEqual(1, _pool.ActiveCount);
            Assert.AreEqual(1, _pool.InactiveCount);
        }

        [Test]
        public void ReturnInsideOnReturned_Throws()
        {
            PoolableProbe item = _pool.Get();
            item.WhenReturned = () => Assert.Throws<InvalidOperationException>(() => _pool.Return(item));

            _pool.Return(item);

            Assert.AreEqual(1, _pool.InactiveCount);
        }

        private void AssertReturnedDuringGet()
        {
            Assert.Throws<InvalidOperationException>(() => _pool.Get());
            Assert.AreEqual(0, _pool.ActiveCount);
            Assert.AreEqual(1, _pool.InactiveCount);
        }

        [Test]
        public void ReturnInsideOnTaken_GetThrows()
        {
            PoolableProbe item = _pool.Get();
            _pool.Return(item);
            item.WhenTaken = () => _pool.Return(item);

            AssertReturnedDuringGet();

            Assert.IsFalse(item.gameObject.activeSelf);
            item.WhenTaken = null;
            Assert.AreSame(item, _pool.Get());
        }

        [Test]
        public void ReturnInsideOnEnable_Reused_GetThrows()
        {
            PoolableProbe item = _pool.Get();
            _pool.Return(item);
            item.WhenEnabled = _pool.Return;

            AssertReturnedDuringGet();

            Assert.IsFalse(item.gameObject.activeSelf);
        }

        [Test]
        public void ReturnInsideOnEnable_NewObject_GetThrows()
        {
            PoolableProbe.WhenAnyEnabled = _pool.Return;

            AssertReturnedDuringGet();
        }

        [UnityTest]
        public IEnumerator ComponentDestroyed_GameObjectNotOrphaned()
        {
            PoolableProbe active = _pool.Get();
            PoolableProbe idle = _pool.Get();
            GameObject activeObject = active.gameObject;
            GameObject idleObject = idle.gameObject;
            _pool.Return(idle);
            UnityEngine.Object.DestroyImmediate(active);
            UnityEngine.Object.DestroyImmediate(idle);

            Assert.AreEqual(0, _pool.ActiveCount);
            Assert.AreEqual(0, _pool.InactiveCount);
            yield return null;
            Assert.IsTrue(activeObject == null);
            Assert.IsTrue(idleObject == null);
        }

        [Test]
        public void GetAndReturn_AfterWarmUp_AllocateNothing()
        {
            _pool.Return(_pool.Get());
            TestDelegate cycle = () => _pool.Return(_pool.Get());
            cycle();

            Assert.That(cycle, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void ReturnThenThrowInsideOnTaken_ReturnsAndNextGetWorks()
        {
            PoolableProbe item = _pool.Get();
            _pool.Return(item);
            item.WhenTaken = () =>
            {
                _pool.Return(item);
                throw new ApplicationException("boom");
            };

            Assert.Throws<ApplicationException>(() => _pool.Get());

            Assert.AreEqual(0, _pool.ActiveCount);
            Assert.AreEqual(1, _pool.InactiveCount);
            Assert.IsFalse(item.gameObject.activeSelf);
            item.WhenTaken = null;
            int taken = item.Taken;
            Assert.AreSame(item, _pool.Get());
            Assert.AreEqual(taken + 1, item.Taken);
        }
    }
}
