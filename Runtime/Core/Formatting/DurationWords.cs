using System;

namespace UniCore.Formatting
{
    /// <summary><see cref="DurationText.FormatLargest"/>가 숫자 뒤에 붙일 단위 글자입니다.</summary>
    public sealed class DurationWords
    {
        /// <summary>일, 시간, 분, 초 뒤에 붙일 글자를 넣습니다.</summary>
        public DurationWords(string day, string hour, string minute, string second)
        {
            Day = day ?? throw new ArgumentNullException(nameof(day), "단위 글자를 넣으세요.");
            Hour = hour ?? throw new ArgumentNullException(nameof(hour), "단위 글자를 넣으세요.");
            Minute = minute ?? throw new ArgumentNullException(nameof(minute), "단위 글자를 넣으세요.");
            Second = second ?? throw new ArgumentNullException(nameof(second), "단위 글자를 넣으세요.");
        }

        /// <summary>일, 시간, 분, 초입니다.</summary>
        public static DurationWords Korean { get; } = new DurationWords("일", "시간", "분", "초");

        /// <summary>일 단위 글자입니다.</summary>
        public string Day { get; }

        /// <summary>시간 단위 글자입니다.</summary>
        public string Hour { get; }

        /// <summary>분 단위 글자입니다.</summary>
        public string Minute { get; }

        /// <summary>초 단위 글자입니다.</summary>
        public string Second { get; }
    }
}
