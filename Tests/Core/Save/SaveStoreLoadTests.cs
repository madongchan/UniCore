using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    public class SaveStoreLoadTests : SaveStoreTestBase
    {
        // 쓰기 순서의 각 단계에서 멈췄을 때 남는 파일들
        [Test]
        public void Crash_WhileWritingTmp_LoadsMain()
        {
            Put(Main, FileText("2|main"));
            Put(Bak, FileText("1|bak"));
            Put(Tmp, "UNICORE 1 1 ab");
            var store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(store.Data.Gold, Is.EqualTo(2));
        }

        [Test]
        public void Crash_AfterDeletingBak_LoadsMain()
        {
            Put(Main, FileText("2|main"));
            Put(Tmp, FileText("3|tmp"));
            var store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(store.Data.Gold, Is.EqualTo(2));
        }

        [Test]
        public void Crash_AfterMovingMainToBak_RecoversAndRewrites()
        {
            Put(Bak, FileText("2|bak"));
            Put(Tmp, FileText("3|tmp"));
            var store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
            Assert.That(store.Data.Gold, Is.EqualTo(2));
            Assert.That(store.IsDirty, Is.True);
            Assert.That(store.Flush(), Is.True);
            Assert.That(Read(Main), Is.EqualTo(FileText("2|bak")));
            Assert.That(Read(Bak), Is.EqualTo(FileText("2|bak")));
        }

        [Test]
        public void Crash_DuringVeryFirstWrite_IsNew()
        {
            Put(Tmp, FileText("3|tmp"));
            Assert.That(Store().Load(), Is.EqualTo(SaveLoadStatus.New));
        }

        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("UNICORE 1 1 0000\n1|a")]
        [TestCase("checksum")]
        [TestCase("noseparator")]
        [TestCase("null")]
        [TestCase("invalid")]
        [TestCase("version0")]
        public void BadMain_IsSetAsideAndBackupUsed(string kind)
        {
            string bad = kind;
            if (kind == "checksum")
            {
                bad = FileText("1|a") + "x";
            }
            else if (kind == "noseparator" || kind == "null")
            {
                bad = FileText(kind);
            }
            else if (kind == "invalid")
            {
                bad = FileText("-1|a");
            }
            else if (kind == "version0")
            {
                bad = FileText("1|a", 0);
            }

            Put(Main, bad);
            Put(Bak, FileText("5|bak"));
            var options = Options();
            options.IsValid = data => data.Gold >= 0;
            var store = new SaveStore<TestData>(options);

            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
            Assert.That(store.Data.Gold, Is.EqualTo(5));
            Assert.That(Read(Corrupt(1)), Is.EqualTo(bad));
            Assert.That(File.Exists(Main), Is.False);
            Assert.That(store.Flush(), Is.True);
            Assert.That(Read(Bak), Is.EqualTo(FileText("5|bak")));
            Assert.That(Read(Main), Is.EqualTo(FileText("5|bak")));
        }

        [Test]
        public void BothBad_LostAndKeptAside()
        {
            Put(Main, "bad main");
            Put(Bak, "bad bak");
            var store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Lost));
            Assert.That(store.Data.Name, Is.EqualTo("default"));
            store.MarkDirty();
            store.Flush();
            store.MarkDirty();
            store.Flush();
            Assert.That(Read(Corrupt(1)), Is.EqualTo("bad bak"));
            Assert.That(Read(Corrupt(2)), Is.EqualTo("bad main"));
            Assert.That(Read(Bak), Is.EqualTo(FileText("0|default")));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OnlyOneBadFile_Lost(bool isMain)
        {
            Put(isMain ? Main : Bak, "bad");
            Assert.That(Store().Load(), Is.EqualTo(SaveLoadStatus.Lost));
            Assert.That(Files(), Is.EqualTo(new[] { "game.sav.corrupt-1" }));
        }

        [Test]
        public void CorruptFiles_KeepOnlyNewestThree()
        {
            for (int i = 1; i <= 5; i++)
            {
                Put(Main, "bad " + i);
                Store().Load();
            }

            Assert.That(Files(), Is.EqualTo(new[] { "game.sav.corrupt-1", "game.sav.corrupt-2", "game.sav.corrupt-3" }));
            Assert.That(Read(Corrupt(1)), Is.EqualTo("bad 3"));
            Assert.That(Read(Corrupt(2)), Is.EqualTo("bad 4"));
            Assert.That(Read(Corrupt(3)), Is.EqualTo("bad 5"));
        }

        [Test]
        public void CorruptFiles_GapIsClosedSoNewestIsHighest()
        {
            Put(Corrupt(2), "old");
            Put(Main, "bad");
            Store().Load();
            Assert.That(Read(Corrupt(1)), Is.EqualTo("old"));
            Assert.That(Read(Corrupt(2)), Is.EqualTo("bad"));
        }

        [Test]
        public void CorruptFiles_GapThenFull_DropsOldest()
        {
            Put(Corrupt(1), "oldest");
            Put(Corrupt(3), "middle");
            Put(Main, "bad 1");
            Store().Load();
            Assert.That(Read(Corrupt(3)), Is.EqualTo("bad 1"));
            Put(Main, "bad 2");
            Store().Load();
            Assert.That(Read(Corrupt(1)), Is.EqualTo("middle"));
            Assert.That(Read(Corrupt(2)), Is.EqualTo("bad 1"));
            Assert.That(Read(Corrupt(3)), Is.EqualTo("bad 2"));
        }

        [Test]
        public void Lost_RepeatsUntilASaveSucceeds()
        {
            Put(Main, "bad");
            Assert.That(Store().Load(), Is.EqualTo(SaveLoadStatus.Lost));
            var store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Lost));
            Assert.That(store.Data.Name, Is.EqualTo("default"));
            Assert.That(Store().Load(), Is.EqualTo(SaveLoadStatus.Lost));
            store.MarkDirty();
            Assert.That(store.Flush(), Is.True);
            Assert.That(Store().Load(), Is.EqualTo(SaveLoadStatus.Loaded));
        }

        [TestCase("UNICORE 2 1 abc\npayload")]
        [TestCase("UNICORE 2")]
        [TestCase("UNICORE 15 something else\r\nx")]
        public void NewerFileFormat_IsTooNew(string text)
        {
            Put(Main, text);
            Put(Bak, FileText("5|bak"));
            var store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.TooNew));
            Assert.That(store.Flush(), Is.False);
            Assert.That(Read(Main), Is.EqualTo(text));
            Assert.That(Files(), Is.EqualTo(new[] { "game.sav", "game.sav.bak" }));
        }

        [TestCase("UNICORE 0 1 abc\nx")]
        [TestCase("UNICORE -2 1 abc\nx")]
        [TestCase("UNICORE two 1 abc\nx")]
        [TestCase("OTHER 2 1 abc\nx")]
        public void BadFileFormatNumber_IsBad(string text)
        {
            Put(Main, text);
            Put(Bak, FileText("5|bak"));
            Assert.That(Store().Load(), Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
            Assert.That(Read(Corrupt(1)), Is.EqualTo(text));
        }

        [TestCase("valid", "MarkDirty")]
        [TestCase("valid", "Flush")]
        [TestCase("valid", "Load")]
        [TestCase("migration", "MarkDirty")]
        [TestCase("deserialize", "Flush")]
        [TestCase("swallowed", "MarkDirty")]
        public void CallingStoreDuringLoad_ThrowsAndRenamesNothing(string from, string call)
        {
            Put(Main, FileText("1|main"));
            Put(Bak, FileText("2|bak"));
            SaveStore<TestData> store = null;
            Action reenter = () =>
            {
                if (call == "MarkDirty")
                {
                    store.MarkDirty();
                }
                else if (call == "Flush")
                {
                    store.Flush();
                }
                else
                {
                    store.Load();
                }
            };

            var options = Options(from == "migration" ? 2 : 1);
            if (from == "migration")
            {
                options.Migrations = new Dictionary<int, Func<string, string>>
                {
                    { 1, text => { reenter(); return text; } }
                };
            }
            else if (from == "deserialize")
            {
                Serializer.OnDeserialize = reenter;
            }
            else
            {
                options.IsValid = data =>
                {
                    try
                    {
                        reenter();
                    }
                    catch (InvalidOperationException) when (from == "swallowed")
                    {
                    }

                    return true;
                };
            }

            store = new SaveStore<TestData>(options);
            Assert.That(() => store.Load(), Throws.InvalidOperationException);
            Assert.That(Files(), Is.EqualTo(new[] { "game.sav", "game.sav.bak" }));
            Assert.That(Read(Main), Is.EqualTo(FileText("1|main")));
            Assert.That(() => store.Flush(), Throws.InvalidOperationException);
        }

        [TestCase("main")]
        [TestCase("bakOnly")]
        [TestCase("bakAfterBadMain")]
        public void TooNew_TouchesNothing(string kind)
        {
            if (kind == "main")
            {
                Put(Main, FileText("9|new", 3));
                Put(Bak, FileText("1|old", 2));
            }
            else
            {
                if (kind == "bakAfterBadMain")
                {
                    Put(Main, "bad");
                }

                Put(Bak, FileText("9|new", 3));
            }

            var before = new Dictionary<string, string>();
            foreach (string name in Files())
            {
                before[name] = Read(Path.Combine(Folder, name));
            }

            var store = Store(2);
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.TooNew));
            Assert.That(store.Data.Name, Is.EqualTo("default"));
            store.MarkDirty();
            store.Tick(0);
            store.Tick(100);
            Assert.That(store.Flush(), Is.False);
            Assert.That(store.LastError, Is.InstanceOf<InvalidOperationException>());

            Assert.That(Files(), Is.EquivalentTo(before.Keys));
            foreach (var pair in before)
            {
                Assert.That(Read(Path.Combine(Folder, pair.Key)), Is.EqualTo(pair.Value));
            }
        }

        [Test]
        public void GoodMain_WithNewerBackup_IsLoaded()
        {
            Put(Main, FileText("1|main"));
            Put(Bak, FileText("2|bak", 9));
            Assert.That(Store().Load(), Is.EqualTo(SaveLoadStatus.Loaded));
        }

        [Test]
        public void NewerVersionWithBadChecksum_IsCorruptNotTooNew()
        {
            Put(Main, FileText("1|a", 9) + "x");
            Put(Bak, FileText("5|bak"));
            Assert.That(Store().Load(), Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
        }

        [Test]
        public void OldVersion_MigratedStepByStepAndRewritten()
        {
            Put(Main, FileText("1|a", 1));
            var options = Options(3);
            options.Migrations = new Dictionary<int, Func<string, string>>
            {
                { 1, text => text + "-v2" },
                { 2, text => text + "-v3" }
            };
            var store = new SaveStore<TestData>(options);
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(store.Data.Name, Is.EqualTo("a-v2-v3"));
            Assert.That(store.IsDirty, Is.True);
            store.Flush();
            Assert.That(Read(Main), Is.EqualTo(FileText("1|a-v2-v3", 3)));
            Assert.That(Read(Bak), Is.EqualTo(FileText("1|a", 1)));
        }

        [Test]
        public void FailedMigration_IsBad()
        {
            Put(Main, FileText("1|a", 1));
            var options = Options(2);
            options.Migrations = new Dictionary<int, Func<string, string>> { { 1, text => throw new FormatException() } };
            var store = new SaveStore<TestData>(options);
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Lost));
            Assert.That(Read(Corrupt(1)), Is.EqualTo(FileText("1|a", 1)));
        }

        [Test]
        public void UnreadableMain_ThrowsAndBlocksWrites()
        {
            Put(Bak, FileText("5|bak"));
            Directory.CreateDirectory(Main);
            var store = Store();
            AssertLoadFails(store);
            Assert.That(Read(Bak), Is.EqualTo(FileText("5|bak")));

            Directory.Delete(Main);
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
            Assert.That(store.Flush(), Is.True);
        }

        [Test]
        public void LockedMain_ThrowsAndRenamesNothing()
        {
            Put(Main, FileText("5|main"));
            var store = Store();
            using (new FileStream(Main, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                AssertLoadFails(store);
            }

            Assert.That(Files(), Is.EqualTo(new[] { "game.sav" }));
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
        }

        [Test]
        public void UnreadableBackup_WithBadMain_RenamesNothing()
        {
            Put(Main, "bad");
            Directory.CreateDirectory(Bak);
            AssertLoadFails(Store());
            Assert.That(Files(), Is.EqualTo(new[] { "game.sav" }));
        }

        [Test]
        public void FailedReload_BlocksWrites()
        {
            var store = Store();
            store.Load();
            Directory.CreateDirectory(Main);
            AssertLoadFails(store);
        }

        private void AssertLoadFails(SaveStore<TestData> store)
        {
            Assert.That(() => store.Load(), Throws.InstanceOf<IOException>().Or.InstanceOf<UnauthorizedAccessException>());
            Assert.That(() => store.MarkDirty(), Throws.InvalidOperationException);
            Assert.That(() => store.Flush(), Throws.InvalidOperationException);
            store.Tick(0);
            store.Tick(100);
            Assert.That(File.Exists(Tmp), Is.False);
        }
    }
}
