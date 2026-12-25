using System;
using System.IO;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    /// <summary>지우기, 바꾸기, 내보내기, 가져오기.</summary>
    public class SaveStoreDataTests : SaveStoreTestBase
    {
        private SaveStore<TestData> Loaded(SaveOptions<TestData> options = null)
        {
            var store = new SaveStore<TestData>(options ?? Options());
            store.Load();
            return store;
        }

        [Test]
        public void TryDelete_RemovesEveryFileSoNothingComesBack()
        {
            Put(Main, FileText("2|main"));
            Put(Bak, FileText("1|bak"));
            Put(Tmp, FileText("3|tmp"));
            Put(Corrupt(1), "broken");
            Put(Corrupt(3), "broken");
            SaveStore<TestData> store = Loaded();
            store.MarkDirty();

            Assert.That(store.TryDelete(), Is.True);
            Assert.That(Files(), Is.Empty);
            Assert.That(store.Data.Name, Is.EqualTo("default"));
            Assert.That(store.IsDirty, Is.False);
            Assert.That(Store().Load(), Is.EqualTo(SaveLoadStatus.New));
        }

        [Test]
        public void TryDelete_BeforeTheFolderExists_Succeeds()
        {
            SaveOptions<TestData> options = Options();
            options.Folder = Path.Combine(Folder, "none");
            Assert.That(Loaded(options).TryDelete(), Is.True);
        }

        [Test]
        public void TryDelete_Fails_KeepsDataAndTheNewestSave()
        {
            Put(Main, FileText("2|main"));
            SaveStore<TestData> store = Loaded();
            Directory.CreateDirectory(Bak);

            Assert.That(store.TryDelete(), Is.False);
            Assert.That(store.LastError, Is.Not.Null);
            Assert.That(store.Data.Gold, Is.EqualTo(2));
            Assert.That(Read(Main), Is.EqualTo(FileText("2|main")));
            Directory.Delete(Bak);
        }

        [TestCase("9|too new", 9)]
        [TestCase("no separator", 1)]
        public void TryDelete_EndsTheReadOnlyState(string payload, int version)
        {
            Put(Main, FileText(payload, version));
            SaveStore<TestData> store = Loaded();

            Assert.That(store.TryDelete(), Is.True);
            Assert.That(store.LastError, Is.Null);
            Assert.That(store.LoadError, Is.Null);
            store.MarkDirty();
            Assert.That(store.Flush(), Is.True);
        }

        [Test]
        public void TryDelete_BeforeLoadOrWhileWriting_Throws()
        {
            SaveStore<TestData> store = Store();
            Assert.That(() => store.TryDelete(), Throws.InvalidOperationException);
            store.Load();
            store.MarkDirty();
            Serializer.OnSerialize = () => Assert.That(() => store.TryDelete(), Throws.InvalidOperationException);
            Assert.That(store.Flush(), Is.True);
        }

        [Test]
        public void Replace_SwapsDataAndSavesIt()
        {
            SaveStore<TestData> store = Loaded();
            var next = new TestData { Name = "next" };
            store.Replace(next);
            Assert.That(store.Data, Is.SameAs(next));
            Assert.That(store.IsDirty, Is.True);
            Assert.That(() => store.Replace(null), Throws.ArgumentNullException);
        }

        [Test]
        public void ExportImport_RoundTrip_ReplacesAPendingChange()
        {
            SaveStore<TestData> store = Loaded();
            store.Data.Gold = 7;
            byte[] file = store.Export();
            Assert.That(Files(), Is.Empty);

            store.Data.Gold = 100;
            store.MarkDirty();
            int saved = 0;
            store.Saved += () => saved++;
            Assert.That(store.TryImport(file, out SaveImportResult result), Is.True);
            Assert.That(result, Is.EqualTo(SaveImportResult.Imported));
            Assert.That(store.Data.Gold, Is.EqualTo(7));
            Assert.That(store.IsDirty, Is.False);
            Assert.That(saved, Is.EqualTo(1));
            Assert.That(Read(Main), Is.EqualTo(FileText("7|default")));
        }

        [Test]
        public void Import_OldVersion_IsMigratedAndKeepsThePreviousAsBackup()
        {
            Put(Main, FileText("2|local", 2));
            SaveStore<TestData> store = Loaded(Options(2));
            byte[] old = System.Text.Encoding.UTF8.GetBytes(FileText("5|cloud"));

            Assert.That(store.TryImport(old, out _), Is.True);
            Assert.That(Read(Main), Is.EqualTo(FileText("5|cloud", 2)));
            Assert.That(Read(Bak), Is.EqualTo(FileText("2|local", 2)));
        }

        [TestCase("garbage", SaveImportResult.Damaged)]
        [TestCase("", SaveImportResult.Damaged)]
        [TestCase("tampered", SaveImportResult.Damaged)]
        [TestCase("tooNew", SaveImportResult.TooNew)]
        [TestCase("rejected", SaveImportResult.Unreadable)]
        public void Import_Bad_LeavesDiskAndDataAlone(string kind, SaveImportResult expected)
        {
            string text = kind == "tampered" ? FileText("1|a") + "x"
                : kind == "tooNew" ? FileText("1|a", 9)
                : kind == "rejected" ? FileText("no separator")
                : kind;
            Put(Main, FileText("2|main"));
            SaveStore<TestData> store = Loaded();
            TestData before = store.Data;
            store.MarkDirty();

            Assert.That(store.TryImport(System.Text.Encoding.UTF8.GetBytes(text), out SaveImportResult result), Is.False);
            Assert.That(result, Is.EqualTo(expected));
            Assert.That(store.Data, Is.SameAs(before));
            Assert.That(store.IsDirty, Is.True);
            Assert.That(Files(), Is.EqualTo(new[] { "game.sav" }));
            Assert.That(Read(Main), Is.EqualTo(FileText("2|main")));
            Assert.That(store.ImportError, kind == "tooNew" ? Is.Null : (NUnit.Framework.Constraints.IResolveConstraint)Is.Not.Null);
            Assert.That(store.LoadError, Is.Null);
        }

        [Test]
        public void Import_Refused_KeepsLoadErrorAndReportsItsOwn()
        {
            Put(Main, "broken");
            SaveStore<TestData> store = Loaded();
            Exception loadError = store.LoadError;

            store.TryImport(System.Text.Encoding.UTF8.GetBytes(FileText("no separator")), out _);
            Assert.That(store.ImportError, Is.InstanceOf<FormatException>());
            Assert.That(store.LoadError, Is.SameAs(loadError).And.Not.Null);
            store.TryImport(System.Text.Encoding.UTF8.GetBytes(FileText("1|ok")), out _);
            Assert.That(store.ImportError, Is.Null);
        }

        [Test]
        public void HugeText_IsRefusedWithoutCopyingIt()
        {
            SaveStore<TestData> store = Loaded();
            var file = new byte[4 * 1024 * 1024];
            long before = GC.GetAllocatedBytesForCurrentThread();
            Assert.That(store.TryPeek(file, out _), Is.False);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(64 * 1024));
        }

        [TestCase("9|too new", 9)]
        [TestCase("no separator", 1)]
        public void Import_IntoAProtectedSave_IsRefused(string payload, int version)
        {
            Put(Main, FileText(payload, version));
            SaveStore<TestData> store = Loaded();
            byte[] file = System.Text.Encoding.UTF8.GetBytes(FileText("5|cloud"));

            Assert.That(store.TryImport(file, out SaveImportResult result), Is.False);
            Assert.That(result, Is.EqualTo(SaveImportResult.ReadOnly));
            Assert.That(Read(Main), Is.EqualTo(FileText(payload, version)));
            Assert.That(() => store.Export(), Throws.InvalidOperationException);
        }

        [Test]
        public void Import_WriteFails_KeepsTheOldData()
        {
            Put(Main, FileText("2|main"));
            SaveStore<TestData> store = Loaded();
            TestData before = store.Data;
            Directory.CreateDirectory(Tmp);
            int failed = 0;
            store.SaveFailed += _ => failed++;

            Assert.That(
                store.TryImport(System.Text.Encoding.UTF8.GetBytes(FileText("5|cloud")), out SaveImportResult result),
                Is.False);
            Assert.That(result, Is.EqualTo(SaveImportResult.WriteFailed));
            Assert.That(store.Data, Is.SameAs(before));
            Assert.That(failed, Is.EqualTo(1));

            // 반쯤 된 쓰기가 남지 않도록 지금 데이터를 다시 씁니다.
            Assert.That(store.IsDirty, Is.True);
            Directory.Delete(Tmp);
        }

        [Test]
        public void Export_InvalidData_Throws()
        {
            SaveOptions<TestData> options = Options();
            options.IsValid = data => data.Gold >= 0;
            SaveStore<TestData> store = Loaded(options);
            store.Data.Gold = -1;
            Assert.That(() => store.Export(), Throws.InvalidOperationException);
        }

        [Test]
        public void TryPeek_ReadsWithoutChangingAnything()
        {
            SaveStore<TestData> store = Store();
            byte[] file = System.Text.Encoding.UTF8.GetBytes(FileText("5|cloud"));

            Assert.That(store.TryPeek(file, out TestData data), Is.True);
            Assert.That(data.Gold, Is.EqualTo(5));
            Assert.That(store.TryPeek(new byte[0], out data), Is.False);
            Assert.That(data, Is.Null);
            Assert.That(Files(), Is.Empty);
            Assert.That(() => store.TryPeek(null, out _), Throws.ArgumentNullException);
        }

        [Test]
        public void Import_CallingTheStoreFromDeserialize_Throws()
        {
            SaveStore<TestData> store = Loaded();
            byte[] file = System.Text.Encoding.UTF8.GetBytes(FileText("5|cloud"));
            Serializer.OnDeserialize = () => store.MarkDirty();
            Assert.That(() => store.TryImport(file, out _), Throws.InvalidOperationException);
            Serializer.OnDeserialize = null;
            Assert.That(store.TryImport(file, out _), Is.True);
        }
    }
}
