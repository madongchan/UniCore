using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Tests.Save
{
    public abstract class SaveStoreTestBase
    {
        protected string Folder;
        protected TestSerializer Serializer;

        protected string Main => Path.Combine(Folder, "game.sav");
        protected string Bak => Main + ".bak";
        protected string Tmp => Main + ".tmp";

        protected string Corrupt(int number) => Main + ".corrupt-" + number.ToString(CultureInfo.InvariantCulture);

        [SetUp]
        public void CreateFolder()
        {
            Folder = Path.Combine(Path.GetTempPath(), "unicore-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
            Serializer = new TestSerializer();
        }

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(Folder, true);
        }

        protected SaveOptions<TestData> Options(int version = 1)
        {
            var migrations = new Dictionary<int, Func<string, string>>();
            for (int i = 1; i < version; i++)
            {
                migrations[i] = text => text;
            }

            return new SaveOptions<TestData>
            {
                Folder = Folder,
                FileName = "game.sav",
                Version = version,
                Serializer = Serializer,
                CreateDefault = () => new TestData { Name = "default" },
                Migrations = migrations
            };
        }

        protected SaveStore<TestData> Store(int version = 1) => new SaveStore<TestData>(Options(version));

        protected static string FileText(string payload, int version = 1)
        {
            using (var sha = SHA256.Create())
            {
                var hex = new StringBuilder();
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
                {
                    hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                }

                return "UNICORE 1 " + version.ToString(CultureInfo.InvariantCulture) + " " + hex + "\n" + payload;
            }
        }

        protected static void Put(string path, string text) => File.WriteAllBytes(path, Encoding.UTF8.GetBytes(text));

        protected static string Read(string path) => Encoding.UTF8.GetString(File.ReadAllBytes(path));

        protected string[] Files()
        {
            var names = new List<string>();
            foreach (string path in Directory.GetFiles(Folder))
            {
                names.Add(Path.GetFileName(path));
            }

            names.Sort(StringComparer.Ordinal);
            return names.ToArray();
        }
    }
}
