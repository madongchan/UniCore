using System;
using System.Globalization;
using System.Text;

namespace UniCore.Formatting
{
    /// <summary>
    /// 남은 시간(초)을 글자로 만듭니다. 올림하므로 시간이 남아 있으면 0으로 보이지 않습니다. 음수는 0입니다.
    /// </summary>
    public static class DurationText
    {
        private const long SecondsPerMinute = 60;
        private const long SecondsPerHour = 60 * SecondsPerMinute;
        private const long SecondsPerDay = 24 * SecondsPerHour;

        private static readonly long[] UnitSeconds = { SecondsPerDay, SecondsPerHour, SecondsPerMinute, 1 };

        /// <summary>"1:05", "1:02:03" 모양입니다. 시간은 24를 넘어도 그대로 셉니다.</summary>
        public static string FormatClock(double seconds)
        {
            long total = RoundUp(seconds);
            long hours = total / SecondsPerHour;
            long minutes = total % SecondsPerHour / SecondsPerMinute;
            long rest = total % SecondsPerMinute;
            CultureInfo culture = CultureInfo.InvariantCulture;
            return hours > 0
                ? string.Format(culture, "{0}:{1:00}:{2:00}", hours, minutes, rest)
                : string.Format(culture, "{0}:{1:00}", minutes, rest);
        }

        /// <summary>
        /// "2일 3시간"처럼 가장 큰 단위부터 parts개 단위까지 보여 줍니다. 값이 0인 단위는 뺍니다.
        /// </summary>
        public static string FormatLargest(double seconds, DurationWords words, int parts = 2)
        {
            if (words == null)
            {
                throw new ArgumentNullException(nameof(words), "DurationWords.Korean처럼 단위 글자를 넣으세요.");
            }

            if (parts < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(parts), "보여 줄 단위는 1개 이상이어야 합니다.");
            }

            long total = RoundUp(seconds);
            long smallest = UnitSeconds[Math.Min(FirstUnit(total) + Math.Min(parts, UnitSeconds.Length) - 1, UnitSeconds.Length - 1)];
            total = (total + smallest - 1) / smallest * smallest;
            return total == 0 ? "0" + words.Second : Join(total, words, parts);
        }

        private static long RoundUp(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds > TimeSpan.MaxValue.TotalSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), "시간은 유한한 초 값이어야 합니다.");
            }

            return seconds > 0 ? (long)Math.Ceiling(seconds) : 0;
        }

        private static int FirstUnit(long total)
        {
            int index = 0;
            while (index < UnitSeconds.Length - 1 && total < UnitSeconds[index])
            {
                index++;
            }

            return index;
        }

        private static string Join(long total, DurationWords words, int parts)
        {
            string[] names = { words.Day, words.Hour, words.Minute, words.Second };
            var text = new StringBuilder();
            int first = FirstUnit(total);
            for (int i = first; i < names.Length && i - first < parts; i++)
            {
                long amount = total / UnitSeconds[i];
                total %= UnitSeconds[i];
                if (amount > 0)
                {
                    text.Append(text.Length > 0 ? " " : "").Append(amount.ToString(CultureInfo.InvariantCulture)).Append(names[i]);
                }
            }

            return text.ToString();
        }
    }
}
