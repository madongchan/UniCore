using System;
using System.Collections.Generic;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    public class SaveStoreNoticeTests : SaveStoreTestBase
    {
        private SaveStore<TestData> Dirty()
        {
            SaveStore<TestData> store = Store();
            store.Load();
            store.MarkDirty();
            return store;
        }

        [Test]
        public void Saved_RaisedAfterTheFileIsWritten()
        {
            SaveStore<TestData> store = Dirty();
            var seen = new List<string>();
            store.Saved += () => seen.Add(Read(Main));
            store.Tick(0);
            Assert.That(seen, Is.Empty);
            store.Tick(1);
            store.MarkDirty();
            store.Flush();
            store.Flush();
            Assert.That(seen.Count, Is.EqualTo(2));
        }

        [Test]
        public void SaveFailed_GivesTheCause()
        {
            SaveStore<TestData> store = Dirty();
            var causes = new List<Exception>();
            var saved = 0;
            store.SaveFailed += causes.Add;
            store.Saved += () => saved++;
            Serializer.ThrowOnSerialize = true;
            Assert.That(store.Flush(), Is.False);
            Assert.That(causes, Is.EqualTo(new[] { store.LastError }));
            Assert.That(saved, Is.Zero);
        }

        [Test]
        public void FlushInsideListener_DoesNotRecurse()
        {
            SaveStore<TestData> store = Dirty();
            int calls = 0;
            store.SaveFailed += _ =>
            {
                calls++;
                Assert.That(store.Flush(), Is.False);
            };
            Serializer.ThrowOnSerialize = true;
            store.Flush();
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void ThrowingListener_OthersStillCalledAndStoreStaysUsable()
        {
            SaveStore<TestData> store = Dirty();
            var bug = new FormatException("listener");
            Action bad = () => throw bug;
            int good = 0;
            store.Saved += bad;
            store.Saved += () => good++;

            Assert.That(() => store.Flush(), Throws.Exception.SameAs(bug));
            Assert.That(good, Is.EqualTo(1));
            Assert.That(store.IsDirty, Is.False);

            store.Saved -= bad;
            store.MarkDirty();
            Assert.That(store.Flush(), Is.True);
        }

        [Test]
        public void TwoThrowingListeners_BothReported()
        {
            SaveStore<TestData> store = Dirty();
            store.Saved += () => throw new FormatException("1");
            store.Saved += () => throw new FormatException("2");
            Assert.That(
                () => store.Flush(),
                Throws.TypeOf<AggregateException>().With.Property("InnerExceptions").Count.EqualTo(2));
        }

        [Test]
        public void FailingWrites_BackOffToOneMinute()
        {
            SaveStore<TestData> store = Dirty();
            Serializer.ThrowOnSerialize = true;
            var attempts = new List<int>();
            int now = 0;
            store.SaveFailed += _ => attempts.Add(now);
            for (; now <= 250; now++)
            {
                store.Tick(now);
            }

            Assert.That(attempts, Is.EqualTo(new[] { 1, 2, 4, 8, 16, 32, 64, 124, 184, 244 }));
        }

        [Test]
        public void SuccessfulWrite_ResetsTheBackOff()
        {
            SaveStore<TestData> store = Dirty();
            Serializer.ThrowOnSerialize = true;
            var attempts = 0;
            store.SaveFailed += _ => attempts++;
            store.Flush();
            store.Flush();
            store.Flush();
            Serializer.ThrowOnSerialize = false;
            store.Flush();
            store.MarkDirty();
            Serializer.ThrowOnSerialize = true;
            store.Flush();
            store.Tick(100);
            store.Tick(101);
            Assert.That(attempts, Is.EqualTo(5));
        }

        [Test]
        public void MarkDirtyInsideSaved_DoesNotFailReload()
        {
            SaveStore<TestData> store = Dirty();
            store.Saved += store.MarkDirty;
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
        }

        [Test]
        public void ImportInsideSaved_KeepsTheRecursionGuard()
        {
            SaveStore<TestData> store = Dirty();
            byte[] file = store.Export();
            bool imported = false;
            int calls = 0;
            store.Saved += () =>
            {
                if (!imported)
                {
                    imported = true;
                    store.TryImport(file, out _);
                }
            };
            store.Saved += () =>
            {
                if (++calls < 20)
                {
                    store.MarkDirty();
                    Assert.That(store.Flush(), Is.False);
                }
            };
            store.Flush();
            Assert.That(calls, Is.EqualTo(2));
        }

        [Test]
        public void ClockGoingBack_DoesNotStallSaving()
        {
            SaveStore<TestData> store = Dirty();
            store.Tick(100000);
            store.Tick(10);
            store.Tick(11);
            Assert.That(store.IsDirty, Is.False);
        }

        [Test]
        public void LastError_IsOnTheInterface()
        {
            ISaveStore store = Dirty();
            Serializer.ThrowOnSerialize = true;
            store.Flush();
            Assert.That(store.LastError, Is.Not.Null);
        }
    }
}
