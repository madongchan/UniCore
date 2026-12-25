using System;
using UniCore.Save;

namespace UniCore.Unity.Tests
{
    internal sealed class FakeStore : ISaveStore
    {
        public int Ticks;
        public int Flushes;
        public double LastNow;
        public bool Throw;

        public bool IsDirty => false;

        public Exception LastError { get; set; }

        public void Tick(double now)
        {
            Ticks++;
            LastNow = now;
            if (Throw)
            {
                throw new InvalidOperationException("tick");
            }
        }

        public bool Flush()
        {
            Flushes++;
            if (Throw)
            {
                throw new InvalidOperationException("flush");
            }

            return true;
        }
    }
}
