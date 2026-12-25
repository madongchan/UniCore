using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    /// <summary>검사값이 맞는 파일은 게임 코드가 실패해도 건드리지 않습니다.</summary>
    public class SaveStoreUnreadableTests : SaveStoreTestBase
    {
        private static readonly Exception Bug = new FormatException("bad migration");

        private bool _broken;

        [SetUp]
        public void Break()
        {
            _broken = true;
        }

        private SaveStore<TestData> Upgrading()
        {
            SaveOptions<TestData> options = Options(2);
            options.Migrations = new Dictionary<int, Func<string, string>>
            {
                { 1, text => _broken ? throw Bug : text }
            };
            return new SaveStore<TestData>(options);
        }

        private Dictionary<string, string> Snapshot()
        {
            var files = new Dictionary<string, string>();
            foreach (string name in Files())
            {
                files[name] = Read(Path.Combine(Folder, name));
            }

            return files;
        }

        private void AssertUntouched(SaveStore<TestData> store, Dictionary<string, string> before)
        {
            store.Data.Gold = 99;
            store.MarkDirty();
            store.Tick(0);
            store.Tick(1000);
            Assert.That(store.Flush(), Is.False);
            Assert.That(Snapshot(), Is.EqualTo(before));
        }

        [TestCase(true, false)]
        [TestCase(true, true)]
        [TestCase(false, true)]
        public void MigrationThrows_FilesStayAndNothingIsWritten(bool hasMain, bool hasBackup)
        {
            if (hasMain)
            {
                Put(Main, FileText("7|main"));
            }

            if (hasBackup)
            {
                Put(Bak, FileText("5|bak"));
            }

            Dictionary<string, string> before = Snapshot();
            SaveStore<TestData> store = Upgrading();

            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Unreadable));
            Assert.That(store.LoadError, Is.SameAs(Bug));
            Assert.That(store.LastError, Is.InstanceOf<InvalidOperationException>());
            Assert.That(store.LastError.InnerException, Is.SameAs(Bug));
            Assert.That(store.Data.Name, Is.EqualTo("default"));
            AssertUntouched(store, before);
        }

        [Test]
        public void ReloadAndFixedBuild_LoadTheOriginal()
        {
            Put(Main, FileText("7|main"));
            Put(Bak, FileText("5|bak"));
            SaveStore<TestData> store = Upgrading();
            store.Load();

            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Unreadable));
            _broken = false;
            SaveStore<TestData> fixedBuild = Upgrading();
            Assert.That(fixedBuild.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(fixedBuild.Data.Gold, Is.EqualTo(7));
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(store.Flush(), Is.True);
            Assert.That(Read(Main), Is.EqualTo(FileText("7|main", 2)));
        }

        [TestCase("throws")]
        [TestCase("null")]
        [TestCase("invalid")]
        public void GoodChecksum_RejectedByGameCode_IsUnreadable(string how)
        {
            Put(Main, FileText(how == "null" ? "null" : how == "throws" ? "no separator" : "7|main"));
            Put(Bak, FileText("5|default"));
            Dictionary<string, string> before = Snapshot();
            SaveOptions<TestData> options = Options();
            if (how == "invalid")
            {
                options.IsValid = data => data.Name == "default";
            }

            var store = new SaveStore<TestData>(options);
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Unreadable));
            Assert.That(store.LoadError, Is.Not.Null);
            AssertUntouched(store, before);
        }

        [Test]
        public void BrokenMain_RejectedBackup_TouchesNothing()
        {
            Put(Main, "broken");
            Put(Bak, FileText("5|bak"));
            Dictionary<string, string> before = Snapshot();
            SaveStore<TestData> store = Upgrading();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Unreadable));
            AssertUntouched(store, before);
        }
    }
}
