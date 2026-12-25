using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    /// <summary>본 파일, 백업, 임시 파일의 모든 조합. 검사값이 맞는 파일은 기본값에 덮이지 않습니다.</summary>
    public class SaveStoreFileMatrixTests : SaveStoreTestBase
    {
        private const string Kinds = "none good damaged newer migrationThrows deserializeThrows invalid";

        private static IEnumerable<string> EveryKind => Kinds.Split(' ');

        [Test]
        public void IntactFile_IsNeverReplacedByDefaults(
            [ValueSource(nameof(EveryKind))] string main,
            [ValueSource(nameof(EveryKind))] string backup,
            [ValueSource(nameof(EveryKind))] string temp)
        {
            Write(Main, main, "main");
            Write(Bak, backup, "backup");
            Write(Tmp, temp, "temp");

            // 본 파일, 임시 파일(백업보다 새 것), 백업 순서로 검사값이 맞는 첫 파일이 저장입니다.
            string kind = Intact(main) ? main : Intact(temp) ? temp : Intact(backup) ? backup : null;
            string name = Intact(main) ? "main" : Intact(temp) ? "temp" : "backup";

            SaveStore<TestData> store = MatrixStore();
            SaveLoadStatus status = store.Load();
            string loaded = store.Data.Name;
            store.MarkDirty();
            bool written = store.Flush();

            if (kind == null)
            {
                Assert.That(status, Is.EqualTo(SaveLoadStatus.New).Or.EqualTo(SaveLoadStatus.Lost));
            }
            else if (kind == "good")
            {
                Assert.That(loaded, Is.EqualTo(name));
                SaveStore<TestData> again = MatrixStore();
                again.Load();
                Assert.That(again.Data.Name, Is.EqualTo(name));
            }
            else
            {
                Assert.That(status, Is.EqualTo(kind == "newer" ? SaveLoadStatus.TooNew : SaveLoadStatus.Unreadable));
                Assert.That(written, Is.False);
                string kept = Content(kind, name);
                Assert.That(Files().Select(file => Read(System.IO.Path.Combine(Folder, file))), Has.Member(kept));
                Assert.That(MatrixStore().Load(), Is.EqualTo(status));
            }
        }

        private static bool Intact(string kind) => kind != "none" && kind != "damaged";

        private static string Content(string kind, string name)
        {
            switch (kind)
            {
                case "newer":
                    return FileText("1|" + name, 9);
                case "migrationThrows":
                    return FileText("1|" + name + "-migrationThrows");
                case "deserializeThrows":
                    return FileText(name);
                case "invalid":
                    return FileText("1|" + name + "-invalid");
                case "damaged":
                    return FileText("1|" + name) + "x";
                default:
                    return FileText("1|" + name);
            }
        }

        private static void Write(string path, string kind, string name)
        {
            if (kind != "none")
            {
                Put(path, Content(kind, name));
            }
        }

        private SaveStore<TestData> MatrixStore()
        {
            SaveOptions<TestData> options = Options(2);
            options.Migrations = new Dictionary<int, Func<string, string>>
            {
                { 1, text => text.EndsWith("-migrationThrows") ? throw new FormatException() : text }
            };
            options.IsValid = data => !data.Name.EndsWith("-invalid");
            return new SaveStore<TestData>(options);
        }
    }
}
