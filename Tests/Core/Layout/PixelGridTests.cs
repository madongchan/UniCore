using System;
using NUnit.Framework;
using UniCore.Layout;

namespace UniCore.Tests.Layout
{
    public class PixelGridTests
    {
        [TestCase(1080, 1920, 180, 320, 6, 180, 320)]
        [TestCase(1170, 2532, 180, 320, 6, 195, 422)]
        [TestCase(1536, 2048, 180, 320, 6, 256, 341)]
        [TestCase(100, 200, 180, 320, 1, 100, 200)]
        public void Fit_UsesLargestWholeScale(int screenWidth, int screenHeight, int minWidth, int minHeight, int scale, int width, int height)
        {
            PixelGrid grid = PixelGrid.Fit(screenWidth, screenHeight, minWidth, minHeight);
            Assert.That(grid.Scale, Is.EqualTo(scale));
            Assert.That(grid.Width, Is.EqualTo(width));
            Assert.That(grid.Height, Is.EqualTo(height));
        }

        [TestCase(0, 1, 1, 1)]
        [TestCase(1, 0, 1, 1)]
        [TestCase(1, 1, 0, 1)]
        [TestCase(1, 1, 1, -1)]
        public void Fit_NotPositive_Throws(int screenWidth, int screenHeight, int minWidth, int minHeight)
        {
            Assert.That(() => PixelGrid.Fit(screenWidth, screenHeight, minWidth, minHeight), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void Snap_GoesToNearestPixel()
        {
            Assert.That(PixelGrid.Snap(0.026f, 60f), Is.EqualTo(2f / 60f));
            Assert.That(PixelGrid.Snap(-0.026f, 60f), Is.EqualTo(-2f / 60f));
            Assert.That(PixelGrid.Snap(0f, 60f), Is.EqualTo(0f));
        }

        [Test]
        public void Snap_HalfwayAlwaysRoundsUp()
        {
            Assert.That(PixelGrid.Snap(0.5f, 1f), Is.EqualTo(1f));
            Assert.That(PixelGrid.Snap(1.5f, 1f), Is.EqualTo(2f));
            Assert.That(PixelGrid.Snap(2.5f, 1f), Is.EqualTo(3f));
        }

        [TestCase(1f, 0f)]
        [TestCase(1f, -1f)]
        [TestCase(1f, float.NaN)]
        [TestCase(1f, float.PositiveInfinity)]
        [TestCase(float.NaN, 1f)]
        [TestCase(float.PositiveInfinity, 1f)]
        public void Snap_BadArgument_Throws(float value, float pixelsPerUnit)
        {
            Assert.That(() => PixelGrid.Snap(value, pixelsPerUnit), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
