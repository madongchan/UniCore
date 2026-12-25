using System;
using System.Collections.Generic;
using NUnit.Framework;
using UniCore.Picking;

namespace UniCore.Tests.Picking
{
    public class WeightedPickerTests
    {
        private static WeightedPicker<string> Create(params (string name, double weight)[] entries)
        {
            var names = new List<string>();
            var weights = new Dictionary<string, double>();
            foreach ((string name, double weight) in entries)
            {
                names.Add(name);
                weights[name] = weight;
            }

            return new WeightedPicker<string>(names, name => weights[name]);
        }

        [TestCase(0d, "a")]
        [TestCase(0.2499999, "a")]
        [TestCase(0.25, "b")]
        [TestCase(0.4999999, "b")]
        [TestCase(0.5, "c")]
        [TestCase(0.9999999999999999, "c")]
        public void Roll_MapsToExactRanges(double roll, string expected)
        {
            WeightedPicker<string> picker = Create(("zero", 0), ("a", 1), ("none", 0), ("b", 1), ("c", 2), ("last", 0));
            Assert.That(picker.Pick(roll), Is.EqualTo(expected));
        }

        [Test]
        public void RollJustUnderOne_WithRoundingWeights_GivesTheLastPositive()
        {
            WeightedPicker<string> picker = Create(("a", 0.1), ("b", 0.2), ("c", 0.3), ("zero", 0));
            Assert.That(picker.Pick(0.9999999999999999), Is.EqualTo("c"));
        }

        [Test]
        public void Chance_IsWeightOverTotal()
        {
            WeightedPicker<string> picker = Create(("a", 1), ("zero", 0), ("b", 3));
            Assert.That(picker.Count, Is.EqualTo(3));
            Assert.That(picker.GetChance(0), Is.EqualTo(0.25));
            Assert.That(picker.GetChance(1), Is.EqualTo(0d));
            Assert.That(picker.GetChance(2), Is.EqualTo(0.75));
            Assert.That(() => picker.GetChance(3), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void Random_UsesOneRollPerPick()
        {
            WeightedPicker<string> picker = Create(("a", 1), ("b", 1));
            var random = new Random(7);
            var same = new Random(7);
            for (int i = 0; i < 20; i++)
            {
                Assert.That(picker.Pick(random), Is.EqualTo(picker.Pick(same.NextDouble())));
            }
        }

        [Test]
        public void LaterChangesToTheList_AreIgnored()
        {
            var items = new List<int> { 1 };
            var picker = new WeightedPicker<int>(items, _ => 1);
            items[0] = 2;
            Assert.That(picker.Pick(0d), Is.EqualTo(1));
        }

        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(0d)]
        public void BadWeights_Throw(double weight)
        {
            Assert.That(() => Create(("a", weight)), Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void BadArguments_Throw()
        {
            Assert.That(() => Create(), Throws.TypeOf<ArgumentException>());
            Assert.That(() => Create(("a", double.MaxValue), ("b", double.MaxValue)), Throws.TypeOf<ArgumentException>());
            Assert.That(() => new WeightedPicker<int>(null, _ => 1), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => new WeightedPicker<int>(new[] { 1 }, null), Throws.TypeOf<ArgumentNullException>());
            WeightedPicker<string> picker = Create(("a", 1));
            Assert.That(() => picker.Pick((Random)null), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => picker.Pick(1d), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => picker.Pick(-0.1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => picker.Pick(double.NaN), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
