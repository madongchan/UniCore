using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;

namespace UniCore.Badges
{
    /// <summary>
    /// 알림 점(레드닷) 개수를 "shop/furniture/bed" 같은 경로의 나무로 관리합니다. 끝 경로에 개수를 넣으면 부모는 합계가 됩니다.
    /// 메인 스레드에서만 씁니다.
    /// </summary>
    public sealed class RedDotTree
    {
        private const int MaxNestedNotifications = 32;

        private readonly Dictionary<string, Node> _nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
        private int _notificationDepth;
        private List<Exception> _errors;
        private InvalidOperationException _runaway;

        /// <summary>쓸 끝 경로를 모두 넣습니다. 부모 경로는 저절로 생깁니다. 여기 없는 경로를 쓰면 예외가 납니다.</summary>
        public RedDotTree(params string[] leafPaths)
        {
            if (leafPaths == null)
            {
                throw new ArgumentNullException(nameof(leafPaths), "경로 목록을 넣으세요.");
            }

            foreach (string path in leafPaths)
            {
                Declare(path);
            }

            foreach (string path in leafPaths)
            {
                if (_nodes[path].Children.Count > 0)
                {
                    throw new ArgumentException(
                        $"'{path}'은(는) 다른 경로의 부모라 개수를 직접 넣을 수 없습니다. 목록에서 빼거나 \"{path}/기타\" 같은 끝 경로를 만드세요.",
                        nameof(leafPaths));
                }
            }
        }

        /// <summary>끝 경로의 개수를 정합니다. 0이면 점이 꺼집니다.</summary>
        public void Set(string path, int count)
        {
            StopRunaway();
            Node node = Find(path);
            if (node.Children.Count > 0)
            {
                throw new ArgumentException($"'{path}'은(는) 부모 경로라 개수가 합계로 정해집니다. 끝 경로에 넣으세요.", nameof(path));
            }

            if (count < 0 || (long)Root(node).Count - node.Count + count > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(count), "개수는 0 이상이고 합계가 int 범위 안이어야 합니다.");
            }

            Apply(node, count);
            NotifyUpward(node);
            Report();
        }

        /// <summary>경로의 개수입니다. 부모 경로면 아래 전체의 합계입니다.</summary>
        public int GetCount(string path)
        {
            return Find(path).Count;
        }

        /// <summary>경로와 그 아래의 개수를 모두 0으로 만듭니다.</summary>
        public void Clear(string path)
        {
            StopRunaway();
            Node node = Find(path);
            ClearCounts(node);
            NotifySubtree(node);
            NotifyUpward(node.Parent);
            Report();
        }

        /// <summary>
        /// 지금 개수를 바로 한 번 알리고, 그 뒤로는 바뀔 때만 알립니다. 그만 받으려면 돌려받은 것을 Dispose합니다.
        /// </summary>
        public IDisposable Watch(string path, Action<int> changed)
        {
            Node node = Find(path);
            if (changed == null)
            {
                throw new ArgumentNullException(nameof(changed), "알림을 받을 함수를 넣으세요.");
            }

            var watcher = new Watcher(node, changed);
            node.Add(watcher);
            try
            {
                changed(watcher.LastCount);
            }
            catch
            {
                watcher.Dispose();
                throw;
            }

            return watcher;
        }

        private void Declare(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                throw new ArgumentException("빈 경로는 쓸 수 없습니다.", nameof(path));
            }

            Node parent = null;
            int start = 0;
            while (start <= path.Length)
            {
                int slash = path.IndexOf('/', start);
                int end = slash < 0 ? path.Length : slash;
                if (end == start)
                {
                    throw new ArgumentException($"'{path}'에 빈 이름이 있습니다. \"shop/bed\"처럼 쓰세요.", nameof(path));
                }

                parent = GetOrAdd(path.Substring(0, end), parent);
                start = end + 1;
            }
        }

        private Node GetOrAdd(string path, Node parent)
        {
            if (!_nodes.TryGetValue(path, out Node node))
            {
                node = new Node(parent);
                parent?.Children.Add(node);
                _nodes.Add(path, node);
            }

            return node;
        }

        private Node Find(string path)
        {
            if (path != null && _nodes.TryGetValue(path, out Node node))
            {
                return node;
            }

            throw new ArgumentException($"'{path}'은(는) 없는 경로입니다. 생성자에 넣은 경로와 그 부모만 쓸 수 있습니다.", nameof(path));
        }

        private static Node Root(Node node)
        {
            while (node.Parent != null)
            {
                node = node.Parent;
            }

            return node;
        }

        private static void Apply(Node leaf, int count)
        {
            int difference = count - leaf.Count;
            for (Node node = leaf; node != null; node = node.Parent)
            {
                node.Count += difference;
            }
        }

        private static void ClearCounts(Node node)
        {
            foreach (Node child in node.Children)
            {
                ClearCounts(child);
            }

            if (node.Children.Count == 0)
            {
                Apply(node, 0);
            }
        }

        private void NotifySubtree(Node node)
        {
            foreach (Node child in node.Children)
            {
                NotifySubtree(child);
            }

            Notify(node);
        }

        private void NotifyUpward(Node node)
        {
            for (; node != null; node = node.Parent)
            {
                Notify(node);
            }
        }

        private void Notify(Node node)
        {
            // 배열은 바꿀 때마다 새로 만들기 때문에, 알림 도중에 더하거나 빼도 이 반복은 안전하다.
            foreach (Watcher watcher in node.Watchers)
            {
                // 알림 안에서 값을 또 바꾸면 안쪽 호출이 먼저 알리므로, 이미 같은 값을 받은 곳은 건너뛴다.
                if (watcher.IsDisposed || watcher.LastCount == node.Count)
                {
                    continue;
                }

                watcher.LastCount = node.Count;
                Call(watcher, node.Count);
            }
        }

        private void Call(Watcher watcher, int count)
        {
            _notificationDepth++;
            try
            {
                watcher.Changed(count);
            }
            catch (Exception exception)
            {
                _errors ??= new List<Exception>();
                if (!_errors.Contains(exception))
                {
                    _errors.Add(exception);
                }
            }
            finally
            {
                _notificationDepth--;
            }
        }

        /// <summary>
        /// 알림이 끝없이 겹치면, 가장 바깥 호출이 끝날 때까지 알림 안의 변경을 모두 거절한다. 남은 곳은 마지막 값을 한 번씩 받는다.
        /// </summary>
        private void StopRunaway()
        {
            if (_notificationDepth == 0 || (_runaway == null && _notificationDepth < MaxNestedNotifications))
            {
                return;
            }

            _runaway ??= new InvalidOperationException("알림 안에서 값을 끝없이 바꾸고 있습니다. Watch 함수의 Set 호출을 확인하세요.");
            throw _runaway;
        }

        /// <summary>알림 안에서 부른 호출은 던지지 않고, 가장 바깥 호출이 한꺼번에 알려 예외가 겹겹이 싸이지 않게 한다.</summary>
        private void Report()
        {
            if (_notificationDepth > 0)
            {
                return;
            }

            List<Exception> errors = _errors;
            _errors = null;
            _runaway = null;
            if (errors == null)
            {
                return;
            }

            if (errors.Count == 1)
            {
                ExceptionDispatchInfo.Capture(errors[0]).Throw();
            }

            throw new AggregateException("알림 점 Watch 함수에서 예외가 났습니다. 개수는 모두 반영됐습니다.", errors);
        }

        private sealed class Node
        {
            public Node(Node parent)
            {
                Parent = parent;
            }

            public Node Parent { get; }

            public List<Node> Children { get; } = new List<Node>();

            public Watcher[] Watchers { get; private set; } = Array.Empty<Watcher>();

            public int Count { get; set; }

            public void Add(Watcher watcher)
            {
                Watcher[] next = Watchers;
                Array.Resize(ref next, next.Length + 1);
                next[next.Length - 1] = watcher;
                Watchers = next;
            }

            public void Remove(Watcher watcher)
            {
                Watchers = Array.FindAll(Watchers, other => other != watcher);
            }
        }

        private sealed class Watcher : IDisposable
        {
            private readonly Node _node;

            public Watcher(Node node, Action<int> changed)
            {
                _node = node;
                Changed = changed;
                LastCount = node.Count;
            }

            public Action<int> Changed { get; }

            public int LastCount { get; set; }

            public bool IsDisposed { get; private set; }

            public void Dispose()
            {
                if (!IsDisposed)
                {
                    IsDisposed = true;
                    _node.Remove(this);
                }
            }
        }
    }
}
