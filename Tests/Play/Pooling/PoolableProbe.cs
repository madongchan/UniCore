using System;
using UnityEngine;

namespace UniCore.Pooling
{
    internal sealed class PoolableProbe : MonoBehaviour, IPoolable
    {
        public int Taken;
        public int Returned;
        public Action WhenReturned;

        public void OnTaken()
        {
            Taken++;
        }

        public void OnReturned()
        {
            Returned++;
            WhenReturned?.Invoke();
        }
    }
}
