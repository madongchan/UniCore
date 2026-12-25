using System.IO;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    /// <summary>쓰기의 두 번째 이름 바꾸기 전에 앱이 죽은 경우입니다.</summary>
    public class SaveStoreInterruptedWriteTests : SaveStoreTestBase
    {
        [TestCase(true)]
        [TestCase(false)]
        public void MainMissing_CompleteTmp_IsTheNewestSave(bool hasBackup)
        {
            Put(Tmp, FileText("9|newest"));
            if (hasBackup)
            {
                Put(Bak, FileText("1|old"));
            }

            SaveStore<TestData> store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
            Assert.That(store.Data.Name, Is.EqualTo("newest"));
            Assert.That(Read(Main), Is.EqualTo(FileText("9|newest")));
            Assert.That(File.Exists(Tmp), Is.False);
        }

        [Test]
        public void MainMissing_CompleteTmpTheGameRejects_IsKept()
        {
            Put(Tmp, FileText("no separator"));
            SaveStore<TestData> store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.Unreadable));
            Assert.That(Read(Main), Is.EqualTo(FileText("no separator")));
        }

        [Test]
        public void MainMissing_HalfWrittenTmp_LoadsBackup()
        {
            Put(Tmp, "UNICORE 1 1 ab");
            Put(Bak, FileText("1|old"));
            SaveStore<TestData> store = Store();
            Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.RecoveredFromBackup));
            Assert.That(store.Data.Name, Is.EqualTo("old"));
        }
    }
}
