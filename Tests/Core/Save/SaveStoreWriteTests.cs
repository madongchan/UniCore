using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    public class SaveStoreWriteTests : SaveStoreTestBase
    {
        [Test]
        public void New_DefaultDataAndNoFiles()
        {
            var store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.New));
            Assert.That(store.Data.Name, Is.EqualTo("default"));
            Assert.That(store.IsDirty, Is.False);
            Assert.That(store.Flush(), Is.True);
            Assert.That(Files(), Is.Empty);
        }

        [Test]
        public void Flush_WritesExactFormatWithoutBom()
        {
            var store = Store();
            store.Load();
            store.Data.Gold = 2.5;
            store.Data.Name = "햄스터";
            store.MarkDirty();
            Assert.That(store.IsDirty, Is.True);
            Assert.That(store.Flush(), Is.True);
            Assert.That(store.IsDirty, Is.False);
            Assert.That(File.ReadAllBytes(Main)[0], Is.EqualTo((byte)'U'));
            Assert.That(Read(Main), Is.EqualTo(FileText("2.5|햄스터")));
            Assert.That(Files(), Is.EqualTo(new[] { "game.sav" }));
        }

        [TestCase("tr-TR")]
        [TestCase("ar-SA")]
        [TestCase("de-DE")]
        public void RoundTrip_KoreanTextInOtherCulture(string culture)
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(culture);
                var store = Store(3);
                store.Load();
                store.Data.Gold = 1234.5;
                store.Data.Name = "햄스터 하숙집 🐹\n둘째 줄";
                store.MarkDirty();
                store.Flush();
                Assert.That(Read(Main), Does.StartWith("UNICORE 1 3 "));

                var again = Store(3);
                Assert.That(again.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
                Assert.That(again.Data.Gold, Is.EqualTo(1234.5));
                Assert.That(again.Data.Name, Is.EqualTo("햄스터 하숙집 🐹\n둘째 줄"));
                Assert.That(again.IsDirty, Is.False);
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }

        [Test]
        public void SecondWrite_KeepsPreviousAsBackup()
        {
            var store = Store();
            store.Load();
            for (int gold = 1; gold <= 3; gold++)
            {
                store.Data.Gold = gold;
                store.MarkDirty();
                Assert.That(store.Flush(), Is.True);
            }

            Assert.That(Read(Main), Is.EqualTo(FileText("3|default")));
            Assert.That(Read(Bak), Is.EqualTo(FileText("2|default")));
            Assert.That(Files(), Is.EqualTo(new[] { "game.sav", "game.sav.bak" }));
        }

        [Test]
        public void Tick_WritesOnceAfterDelayAndIsNotPostponed()
        {
            var store = Store();
            store.Load();
            store.MarkDirty();
            store.Tick(10);
            store.MarkDirty();
            store.Tick(10.9);
            Assert.That(File.Exists(Main), Is.False);
            store.Tick(11);
            Assert.That(File.Exists(Main), Is.True);
            Assert.That(store.IsDirty, Is.False);
            File.Delete(Main);
            store.Tick(20);
            Assert.That(File.Exists(Main), Is.False);
        }

        [Test]
        public void Tick_NewChangeAfterFlushWaitsAgain()
        {
            var store = Store();
            store.Load();
            store.MarkDirty();
            store.Tick(10);
            store.Flush();
            File.Delete(Main);
            store.MarkDirty();
            store.Tick(50);
            Assert.That(File.Exists(Main), Is.False);
            store.Tick(51);
            Assert.That(File.Exists(Main), Is.True);
        }

        [Test]
        public void ZeroDelay_WritesOnFirstTick()
        {
            var options = Options();
            options.DelaySeconds = 0;
            var store = new SaveStore<TestData>(options);
            store.Load();
            store.MarkDirty();
            store.Tick(5);
            Assert.That(File.Exists(Main), Is.True);
        }

        [Test]
        public void FailedWrite_KeepsOldFilesAndRetriesLater()
        {
            Put(Main, FileText("1|main"));
            Put(Bak, FileText("0|bak"));
            var store = Store();
            store.Load();
            store.Data.Gold = 9;
            store.MarkDirty();
            Directory.CreateDirectory(Tmp);

            store.Tick(0);
            store.Tick(1);
            Assert.That(store.IsDirty, Is.True);
            Assert.That(store.LastError, Is.Not.Null);
            Assert.That(Read(Main), Is.EqualTo(FileText("1|main")));
            Assert.That(Read(Bak), Is.EqualTo(FileText("0|bak")));

            Directory.Delete(Tmp);
            store.Tick(1.02);
            store.Tick(1.9);
            Assert.That(Read(Main), Is.EqualTo(FileText("1|main")));
            store.Tick(2);
            Assert.That(Read(Main), Is.EqualTo(FileText("9|main")));
            Assert.That(store.IsDirty, Is.False);
            Assert.That(store.LastError, Is.Null);
        }

        [Test]
        public void ZeroDelay_FailedWriteDoesNotRetryEveryFrame()
        {
            var options = Options();
            options.DelaySeconds = 0;
            var store = new SaveStore<TestData>(options);
            store.Load();
            store.MarkDirty();
            Serializer.ThrowOnSerialize = true;
            store.Tick(0);
            Serializer.ThrowOnSerialize = false;
            store.Tick(0.5);
            Assert.That(File.Exists(Main), Is.False);
            store.Tick(1);
            Assert.That(File.Exists(Main), Is.True);
        }

        [Test]
        public void FailedFlush_ReturnsFalseThenTickRetries()
        {
            var store = Store();
            store.Load();
            store.MarkDirty();
            Serializer.ThrowOnSerialize = true;
            Assert.That(store.Flush(), Is.False);
            Assert.That(store.IsDirty, Is.True);
            Assert.That(store.LastError, Is.InstanceOf<InvalidOperationException>());
            Serializer.ThrowOnSerialize = false;
            store.Tick(5);
            Assert.That(File.Exists(Main), Is.False);
            store.Tick(6);
            Assert.That(File.Exists(Main), Is.True);
        }

        [Test]
        public void MarkDirtyOrFlushBeforeLoad_Throws()
        {
            var store = Store();
            Assert.That(() => store.MarkDirty(), Throws.InvalidOperationException);
            Assert.That(() => store.Flush(), Throws.InvalidOperationException);
            store.Tick(100);
            Assert.That(Files(), Is.Empty);
        }

        [Test]
        public void LoadAgainWhileDirty_SavesFirst()
        {
            var store = Store();
            store.Load();
            store.Data.Gold = 7;
            store.MarkDirty();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(store.Data.Gold, Is.EqualTo(7));
        }

        [Test]
        public void LoadAgainWhenSaveFails_ThrowsAndKeepsData()
        {
            var store = Store();
            store.Load();
            store.Data.Gold = 7;
            store.MarkDirty();
            Serializer.ThrowOnSerialize = true;
            Assert.That(() => store.Load(), Throws.InstanceOf<IOException>());
            Assert.That(store.Data.Gold, Is.EqualTo(7));
            Assert.That(store.IsDirty, Is.True);
        }

        [Test]
        public void MarkDirtyDuringWrite_IsNotLost()
        {
            var store = Store();
            store.Load();
            store.Data.Gold = 1;
            store.MarkDirty();
            Serializer.OnSerialize = () =>
            {
                Serializer.OnSerialize = null;
                store.Data.Gold = 2;
                store.MarkDirty();
            };

            Assert.That(store.Flush(), Is.False);
            Assert.That(store.IsDirty, Is.True);
            Assert.That(Read(Main), Is.EqualTo(FileText("1|default")));
            Assert.That(store.Flush(), Is.True);
            Assert.That(Read(Main), Is.EqualTo(FileText("2|default")));
        }

        [Test]
        public void MarkDirtyDuringTickWrite_IsWrittenByLaterTick()
        {
            var store = Store();
            store.Load();
            store.MarkDirty();
            Serializer.OnSerialize = () =>
            {
                Serializer.OnSerialize = null;
                store.Data.Gold = 2;
                store.MarkDirty();
            };
            store.Tick(0);
            store.Tick(1);
            Assert.That(store.IsDirty, Is.True);
            store.Tick(2);
            store.Tick(3);
            Assert.That(Read(Main), Is.EqualTo(FileText("2|default")));
            Assert.That(store.IsDirty, Is.False);
        }

        [Test]
        public void FlushAndTickDuringWrite_DoNotWrite()
        {
            var options = Options();
            options.DelaySeconds = 0;
            var store = new SaveStore<TestData>(options);
            store.Load();
            store.MarkDirty();
            int serialized = 0;
            bool? nested = null;
            Serializer.OnSerialize = () =>
            {
                serialized++;
                if (serialized == 1)
                {
                    store.MarkDirty();
                    store.Tick(100);
                    nested = store.Flush();
                }
            };

            Assert.That(store.Flush(), Is.False);
            Assert.That(nested, Is.False);
            Assert.That(serialized, Is.EqualTo(1));
            Assert.That(store.IsDirty, Is.True);
            Assert.That(store.LastError, Is.Null);
        }

        [Test]
        public void LoadDuringWrite_FailsTheWrite()
        {
            var store = Store();
            store.Load();
            store.MarkDirty();
            Serializer.OnSerialize = () => store.Load();
            Assert.That(store.Flush(), Is.False);
            Assert.That(store.IsDirty, Is.True);
            Assert.That(store.LastError, Is.InstanceOf<InvalidOperationException>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InvalidData_IsNeverWritten(bool throws)
        {
            var options = Options();
            options.IsValid = data =>
            {
                if (data.Gold >= 0)
                {
                    return true;
                }

                if (throws)
                {
                    throw new FormatException("invalid");
                }

                return false;
            };
            var store = new SaveStore<TestData>(options);
            store.Load();
            store.Data.Gold = 5;
            store.MarkDirty();
            Assert.That(store.Flush(), Is.True);

            store.Data.Gold = -1;
            store.MarkDirty();
            Assert.That(store.Flush(), Is.False);
            Assert.That(store.Flush(), Is.False);
            Assert.That(store.IsDirty, Is.True);
            Assert.That(store.LastError, throws ? Is.InstanceOf<FormatException>() : Is.InstanceOf<InvalidOperationException>());
            Assert.That(Files(), Is.EqualTo(new[] { "game.sav" }));

            var again = new SaveStore<TestData>(options);
            Assert.That(again.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(again.Data.Gold, Is.EqualTo(5));
        }

        // 삭제 공유 없이 열어 두면 Windows에서는 지우기와 옮기기가 실패합니다.
        [TestCase("game.sav.bak")]
        [TestCase("game.sav")]
        [Platform(Include = "Win")]
        public void WriteFailsOnHeldFile_GoodDataStillLoads(string held)
        {
            Put(Main, FileText("2|main"));
            Put(Bak, FileText("1|bak"));
            var store = Store();
            store.Load();
            store.Data.Gold = 9;
            store.MarkDirty();

            using (new FileStream(Path.Combine(Folder, held), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.That(store.Flush(), Is.False);
            }

            Assert.That(store.IsDirty, Is.True);
            Assert.That(store.LastError, Is.Not.Null);
            var again = Store();
            Assert.That(again.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(again.Data.Gold, Is.EqualTo(2));
        }

        [Test]
        public void WriteFailsDeletingBak_GoodDataStillLoads()
        {
            Put(Main, FileText("2|main"));
            var store = Store();
            store.Load();
            store.MarkDirty();
            Directory.CreateDirectory(Bak);

            Assert.That(store.Flush(), Is.False);
            var again = Store();
            Assert.That(again.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(again.Data.Gold, Is.EqualTo(2));
        }

        [Test]
        public void WriteFailsMovingTmpToMain_NextLoadFinishesIt()
        {
            Put(Bak, FileText("2|bak"));
            var store = Store();
            store.Load();
            Directory.CreateDirectory(Main);

            Assert.That(store.Flush(), Is.False);
            Assert.That(store.IsDirty, Is.True);
            Assert.That(Read(Bak), Is.EqualTo(FileText("2|bak")));
            Directory.Delete(Main);
            var again = Store();
            Assert.That(again.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(again.Data.Gold, Is.EqualTo(2));
            Assert.That(Read(Bak), Is.EqualTo(FileText("2|bak")));
        }

        [Test]
        public void Options_AreValidated()
        {
            Assert.That(() => new SaveStore<TestData>(null), Throws.InstanceOf<ArgumentNullException>());
            AssertRejected(o => o.Folder = null);
            AssertRejected(o => o.Folder = "");
            AssertRejected(o => o.FileName = "");
            AssertRejected(o => o.FileName = "a/b.sav");
            AssertRejected(o => o.Version = 0);
            AssertRejected(o => o.Serializer = null);
            AssertRejected(o => o.CreateDefault = null);
            AssertRejected(o => o.DelaySeconds = -1);
            AssertRejected(o => o.DelaySeconds = double.NaN);
            AssertRejected(o => o.DelaySeconds = double.PositiveInfinity);
            AssertRejected(o =>
            {
                o.Version = 3;
                o.Migrations = new System.Collections.Generic.Dictionary<int, Func<string, string>> { { 2, t => t } };
            });
            AssertRejected(o =>
            {
                o.Version = 2;
                o.Migrations = null;
            });
        }

        private void AssertRejected(Action<SaveOptions<TestData>> change)
        {
            var options = Options();
            change(options);
            Assert.That(() => new SaveStore<TestData>(options), Throws.InstanceOf<ArgumentException>());
        }
    }
}
