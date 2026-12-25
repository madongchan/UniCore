using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UniCore.Pooling
{
    /// <summary>프리팹을 미리 만들어 두고 다시 씁니다. 다 쓴 뒤에는 Dispose하세요.</summary>
    public sealed class PrefabPool<T> : IDisposable where T : Component
    {
        private sealed class Item
        {
            public T Instance;
            public GameObject GameObject;
            public IPoolable[] Poolables;
            public int ActiveIndex = -1;
        }

        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly int _maxInactiveCount;
        private readonly Dictionary<T, Item> _items = new Dictionary<T, Item>();
        private readonly List<Item> _active = new List<Item>();
        private readonly List<Item> _inactive = new List<Item>();
        private bool _isDisposed;

        public PrefabPool(T prefab, Transform parent = null, int prewarmCount = 0, int maxInactiveCount = 100)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            if (maxInactiveCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInactiveCount));
            }

            if (prewarmCount < 0 || prewarmCount > maxInactiveCount)
            {
                throw new ArgumentOutOfRangeException(nameof(prewarmCount), "0 이상 maxInactiveCount 이하여야 합니다.");
            }

            _prefab = prefab;
            _parent = parent;
            _maxInactiveCount = maxInactiveCount;
            for (int i = 0; i < prewarmCount; i++)
            {
                Item item = Create();
                item.GameObject.SetActive(false);
                _inactive.Add(item);
            }
        }

        /// <summary>꺼내 쓰고 있는 수.</summary>
        public int ActiveCount
        {
            get
            {
                PruneActive();
                return _active.Count;
            }
        }

        /// <summary>돌려받아 쉬고 있는 수.</summary>
        public int InactiveCount
        {
            get
            {
                for (int i = _inactive.Count - 1; i >= 0; i--)
                {
                    if (_inactive[i].Instance == null)
                    {
                        _items.Remove(_inactive[i].Instance);
                        _inactive.RemoveAt(i);
                    }
                }

                return _inactive.Count;
            }
        }

        /// <summary>켜진 오브젝트를 꺼냅니다.</summary>
        public T Get()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(PrefabPool<T>));
            }

            Item item = null;
            while (item == null && _inactive.Count > 0)
            {
                Item last = _inactive[_inactive.Count - 1];
                _inactive.RemoveAt(_inactive.Count - 1);
                if (last.Instance == null)
                {
                    _items.Remove(last.Instance);
                }
                else
                {
                    item = last;
                }
            }

            if (item == null)
            {
                PruneActive();
                item = Create();
            }

            item.ActiveIndex = _active.Count;
            _active.Add(item);
            item.GameObject.SetActive(true);
            for (int i = 0; i < item.Poolables.Length; i++)
            {
                if (IsAlive(item.Poolables[i]))
                {
                    item.Poolables[i].OnTaken();
                }
            }

            return item.Instance;
        }

        /// <summary>돌려줍니다. 두 번 돌려주거나 이 풀의 것이 아니면 InvalidOperationException.</summary>
        public void Return(T instance)
        {
            if ((object)instance == null)
            {
                throw new ArgumentNullException(nameof(instance));
            }

            if (_isDisposed)
            {
                return;
            }

            bool isKnown = _items.TryGetValue(instance, out Item item);
            if (instance == null)
            {
                if (isKnown)
                {
                    Forget(item);
                }

                return;
            }

            if (!isKnown || item.ActiveIndex < 0)
            {
                throw new InvalidOperationException($"'{instance.name}'은(는) 이 풀에서 꺼낸 상태가 아닙니다.");
            }

            RemoveActive(item);
            try
            {
                for (int i = 0; i < item.Poolables.Length; i++)
                {
                    if (IsAlive(item.Poolables[i]))
                    {
                        item.Poolables[i].OnReturned();
                    }
                }
            }
            finally
            {
                // 알림을 마친 뒤에 넣어야 OnReturned 안의 Get이 자기 자신을 받지 않습니다.
                Keep(item);
            }
        }

        /// <summary>쉬고 있는 오브젝트를 없앱니다.</summary>
        public void Clear()
        {
            PruneActive();
            while (_inactive.Count > 0)
            {
                Item item = _inactive[_inactive.Count - 1];
                _inactive.RemoveAt(_inactive.Count - 1);
                _items.Remove(item.Instance);
                Destroy(item.GameObject);
            }
        }

        /// <summary>꺼내 간 것까지 모두 없앱니다. 그 뒤 Get은 ObjectDisposedException.</summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            foreach (Item item in _items.Values)
            {
                Destroy(item.GameObject);
            }

            _items.Clear();
            _active.Clear();
            _inactive.Clear();
        }

        private Item Create()
        {
            if (_prefab == null)
            {
                throw new InvalidOperationException("풀의 프리팹이 없어졌습니다.");
            }

            T instance = Object.Instantiate(_prefab, _parent != null ? _parent : null);
            var item = new Item
            {
                Instance = instance,
                GameObject = instance.gameObject,
                Poolables = instance.GetComponents<IPoolable>()
            };
            _items.Add(instance, item);
            return item;
        }

        private void Keep(Item item)
        {
            // OnReturned 안에서 Dispose했으면 이미 없앴습니다.
            if (_isDisposed)
            {
                return;
            }

            if (item.Instance == null)
            {
                _items.Remove(item.Instance);
            }
            else if (_inactive.Count >= _maxInactiveCount)
            {
                _items.Remove(item.Instance);
                Destroy(item.GameObject);
            }
            else
            {
                item.GameObject.SetActive(false);
                _inactive.Add(item);
            }
        }

        private void Forget(Item item)
        {
            _items.Remove(item.Instance);
            if (item.ActiveIndex >= 0)
            {
                RemoveActive(item);
            }
            else
            {
                _inactive.Remove(item);
            }
        }

        private void RemoveActive(Item item)
        {
            Item last = _active[_active.Count - 1];
            _active[item.ActiveIndex] = last;
            last.ActiveIndex = item.ActiveIndex;
            _active.RemoveAt(_active.Count - 1);
            item.ActiveIndex = -1;
        }

        private void PruneActive()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i].Instance == null)
                {
                    Forget(_active[i]);
                }
            }
        }

        private static bool IsAlive(IPoolable poolable)
        {
            return !(poolable is Object unityObject) || unityObject != null;
        }

        private static void Destroy(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(gameObject);
            }
            else
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
