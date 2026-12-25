using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniCore.Save
{
    /// <summary>
    /// 저장소를 매 프레임 확인하고, 앱이 뒤로 가거나 꺼질 때 바로 씁니다. Load를 마친 저장소를 Add하세요.
    /// 저장소의 LastError가 생기면 Console에 예외를 남깁니다. 없어질 때까지 한 번만 남깁니다.
    /// WebGL에서는 웹 템플릿의 autoSyncPersistentDataPath를 켜야 다음 방문까지 남습니다.
    /// </summary>
    [AddComponentMenu("UniCore/Save/Save Runner")]
    public sealed class SaveRunner : MonoBehaviour
    {
        private readonly List<Entry> _entries = new List<Entry>();

        // 지금 돌보고 있는 자리. 저장 알림 안에서 Remove해도 건너뛰거나 두 번 돌지 않게 당깁니다.
        private int _current;

        /// <summary>
        /// 앱이 뒤로 가거나 꺼지기 전, 저장소를 쓰기 직전에 부릅니다. 마지막으로 남길 값은 여기서 넣고 MarkDirty하세요.
        /// 한 번 나갈 때 여러 번 불릴 수 있습니다. 구독자의 예외는 Console에 남기고 저장은 계속합니다.
        /// </summary>
        public event Action BeforeFlush;

        /// <summary>돌볼 저장소를 더합니다. 같은 저장소를 두 번 더해도 한 번만 돌봅니다.</summary>
        public void Add(ISaveStore store)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store), "맡길 저장소를 넣으세요.");
            }

            if (IndexOf(store) < 0)
            {
                _entries.Add(new Entry(store));
            }
        }

        /// <summary>
        /// 남은 변경을 쓰고 더는 돌보지 않습니다. 더한 적이 없으면 false입니다. 저장 칸을 바꿀 때 씁니다.
        /// 쓰기에 실패해도 뺍니다. 남은 것이 있는지는 저장소의 IsDirty로 확인하세요.
        /// Saved, SaveFailed 안에서는 저장소가 새로 쓰지 않으므로, 거기서 MarkDirty한 뒤 Remove하면 그 변경은 저장되지 않습니다.
        /// </summary>
        public bool Remove(ISaveStore store)
        {
            int index = IndexOf(store);
            if (index < 0)
            {
                return false;
            }

            Entry entry = _entries[index];
            _entries.RemoveAt(index);
            if (index <= _current)
            {
                _current--;
            }

            Flush(entry);
            return true;
        }

        internal void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            for (_current = 0; _current < _entries.Count; _current++)
            {
                Tick(_entries[_current], now);
            }
        }

        internal void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                FlushAll();
            }
        }

        internal void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                FlushAll();
            }
        }

        internal void OnApplicationQuit()
        {
            FlushAll();
        }

        internal void OnDestroy()
        {
            FlushAll();
        }

        private int IndexOf(ISaveStore store)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Store == store)
                {
                    return i;
                }
            }

            return -1;
        }

        private void Tick(Entry entry, double now)
        {
            try
            {
                entry.Store.Tick(now);
                LogFailure(entry);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void FlushAll()
        {
            RaiseBeforeFlush();
            for (_current = 0; _current < _entries.Count; _current++)
            {
                Flush(_entries[_current]);
            }
        }

        private void RaiseBeforeFlush()
        {
            if (BeforeFlush == null)
            {
                return;
            }

            foreach (Delegate listener in BeforeFlush.GetInvocationList())
            {
                try
                {
                    ((Action)listener)();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        private void Flush(Entry entry)
        {
            try
            {
                entry.Store.Flush();
                LogFailure(entry);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        // 저장소는 쓰기 실패를 예외로 던지지 않으므로 여기서 읽어 알립니다. 다시 시도할 때마다 남기지는 않습니다.
        private void LogFailure(Entry entry)
        {
            Exception error = entry.Store.LastError;
            if (error != null && !entry.FailureLogged)
            {
                Debug.LogException(error, this);
            }

            entry.FailureLogged = error != null;
        }

        private sealed class Entry
        {
            public readonly ISaveStore Store;
            public bool FailureLogged;

            public Entry(ISaveStore store)
            {
                Store = store;
            }
        }
    }
}
