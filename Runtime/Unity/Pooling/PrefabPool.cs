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
            public bool IsTaking;
            public bool IsReturnRequested;
        }

        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly int _maxInactiveCount;
        private readonly Dictionary<T, Item> _items = new Dictionary<T, Item>();
        private readonly List<Item> _active = new List<Item>();
        private readonly List<Item> _inactive = new List<Item>();
        private bool _isDisposed;
        private bool _isCreating;
        private T _returnedWhileCreating;
        private int _pruneAt = 16;

        /// <summary>prewarmCount만큼 꺼 둔 채로 만듭니다. 쉬는 수가 maxInactiveCount를 넘으면 없앱니다.</summary>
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
                item.IsReturnRequested = false;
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
                        Drop(_inactive[i]);
                        _inactive.RemoveAt(i);
                    }
                }

                return _inactive.Count;
            }
        }

        /// <summary>켜진 오브젝트를 꺼냅니다. OnEnable이나 OnTaken에서 바로 돌려주면 InvalidOperationException.</summary>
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
                    Drop(last);
                }
                else
                {
                    item = last;
                }
            }

            if (item == null)
            {
                // 만들 때마다 전부 훑지 않도록, 꺼낸 수가 두 배가 될 때만 정리합니다.
                if (_active.Count >= _pruneAt)
                {
                    PruneActive();
                    _pruneAt = Math.Max(16, _active.Count * 2);
                }

                item = Create();
            }

            item.ActiveIndex = _active.Count;
            _active.Add(item);
            item.IsTaking = true;
            try
            {
                item.GameObject.SetActive(true);
                for (int i = 0; i < item.Poolables.Length && !item.IsReturnRequested; i++)
                {
                    if (IsAlive(item.Poolables[i]))
                    {
                        item.Poolables[i].OnTaken();
                    }
                }
            }
            catch
            {
                // 돌려준 뒤에 예외가 나도 돌려준 것은 지킵니다. 표시가 남으면 다음 Get이 어긋납니다.
                item.IsTaking = false;
                if (item.IsReturnRequested)
                {
                    item.IsReturnRequested = false;
                    Return(item.Instance);
                }

                throw;
            }

            item.IsTaking = false;
            if (item.IsReturnRequested)
            {
                item.IsReturnRequested = false;
                Return(item.Instance);
                throw new InvalidOperationException("꺼내는 중(OnEnable, OnTaken)에 돌려주었습니다. 다음 프레임에 돌려주세요.");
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
            if (!isKnown && _isCreating && instance != null)
            {
                // 만드는 중의 OnEnable이라 아직 등록 전입니다. 만든 뒤에 맞는지 확인합니다.
                _returnedWhileCreating = instance;
                return;
            }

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

            // 켜지는 중에는 끌 수 없어 Get이 마저 처리합니다.
            if (item.IsTaking)
            {
                if (item.IsReturnRequested)
                {
                    throw new InvalidOperationException($"'{instance.name}'은(는) 이미 돌려주었습니다.");
                }

                item.IsReturnRequested = true;
                return;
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

            T instance;
            T returned;
            _isCreating = true;
            try
            {
                instance = Object.Instantiate(_prefab, _parent != null ? _parent : null);
            }
            finally
            {
                _isCreating = false;
                returned = _returnedWhileCreating;
                _returnedWhileCreating = null;
            }

            var item = new Item
            {
                Instance = instance,
                GameObject = instance.gameObject,
                Poolables = instance.GetComponents<IPoolable>()
            };
            _items.Add(instance, item);
            if ((object)returned != null)
            {
                if (returned != instance)
                {
                    Drop(item);
                    throw new InvalidOperationException($"'{returned.name}'은(는) 이 풀에서 꺼낸 상태가 아닙니다.");
                }

                item.IsReturnRequested = true;
            }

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
                Drop(item);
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

        // T 컴포넌트만 없어졌으면 게임 오브젝트가 남으므로 함께 없앱니다.
        private void Drop(Item item)
        {
            _items.Remove(item.Instance);
            Destroy(item.GameObject);
        }

        private void Forget(Item item)
        {
            Drop(item);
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
