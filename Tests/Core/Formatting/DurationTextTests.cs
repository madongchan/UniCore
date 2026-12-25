using System;
using NUnit.Framework;
using UniCore.Formatting;

namespace UniCore.Tests.Formatting
{
    public class DurationTextTests
    {
        [TestCase(0d, "0:00")]
        [TestCase(-5d, "0:00")]
        [TestCase(0.001, "0:01")]
        [TestCase(59.2, "1:00")]
        [TestCase(65d, "1:05")]
        [TestCase(3599.5, "1:00:00")]
        [TestCase(3723d, "1:02:03")]
        [TestCase(180000d, "50:00:00")]
        public void Clock_RoundsUp(double seconds, string expected)
        {
            Assert.That(DurationText.FormatClock(seconds), Is.EqualTo(expected));
        }

        [TestCase(0d, 2, "0초")]
        [TestCase(-5d, 2, "0초")]
        [TestCase(0.4, 2, "1초")]
        [TestCase(90d, 2, "1분 30초")]
        [TestCase(3600d, 2, "1시간")]
        [TestCase(7170d, 2, "2시간")]
        [TestCase(183600d, 2, "2일 3시간")]
        [TestCase(174600d, 2, "2일 1시간")]
        [TestCase(86399.5, 2, "1일")]
        [TestCase(3599d, 1, "1시간")]
        [TestCase(90061d, 4, "1일 1시간 1분 1초")]
        [TestCase(86401d, 4, "1일 1초")]
        public void Largest_ShowsTopUnitsAndNeverLessThanLeft(double seconds, int parts, string expected)
        {
            Assert.That(DurationText.FormatLargest(seconds, DurationWords.Korean, parts), Is.EqualTo(expected));
        }

        [Test]
        public void Largest_UsesGivenWords()
        {
            var words = new DurationWords("d", "h", "m", "s");
            Assert.That(DurationText.FormatLargest(90000, words), Is.EqualTo("1d 1h"));
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        [TestCase(1e300)]
        public void NotATime_Throws(double seconds)
        {
            Assert.That(() => DurationText.FormatClock(seconds), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => DurationText.FormatLargest(seconds, DurationWords.Korean), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void BadArguments_Throw()
        {
            Assert.That(() => DurationText.FormatLargest(1, null), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => DurationText.FormatLargest(1, DurationWords.Korean, 0), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => new DurationWords("d", null, "m", "s"), Throws.TypeOf<ArgumentNullException>());
        }
    }
}
