using System;
using UnityEngine;

namespace UniCore.Pooling
{
    internal sealed class PoolableProbe : MonoBehaviour, IPoolable
    {
        public int Taken;
        public int Returned;
        public Action WhenReturned;
        public Action WhenTaken;
        public Action<PoolableProbe> WhenEnabled;
        public static Action<PoolableProbe> WhenAnyEnabled;

        private void OnEnable()
        {
            WhenEnabled?.Invoke(this);
            WhenAnyEnabled?.Invoke(this);
        }

        public void OnTaken()
        {
            Taken++;
            WhenTaken?.Invoke();
        }

        public void OnReturned()
        {
            Returned++;
            WhenReturned?.Invoke();
        }
    }
}
