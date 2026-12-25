using System;
using System.IO;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    public class SaveStoreLoadErrorTests : SaveStoreTestBase
    {
        [Test]
        public void NewAndLoaded_NoLoadError()
        {
            SaveStore<TestData> store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.New));
            Assert.That(store.LoadError, Is.Null);
            store.MarkDirty();
            store.Flush();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(store.LoadError, Is.Null);
        }

        [Test]
        public void MigrationThrows_LoadErrorIsThatException()
        {
            Put(Main, FileText("old"));
            var thrown = new FormatException("bad migration");
            SaveOptions<TestData> options = Options(2);
            options.Migrations = new System.Collections.Generic.Dictionary<int, Func<string, string>> { { 1, _ => throw thrown } };
            var store = new SaveStore<TestData>(options);
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Unreadable));
            Assert.That(store.LoadError, Is.SameAs(thrown));
        }

        [Test]
        public void BrokenMainWithGoodBackup_LoadErrorSaysWhy()
        {
            Put(Main, "broken");
            Put(Bak, FileText(Serializer.Serialize(new TestData { Name = "kept" })));
            SaveStore<TestData> store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
            Assert.That(store.LoadError, Is.TypeOf<InvalidDataException>());
        }

        [Test]
        public void RejectedByIsValid_LoadErrorSaysWhy()
        {
            Put(Main, FileText(Serializer.Serialize(new TestData { Name = "x" })));
            SaveOptions<TestData> options = Options();
            options.IsValid = _ => false;
            var store = new SaveStore<TestData>(options);
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Unreadable));
            Assert.That(store.LoadError, Is.TypeOf<InvalidDataException>().And.Message.Contains("IsValid"));
        }
    }
}
