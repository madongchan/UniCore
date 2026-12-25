using System;
using NUnit.Framework;
using UniCore.Layout;
using UniCore.Timing;

namespace UniCore.Tests
{
    public class MisuseMessageTests
    {
        private static readonly TestCaseData[] Misuses =
        {
            Case("CooldownDuration", () => new Cooldown(0)),
            Case("CooldownTime", () => new Cooldown(1).IsReady(double.NaN)),
            Case("OfflineMax", () => new OfflineTimer(0)),
            Case("OfflineLastSeen", () => new OfflineTimer(1).Measure(DateTime.Now, DateTime.UtcNow)),
            Case("OfflineNow", () => new OfflineTimer(1).Measure(DateTime.UtcNow, DateTime.Now)),
            Case("PixelValue", () => PixelGrid.Snap(float.NaN, 1f)),
            Case("PixelPerUnit", () => PixelGrid.Snap(1f, 0f)),
            Case("PixelSize", () => PixelGrid.Fit(0, 1, 1, 1)),
        };

        private static TestCaseData Case(string name, TestDelegate misuse) => new TestCaseData(misuse).SetName("Korean_" + name);

        [TestCaseSource(nameof(Misuses))]
        public void Misuse_IsExplainedInKorean(TestDelegate misuse)
        {
            ArgumentException error = Assert.Catch<ArgumentException>(misuse);

            StringAssert.IsMatch("[가-힣]", error.Message);
        }
    }
}
