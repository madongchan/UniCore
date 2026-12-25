using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UniCore.UI;
using UnityEngine;

namespace UniCore
{
    public class MenuNameTests
    {
        private static Type[] Types<T>() => typeof(Popup).Assembly.GetExportedTypes()
            .Where(type => typeof(T).IsAssignableFrom(type) && !type.IsAbstract)
            .ToArray();

        // "UniCore/Sound/Sound Player": 기능 폴더 다음에 띄어 쓴 타입 이름.
        private static string Expected(Type type) =>
            $"UniCore/{type.Namespace.Split('.').Last()}/{Regex.Replace(type.Name, "(?<=[a-z])(?=[A-Z])", " ")}";

        [Test]
        public void Components_HaveEvenMenuNames()
        {
            foreach (Type type in Types<MonoBehaviour>())
            {
                Assert.AreEqual(Expected(type), type.GetCustomAttribute<AddComponentMenu>()?.componentMenu, type.Name);
            }
        }

        [Test]
        public void Assets_HaveEvenMenuNames()
        {
            foreach (Type type in Types<ScriptableObject>().Where(type => !typeof(MonoBehaviour).IsAssignableFrom(type)))
            {
                Assert.AreEqual(Expected(type), type.GetCustomAttribute<CreateAssetMenuAttribute>()?.menuName, type.Name);
            }
        }
    }
}
