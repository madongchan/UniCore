using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    /// <summary>파일 작업을 하나씩 실패시키고, 그 자리에서 앱이 죽은 경우까지 다시 불러 봅니다.</summary>
    public class SaveStoreFaultTests : SaveStoreTestBase
    {
        private string CrashFolder => Folder + "-crash";

        [TearDown]
        public void DeleteCrashFolder()
        {
            if (Directory.Exists(CrashFolder))
            {
                Directory.Delete(CrashFolder, true);
            }
        }

        [Test]
        public void AFailingStep_NeverLosesMixesOrAppliesARefusedSave(
            [Values("write", "replace", "import", "delete")] string operation,
            [Values("mainAndBackup", "backupOnly", "mainOnly", "none")] string start)
        {
            for (int step = 1; ; step++)
            {
                Prepare(start);
                SaveStore<TestData> store = Store();
                store.Load();
                string old = store.Data.Name;
                Dictionary<string, string> before = Snapshot();
                int steps = 0;
                bool fired = false;
                store.BeforeFileStep = path =>
                {
                    if (++steps == step && File.Exists(path))
                    {
                        fired = true;
                        CopyToCrashFolder();
                        throw new IOException("fault");
                    }
                };

                bool done = Run(store, operation);
                store.BeforeFileStep = null;
                if (steps < step)
                {
                    Assert.That(done, Is.True, "no fault");
                    return;
                }

                if (fired)
                {
                    Verify(store, operation, done, old, before, step);
                }
            }
        }

        private void Verify(
            SaveStore<TestData> store, string operation, bool done, string old, Dictionary<string, string> before,
            int step)
        {
            string at = "step " + step;
            string next = operation == "delete" ? "default" : "new";
            SaveOptions<TestData> crashed = Options();
            crashed.Folder = CrashFolder;
            var afterCrash = new SaveStore<TestData>(crashed);
            afterCrash.Load();
            Assert.That(afterCrash.Data.Name, Is.EqualTo(old).Or.EqualTo(next), at + " crash");

            if (!done && operation != "delete")
            {
                Assert.That(Snapshot(), Is.EqualTo(before), at);
            }

            SaveStore<TestData> reloaded = Store();
            reloaded.Load();
            Assert.That(reloaded.Data.Name, Is.EqualTo(done ? next : old), at);

            if (done)
            {
                return;
            }

            Assert.That(Run(store, operation), Is.True, at + " retry");
            reloaded = Store();
            reloaded.Load();
            Assert.That(reloaded.Data.Name, Is.EqualTo(next), at + " retry");
        }

        private static bool Run(SaveStore<TestData> store, string operation)
        {
            var data = new TestData { Name = "new" };
            switch (operation)
            {
                case "write":
                    store.Data.Name = "new";
                    store.MarkDirty();
                    return store.Flush();
                case "replace":
                    store.Replace(data);
                    return store.Flush();
                case "import":
                    bool imported = store.TryImport(Encoding.UTF8.GetBytes(FileText("1|new")), out _);

                    // 실패한 가져오기는 예전 데이터를 다시 쓸 것으로 남깁니다. 여기서는 파일만 봅니다.
                    return imported;
                default:
                    return store.TryDelete();
            }
        }

        private void Prepare(string start)
        {
            foreach (string path in Directory.GetFiles(Folder))
            {
                File.Delete(path);
            }

            if (start == "mainAndBackup" || start == "mainOnly")
            {
                Put(Main, FileText("2|second"));
            }

            if (start == "mainAndBackup" || start == "backupOnly")
            {
                Put(Bak, FileText("1|first"));
            }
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

        private void CopyToCrashFolder()
        {
            if (Directory.Exists(CrashFolder))
            {
                Directory.Delete(CrashFolder, true);
            }

            Directory.CreateDirectory(CrashFolder);
            foreach (string path in Directory.GetFiles(Folder))
            {
                string copy = Path.Combine(CrashFolder, Path.GetFileName(path));
                using (var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (FileStream target = File.Create(copy))
                {
                    source.CopyTo(target);
                }
            }
        }
    }
}
