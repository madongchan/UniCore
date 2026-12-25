using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UniCore.Save;

namespace UniCore.Unity.Tests
{
    public class JsonUtilitySerializerTests
    {
        [TestCase("tr-TR")]
        [TestCase("ar-SA")]
        public void SaveStore_RoundTripsKoreanText(string culture)
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            string folder = Path.Combine(Path.GetTempPath(), "unicore-" + Guid.NewGuid().ToString("N"));
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(culture);
                var options = new SaveOptions<JsonData>
                {
                    Folder = folder,
                    FileName = "game.sav",
                    Version = 1,
                    Serializer = new JsonUtilitySerializer<JsonData>(),
                    CreateDefault = () => new JsonData()
                };
                var store = new SaveStore<JsonData>(options);
                Assert.That(store.Load(), Is.EqualTo(SaveLoadStatus.New));
                store.Data.name = "햄스터";
                store.Data.gold = 1234.5;
                store.MarkDirty();
                Assert.That(store.Flush(), Is.True);

                var again = new SaveStore<JsonData>(options);
                Assert.That(again.Load(), Is.EqualTo(SaveLoadStatus.Loaded));
                Assert.That(again.Data.name, Is.EqualTo("햄스터"));
                Assert.That(again.Data.gold, Is.EqualTo(1234.5));
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }
    }
}
