using System;
using System.Globalization;
using System.Threading;
using NUnit.Framework;
using UniCore.Formatting;

namespace UniCore.Tests.Formatting
{
    public class AmountTextTests
    {
        [TestCase(0L, "0")]
        [TestCase(9999L, "9,999")]
        [TestCase(10000L, "1만")]
        [TestCase(12000L, "1.2만")]
        [TestCase(19999L, "1.9만")]
        [TestCase(9999999L, "999.9만")]
        [TestCase(99999999L, "9,999.9만")]
        [TestCase(100000000L, "1억")]
        [TestCase(1500000000000L, "1.5조")]
        [TestCase(9999999999999999L, "9,999.9조")]
        [TestCase(10000000000000000L, "1경")]
        [TestCase(long.MaxValue, "922.3경")]
        [TestCase(-9999L, "-9,999")]
        [TestCase(-15999L, "-1.6만")]
        [TestCase(-99999999L, "-1억")]
        [TestCase(long.MinValue, "-922.4경")]
        public void Korean_NeverShowsMoreThanHeld(long value, string expected)
        {
            Assert.That(AmountText.Format(value, AmountUnits.Korean), Is.EqualTo(expected));
        }

        [TestCase(999L, "999")]
        [TestCase(1000L, "1K")]
        [TestCase(999999L, "999.9K")]
        [TestCase(1000000L, "1M")]
        [TestCase(2500000000L, "2.5B")]
        [TestCase(1000000000000L, "1T")]
        [TestCase(-999999L, "-1M")]
        [TestCase(-1001L, "-1.1K")]
        public void Metric_NeverShows1000OfAUnit(long value, string expected)
        {
            Assert.That(AmountText.Format(value, AmountUnits.Metric), Is.EqualTo(expected));
        }

        [TestCase(12345L, 0, "1만")]
        [TestCase(12345L, 2, "1.23만")]
        [TestCase(12345L, 3, "1.234만")]
        [TestCase(10050L, 3, "1.005만")]
        public void Decimals_TruncateAndDropZeros(long value, int decimals, string expected)
        {
            Assert.That(AmountText.Format(value, AmountUnits.Korean, decimals), Is.EqualTo(expected));
        }

        [TestCase(0.9, "0")]
        [TestCase(9999.9999, "9,999")]
        [TestCase(12000d, "1.2만")]
        [TestCase(-0.5, "-1")]
        [TestCase(1e20, "10,000경")]
        public void Double_DropsTheFraction(double value, string expected)
        {
            Assert.That(AmountText.Format(value, AmountUnits.Korean), Is.EqualTo(expected));
        }

        [Test]
        public void OtherCulture_SameText()
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                Assert.That(AmountText.Format(12345678L, AmountUnits.Korean), Is.EqualTo("1,234.5만"));
                Assert.That(DurationText.FormatClock(3723), Is.EqualTo("1:02:03"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Test]
        public void BadArguments_Throw()
        {
            Assert.That(() => AmountText.Format(double.NaN, AmountUnits.Korean), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => AmountText.Format(double.NegativeInfinity, AmountUnits.Korean), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => AmountText.Format(1L, AmountUnits.Korean, 4), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => AmountText.Format(1L, AmountUnits.Korean, -1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => AmountText.Format(1L, (AmountUnits)9), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
