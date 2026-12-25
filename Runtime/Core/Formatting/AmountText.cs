using System;
using System.Globalization;

namespace UniCore.Formatting
{
    /// <summary>
    /// 큰 수를 "1.2만", "3.4M"처럼 줄여 씁니다. 가진 것보다 많아 보이지 않게 늘 작은 쪽으로 버립니다.
    /// </summary>
    public static class AmountText
    {
        private const int MaxDecimals = 3;
        private const int MaxLength = 40;

        private static readonly Unit[] Korean =
        {
            new Unit(10_000_000_000_000_000, "경"),
            new Unit(1_000_000_000_000, "조"),
            new Unit(100_000_000, "억"),
            new Unit(10_000, "만"),
        };

        private static readonly Unit[] Metric =
        {
            new Unit(1_000_000_000_000, "T"),
            new Unit(1_000_000_000, "B"),
            new Unit(1_000_000, "M"),
            new Unit(1_000, "K"),
        };

        /// <summary>정수를 줄여 씁니다. decimals는 소수 자리(0~3)이고 끝의 0은 뺍니다. 부를 때 결과 문자열 하나만 할당합니다.</summary>
        public static string Format(long value, AmountUnits units, int decimals = 1)
        {
            if (decimals < 0 || decimals > MaxDecimals)
            {
                throw new ArgumentOutOfRangeException(nameof(decimals), "소수 자리는 0에서 3까지입니다.");
            }

            Unit[] table = Table(units);
            ulong scale = 1;
            for (int i = 0; i < decimals; i++)
            {
                scale *= 10;
            }

            bool isNegative = value < 0;

            // long.MinValue의 크기는 long에 담기지 않아 ulong으로 뒤집는다.
            ulong magnitude = isNegative ? 0UL - (ulong)value : (ulong)value;
            ulong size = Truncate(magnitude, Find(table, magnitude).Size / scale, isNegative);

            // 올린 음수는 다음 단위가 될 수 있으므로 단위를 다시 고른다("-1000K"가 아니라 "-1M").
            return Write(size, Find(table, size), scale, isNegative);
        }

        /// <summary>양수는 버리고, 음수의 크기는 올려서 실제 값보다 크게 보이지 않게 한다.</summary>
        private static ulong Truncate(ulong size, ulong step, bool isNegative)
        {
            step = Math.Max(1, step);
            if (isNegative)
            {
                size += step - 1;
            }

            return size - size % step;
        }

        private static string Write(ulong size, Unit unit, ulong scale, bool isNegative)
        {
            Span<char> text = stackalloc char[MaxLength];
            int length = 0;
            if (isNegative)
            {
                text[length++] = '-';
            }

            (size / unit.Size).TryFormat(text.Slice(length), out int written, "N0", CultureInfo.InvariantCulture);
            length += written;

            ulong fraction = size % unit.Size * scale / unit.Size;
            if (fraction > 0)
            {
                text[length++] = '.';
                for (ulong place = scale / 10; fraction > 0; place /= 10)
                {
                    text[length++] = (char)('0' + fraction / place);
                    fraction %= place;
                }
            }

            unit.Name.AsSpan().CopyTo(text.Slice(length));
            length += unit.Name.Length;
            return new string(text.Slice(0, length));
        }

        private static Unit[] Table(AmountUnits units)
        {
            switch (units)
            {
                case AmountUnits.Korean:
                    return Korean;
                case AmountUnits.Metric:
                    return Metric;
                default:
                    throw new ArgumentOutOfRangeException(nameof(units), "AmountUnits.Korean이나 AmountUnits.Metric을 넣으세요.");
            }
        }

        private static Unit Find(Unit[] table, ulong size)
        {
            foreach (Unit unit in table)
            {
                if (size >= unit.Size)
                {
                    return unit;
                }
            }

            return new Unit(1, "");
        }

        private readonly struct Unit
        {
            public Unit(ulong size, string name)
            {
                Size = size;
                Name = name;
            }

            public ulong Size { get; }

            public string Name { get; }
        }
    }
}
