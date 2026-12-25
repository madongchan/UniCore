using System;
using System.Collections.Generic;
using NUnit.Framework;
using UniCore.Badges;

namespace UniCore.Tests.Badges
{
    public class RedDotTreeTests
    {
        private static RedDotTree Create()
        {
            return new RedDotTree("shop/furniture/bed", "shop/furniture/desk", "shop/food", "mail");
        }

        private static List<int> Record(RedDotTree tree, string path)
        {
            var seen = new List<int>();
            tree.Watch(path, seen.Add);
            return seen;
        }

        [Test]
        public void SetLeaf_UpdatesEveryParent()
        {
            RedDotTree tree = Create();
            tree.Set("shop/furniture/bed", 2);
            tree.Set("shop/food", 3);
            tree.Set("shop/furniture/bed", 1);

            Assert.That(tree.GetCount("shop/furniture/bed"), Is.EqualTo(1));
            Assert.That(tree.GetCount("shop/furniture"), Is.EqualTo(1));
            Assert.That(tree.GetCount("shop"), Is.EqualTo(4));
            Assert.That(tree.GetCount("mail"), Is.EqualTo(0));
        }

        [Test]
        public void Watch_GivesCurrentValueThenOnlyChanges()
        {
            RedDotTree tree = Create();
            tree.Set("shop/food", 1);
            List<int> shop = Record(tree, "shop");
            List<int> furniture = Record(tree, "shop/furniture");

            tree.Set("shop/food", 1);
            tree.Set("shop/food", 2);

            Assert.That(shop, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(furniture, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void ParentListener_SeesAllCountsUpdated()
        {
            RedDotTree tree = Create();
            var seen = new List<int>();
            tree.Watch("shop/food", _ => seen.Add(tree.GetCount("shop")));
            tree.Set("shop/food", 5);
            Assert.That(seen, Is.EqualTo(new[] { 0, 5 }));
        }

        [Test]
        public void ClearParent_ClearsSubtreeAndNotifiesOnce()
        {
            RedDotTree tree = Create();
            tree.Set("shop/furniture/bed", 1);
            tree.Set("shop/furniture/desk", 2);
            tree.Set("shop/food", 3);
            tree.Set("mail", 4);
            List<int> shop = Record(tree, "shop");
            List<int> desk = Record(tree, "shop/furniture/desk");

            tree.Clear("shop");

            Assert.That(shop, Is.EqualTo(new[] { 6, 0 }));
            Assert.That(desk, Is.EqualTo(new[] { 2, 0 }));
            Assert.That(tree.GetCount("shop/furniture/bed"), Is.EqualTo(0));
            Assert.That(tree.GetCount("mail"), Is.EqualTo(4));
        }

        [Test]
        public void Disposed_GetsNothing_AndDisposeTwiceIsFine()
        {
            RedDotTree tree = Create();
            var seen = new List<int>();
            IDisposable watch = tree.Watch("mail", seen.Add);
            watch.Dispose();
            watch.Dispose();
            tree.Set("mail", 1);
            Assert.That(seen, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void DisposeAnotherWhileNotified_OtherIsSkipped()
        {
            RedDotTree tree = Create();
            IDisposable second = null;
            var seen = new List<int>();
            tree.Watch("mail", count =>
            {
                if (count > 0)
                {
                    second.Dispose();
                }
            });
            second = tree.Watch("mail", seen.Add);

            tree.Set("mail", 1);

            Assert.That(seen, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void SetWhileNotified_EveryListenerEndsWithTheLastValueOnce()
        {
            RedDotTree tree = Create();
            tree.Watch("mail", count =>
            {
                if (count == 1)
                {
                    tree.Set("mail", 2);
                }
            });
            List<int> later = Record(tree, "mail");
            List<int> parentless = Record(tree, "shop");

            tree.Set("mail", 1);

            Assert.That(later, Is.EqualTo(new[] { 0, 2 }));
            Assert.That(parentless, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void ListenerThatNeverSettles_ThrowsInsteadOfCrashing()
        {
            RedDotTree tree = Create();
            tree.Watch("mail", count =>
            {
                if (count > 0)
                {
                    tree.Set("mail", count + 1);
                }
            });

            var error = Assert.Throws<InvalidOperationException>(() => tree.Set("mail", 1));

            Assert.That(error.ToString().Length, Is.LessThan(4000));
        }

        [Test]
        public void EndlessFlip_StopsFlatAndOthersGetTheLastValue()
        {
            RedDotTree tree = Create();
            tree.Watch("mail", count =>
            {
                if (count > 0)
                {
                    tree.Set("mail", 3 - count);
                }
            });
            tree.Watch("mail", count =>
            {
                if (count > 0)
                {
                    tree.Set("mail", 3 - count);
                }
            });
            List<int> seen = Record(tree, "mail");

            Assert.Throws<InvalidOperationException>(() => tree.Set("mail", 1));

            Assert.That(seen[seen.Count - 1], Is.EqualTo(tree.GetCount("mail")));
            Assert.That(() => tree.Set("shop/food", 1), Throws.Nothing);
        }

        [Test]
        public void TwoThrowingListeners_ReportedTogether()
        {
            RedDotTree tree = Create();
            var first = new InvalidOperationException("first");
            var second = new InvalidOperationException("second");
            tree.Watch("shop/food", count => { if (count > 0) throw first; });
            tree.Watch("shop", count => { if (count > 0) throw second; });

            var error = Assert.Throws<AggregateException>(() => tree.Set("shop/food", 1));

            Assert.That(error.InnerExceptions, Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public void ThrowingListener_OthersStillRun_ThenReported()
        {
            RedDotTree tree = Create();
            var failure = new InvalidOperationException("boom");
            tree.Watch("shop/food", count =>
            {
                if (count > 0)
                {
                    throw failure;
                }
            });
            List<int> food = Record(tree, "shop/food");
            List<int> shop = Record(tree, "shop");

            var error = Assert.Throws<InvalidOperationException>(() => tree.Set("shop/food", 1));

            Assert.That(error, Is.SameAs(failure));
            Assert.That(food, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(shop, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(tree.GetCount("shop"), Is.EqualTo(1));
        }

        [Test]
        public void ListenerThrowingOnWatch_IsNotRegistered()
        {
            RedDotTree tree = Create();
            int calls = 0;
            Assert.That(
                () => tree.Watch("mail", _ =>
                {
                    calls++;
                    throw new InvalidOperationException();
                }),
                Throws.TypeOf<InvalidOperationException>());

            tree.Set("mail", 1);

            Assert.That(calls, Is.EqualTo(1));
        }

        [TestCase("shop/fod")]
        [TestCase("Mail")]
        [TestCase("")]
        [TestCase(null)]
        public void UnknownPath_Throws(string path)
        {
            RedDotTree tree = Create();
            Assert.That(() => tree.Set(path, 1), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => tree.GetCount(path), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => tree.Clear(path), Throws.InstanceOf<ArgumentException>());
            Assert.That(() => tree.Watch(path, _ => { }), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void BadSet_Throws()
        {
            RedDotTree tree = Create();
            Assert.That(() => tree.Set("shop", 1), Throws.TypeOf<ArgumentException>());
            Assert.That(() => tree.Set("mail", -1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => tree.Watch("mail", null), Throws.TypeOf<ArgumentNullException>());
        }

        [Test]
        public void TotalAboveIntRange_ThrowsAndChangesNothing()
        {
            RedDotTree tree = Create();
            tree.Set("shop/food", int.MaxValue);
            Assert.That(() => tree.Set("shop/furniture/bed", 1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(tree.GetCount("shop/furniture"), Is.EqualTo(0));
            Assert.That(tree.GetCount("shop"), Is.EqualTo(int.MaxValue));
        }

        [TestCase("shop", "shop/bed")]
        [TestCase("shop/bed", "shop")]
        public void DeclaredPathThatIsAlsoAParent_Throws(string first, string second)
        {
            Assert.That(
                () => new RedDotTree(first, second),
                Throws.TypeOf<ArgumentException>().With.Message.Contains("shop"));
        }

        [TestCase("")]
        [TestCase("/shop")]
        [TestCase("shop/")]
        [TestCase("shop//bed")]
        [TestCase(null)]
        public void BadDeclaredPath_Throws(string path)
        {
            Assert.That(() => new RedDotTree(path), Throws.InstanceOf<ArgumentException>());
        }
    }
}
