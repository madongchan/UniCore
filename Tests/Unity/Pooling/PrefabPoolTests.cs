using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCore.Pooling
{
    public class PrefabPoolTests
    {
        private Transform _prefab;
        private Transform _parent;

        [SetUp]
        public void SetUp()
        {
            _prefab = new GameObject("Prefab").transform;
            _parent = new GameObject("Parent").transform;
        }

        [TearDown]
        public void TearDown()
        {
            if (_prefab != null)
            {
                UnityEngine.Object.DestroyImmediate(_prefab.gameObject);
            }

            if (_parent != null)
            {
                UnityEngine.Object.DestroyImmediate(_parent.gameObject);
            }
        }

        [Test]
        public void Constructor_BadArguments_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new PrefabPool<Transform>(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PrefabPool<Transform>(_prefab, null, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PrefabPool<Transform>(_prefab, null, 0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PrefabPool<Transform>(_prefab, null, 3, 2));
        }

        [Test]
        public void Prewarm_CreatesInactiveUnderParent()
        {
            var pool = new PrefabPool<Transform>(_prefab, _parent, 3);

            Assert.AreEqual(3, pool.InactiveCount);
            Assert.AreEqual(0, pool.ActiveCount);
            Assert.AreEqual(3, _parent.childCount);
            Assert.IsFalse(_parent.GetChild(0).gameObject.activeSelf);
        }

        [Test]
        public void Get_AfterReturn_ReusesActiveObject()
        {
            var pool = new PrefabPool<Transform>(_prefab, _parent);
            Transform first = pool.Get();
            pool.Return(first);
            Assert.IsFalse(first.gameObject.activeSelf);

            Transform second = pool.Get();

            Assert.AreSame(first, second);
            Assert.IsTrue(second.gameObject.activeSelf);
            Assert.AreEqual(1, pool.ActiveCount);
            Assert.AreEqual(0, pool.InactiveCount);
        }

        [Test]
        public void Return_TwiceOrForeign_Throws()
        {
            var pool = new PrefabPool<Transform>(_prefab, _parent);
            Transform item = pool.Get();
            pool.Return(item);

            Assert.Throws<InvalidOperationException>(() => pool.Return(item));
            Assert.Throws<InvalidOperationException>(() => pool.Return(_prefab));
            Assert.Throws<ArgumentNullException>(() => pool.Return(null));
        }

        [UnityTest]
        public IEnumerator Return_OverMaxInactive_Destroys()
        {
            var pool = new PrefabPool<Transform>(_prefab, _parent, 0, 1);
            Transform a = pool.Get();
            Transform b = pool.Get();

            pool.Return(a);
            pool.Return(b);
            // 플레이 중의 Destroy는 프레임 끝에 일어납니다.
            yield return null;

            Assert.AreEqual(1, pool.InactiveCount);
            Assert.IsTrue(b == null);
        }

        [Test]
        public void DestroyedOutside_SkippedAndCountsFixed()
        {
            var pool = new PrefabPool<Transform>(_prefab, _parent, 2);
            Transform active = pool.Get();
            Transform idle = _parent.GetChild(0) == active ? _parent.GetChild(1) : _parent.GetChild(0);
            UnityEngine.Object.DestroyImmediate(idle.gameObject);

            Assert.AreEqual(0, pool.InactiveCount);
            UnityEngine.Object.DestroyImmediate(active.gameObject);
            Assert.AreEqual(0, pool.ActiveCount);
            Assert.DoesNotThrow(() => pool.Return(active));
            Assert.IsTrue(pool.Get() != null);
        }

        [Test]
        public void Get_InactiveDestroyed_ReturnsNewObject()
        {
            var pool = new PrefabPool<Transform>(_prefab, _parent, 1);
            UnityEngine.Object.DestroyImmediate(_parent.GetChild(0).gameObject);

            Transform item = pool.Get();

            Assert.IsTrue(item != null);
            Assert.AreEqual(1, pool.ActiveCount);
        }

        [Test]
        public void ParentDestroyed_GetStillWorks()
        {
            var pool = new PrefabPool<Transform>(_prefab, _parent, 1);
            UnityEngine.Object.DestroyImmediate(_parent.gameObject);

            Transform item = pool.Get();

            Assert.IsTrue(item != null);
            pool.Dispose();
        }

        [UnityTest]
        public IEnumerator Clear_DestroysInactiveOnly()
        {
            var pool = new PrefabPool<Transform>(_prefab, _parent, 2);
            Transform active = pool.Get();

            pool.Clear();
            yield return null;

            Assert.AreEqual(0, pool.InactiveCount);
            Assert.AreEqual(1, pool.ActiveCount);
            Assert.AreEqual(1, _parent.childCount);
            Assert.IsTrue(active != null);
        }

        [UnityTest]
        public IEnumerator Dispose_DestroysAll_LaterGetThrows()
        {
            var pool = new PrefabPool<Transform>(_prefab, _parent, 2);
            Transform active = pool.Get();

            pool.Dispose();
            pool.Dispose();
            yield return null;

            Assert.AreEqual(0, _parent.childCount);
            Assert.AreEqual(0, pool.ActiveCount);
            Assert.AreEqual(0, pool.InactiveCount);
            Assert.Throws<ObjectDisposedException>(() => pool.Get());
            Assert.DoesNotThrow(() => pool.Return(active));
        }
    }
}
