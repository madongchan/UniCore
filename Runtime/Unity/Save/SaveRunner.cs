using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniCore.Save
{
    /// <summary>
    /// 저장소를 매 프레임 확인하고, 앱이 뒤로 가거나 꺼질 때 바로 씁니다. Load를 마친 저장소를 Add하세요.
    /// SaveStore의 쓰기가 실패하면 Console에 예외를 남깁니다. 성공할 때까지 한 번만 남깁니다.
    /// WebGL에서는 웹 템플릿의 autoSyncPersistentDataPath를 켜야 다음 방문까지 남습니다.
    /// </summary>
    public sealed class SaveRunner : MonoBehaviour
    {
        private readonly List<ISaveStore> _stores = new List<ISaveStore>();

        private readonly List<bool> _failureLogged = new List<bool>();

        /// <summary>돌볼 저장소를 더합니다. 같은 저장소를 두 번 더해도 한 번만 돌봅니다.</summary>
        public void Add(ISaveStore store)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            if (!_stores.Contains(store))
            {
                _stores.Add(store);
                _failureLogged.Add(false);
            }
        }

        internal void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            for (int i = 0; i < _stores.Count; i++)
            {
                try
                {
                    _stores[i].Tick(now);
                    LogWriteFailure(i);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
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

        private void FlushAll()
        {
            for (int i = 0; i < _stores.Count; i++)
            {
                try
                {
                    _stores[i].Flush();
                    LogWriteFailure(i);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }

        // 저장소는 쓰기 실패를 예외로 던지지 않으므로 여기서 읽어 알립니다. 다시 시도할 때마다 남기지는 않습니다.
        private void LogWriteFailure(int index)
        {
            if (!(_stores[index] is ISaveErrorSource source))
            {
                return;
            }

            Exception error = source.LastError;
            if (error != null && !_failureLogged[index])
            {
                Debug.LogException(error, this);
            }

            _failureLogged[index] = error != null;
        }
    }
}
