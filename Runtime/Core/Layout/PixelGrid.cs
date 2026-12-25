using System;

namespace UniCore.Layout
{
    /// <summary>
    /// 도트 게임에서 쓰는 정수 배율 화면 크기입니다.
    /// </summary>
    public readonly struct PixelGrid
    {
        private PixelGrid(int scale, int width, int height)
        {
            Scale = scale;
            Width = width;
            Height = height;
        }

        /// <summary>게임 도트 하나가 차지하는 화면 픽셀 수입니다.</summary>
        public int Scale { get; }

        /// <summary>화면 너비(게임 도트)입니다.</summary>
        public int Width { get; }

        /// <summary>화면 높이(게임 도트)입니다.</summary>
        public int Height { get; }

        /// <summary>최소 크기가 들어가는 가장 큰 정수 배율을 고릅니다. 화면이 최소 크기보다 작으면 1배입니다.</summary>
        public static PixelGrid Fit(int screenWidth, int screenHeight, int minWidth, int minHeight)
        {
            RequirePositive(screenWidth, nameof(screenWidth));
            RequirePositive(screenHeight, nameof(screenHeight));
            RequirePositive(minWidth, nameof(minWidth));
            RequirePositive(minHeight, nameof(minHeight));
            int scale = Math.Max(1, Math.Min(screenWidth / minWidth, screenHeight / minHeight));
            return new PixelGrid(scale, screenWidth / scale, screenHeight / scale);
        }

        /// <summary>값을 가장 가까운 도트 위치로 옮깁니다. 정확히 가운데면 큰 쪽입니다.</summary>
        public static float Snap(float value, float pixelsPerUnit)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be a finite number.");
            }

            if (!(pixelsPerUnit > 0) || float.IsPositiveInfinity(pixelsPerUnit))
            {
                throw new ArgumentOutOfRangeException(nameof(pixelsPerUnit), "Pixels per unit must be a finite number above 0.");
            }

            return (float)Math.Floor((double)value * pixelsPerUnit + 0.5) / pixelsPerUnit;
        }

        private static void RequirePositive(int value, string name)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(name, "Size must be above 0.");
            }
        }
    }
}
