using System;
using NUnit.Framework;
using UnityEngine;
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
            _pool.Dispose();
            UnityEngine.Object.DestroyImmediate(_prefab.gameObject);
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

        [Test]
        public void GetAndReturn_AfterWarmUp_AllocateNothing()
        {
            _pool.Return(_pool.Get());
            TestDelegate cycle = () => _pool.Return(_pool.Get());
            cycle();

            Assert.That(cycle, Is.Not.AllocatingGCMemory());
        }
    }
}
