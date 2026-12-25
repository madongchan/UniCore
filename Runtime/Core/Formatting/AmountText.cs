using System;
using System.Globalization;
using System.Numerics;

namespace UniCore.Formatting
{
    /// <summary>
    /// 큰 수를 "1.2만", "3.4M"처럼 줄여 씁니다. 가진 것보다 많아 보이지 않게 늘 작은 쪽으로 버립니다.
    /// </summary>
    public static class AmountText
    {
        private const int MaxDecimals = 3;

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

        /// <summary>정수를 줄여 씁니다. decimals는 소수 자리(0~3)이고 끝의 0은 뺍니다.</summary>
        public static string Format(long value, AmountUnits units, int decimals = 1)
        {
            return Write(value, units, decimals);
        }

        /// <summary>double로 된 큰 수를 줄여 씁니다. 1보다 작은 부분은 버립니다.</summary>
        public static string Format(double value, AmountUnits units, int decimals = 1)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "유한한 수를 넣으세요.");
            }

            return Write(new BigInteger(Math.Floor(value)), units, decimals);
        }

        private static string Write(BigInteger value, AmountUnits units, int decimals)
        {
            if (decimals < 0 || decimals > MaxDecimals)
            {
                throw new ArgumentOutOfRangeException(nameof(decimals), "소수 자리는 0에서 3까지입니다.");
            }

            Unit[] table = Table(units);
            long scale = (long)Math.Pow(10, decimals);
            bool isNegative = value.Sign < 0;
            BigInteger size = Truncate(BigInteger.Abs(value), Find(table, BigInteger.Abs(value)).Size / scale, isNegative);

            // 올린 음수는 다음 단위가 될 수 있으므로 단위를 다시 고른다("-1000K"가 아니라 "-1M").
            Unit unit = Find(table, size);
            BigInteger whole = BigInteger.DivRem(size, unit.Size, out BigInteger rest);
            string text = whole.ToString("N0", CultureInfo.InvariantCulture);
            long fraction = (long)(rest * scale / unit.Size);
            if (fraction > 0)
            {
                text += "." + fraction.ToString("D" + decimals, CultureInfo.InvariantCulture).TrimEnd('0');
            }

            return (isNegative ? "-" : "") + text + unit.Name;
        }

        /// <summary>양수는 버리고, 음수의 크기는 올려서 실제 값보다 크게 보이지 않게 한다.</summary>
        private static BigInteger Truncate(BigInteger size, long step, bool isNegative)
        {
            step = Math.Max(1, step);
            if (isNegative)
            {
                size += step - 1;
            }

            return size - size % step;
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

        private static Unit Find(Unit[] table, BigInteger size)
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
            public Unit(long size, string name)
            {
                Size = size;
                Name = name;
            }

            public long Size { get; }

            public string Name { get; }
        }
    }
}
