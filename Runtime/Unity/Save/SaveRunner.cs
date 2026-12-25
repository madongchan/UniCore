using System;
using System.Collections.Generic;
using UnityEngine;

namespace UniCore.Save
{
    /// <summary>
    /// 저장소를 매 프레임 확인하고, 앱이 뒤로 가거나 꺼질 때 바로 씁니다. Load를 마친 저장소를 Add하세요.
    /// </summary>
    public sealed class SaveRunner : MonoBehaviour
    {
        private readonly List<ISaveStore> _stores = new List<ISaveStore>();

        public void Add(ISaveStore store)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            if (!_stores.Contains(store))
            {
                _stores.Add(store);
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
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                }
            }
        }
    }
}
