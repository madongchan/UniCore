using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UniCore.Save;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCore.Unity.Tests
{
    // README와 save.md의 순서: 읽기 결과를 보기 전에 SaveRunner에 맡겨 두면, 지운 뒤의 변경도 저장됩니다.
    public class SaveResetFlowTests
    {
        private const string FileName = "unicore-reset-flow-test.sav";

        [Serializable]
        private class Data
        {
            public int gold;
        }

        private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        [SetUp]
        [TearDown]
        public void DeleteFiles()
        {
            foreach (string suffix in new[] { "", ".bak", ".tmp", ".old" })
            {
                File.Delete(SavePath + suffix);
            }
        }

        [Test]
        public void Unreadable_Reset_Change_IsSavedAfterReload()
        {
            SaveStore<Data> old = SaveStores.Create<Data>(FileName);
            old.Load();
            old.MarkDirty();
            old.Flush();

            var owner = new GameObject("SaveRunner");
            SaveStore<Data> store = SaveStores.Create<Data>(FileName, options => options.IsValid = data => data.gold > 0);
            Assert.AreEqual(SaveLoadStatus.Unreadable, store.Load());
            SaveRunner runner = owner.AddComponent<SaveRunner>();
            runner.Add(store);
            LogAssert.Expect(LogType.Exception, new Regex("IsValid"));
            runner.Update();

            Assert.IsTrue(store.TryDelete());
            store.Data.gold = 7;
            store.MarkDirty();
            runner.OnApplicationQuit();
            UnityEngine.Object.DestroyImmediate(owner);

            SaveStore<Data> reloaded = SaveStores.Create<Data>(FileName);
            Assert.AreEqual(SaveLoadStatus.Loaded, reloaded.Load());
            Assert.AreEqual(7, reloaded.Data.gold);
        }
    }
}
