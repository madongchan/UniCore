using System;
using NUnit.Framework;
using UniCore.Timing;
using UnityEngine;

namespace UniCore.Unity.Tests
{
    public class RefillStateJsonTests
    {
        [Serializable]
        private class Data
        {
            public RefillState Energy;
        }

        [Test]
        public void JsonUtility_KeepsBothNumbers()
        {
            var data = new Data { Energy = new RefillState { Count = 3, SinceUtcTicks = 638712345678901234L } };

            var loaded = JsonUtility.FromJson<Data>(JsonUtility.ToJson(data));

            Assert.That(loaded.Energy.Count, Is.EqualTo(3));
            Assert.That(loaded.Energy.SinceUtcTicks, Is.EqualTo(638712345678901234L));
        }
    }
}
