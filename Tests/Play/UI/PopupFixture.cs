using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace UniCore.UI
{
    public abstract class PopupFixture
    {
        protected PopupStack Stack;
        private readonly List<GameObject> _objects = new List<GameObject>();

        [SetUp]
        public void CreateStack()
        {
            Stack = Create("Stack").AddComponent<PopupStack>();
        }

        [TearDown]
        public void DestroyObjects()
        {
            foreach (GameObject item in _objects)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }

            _objects.Clear();
        }

        protected GameObject Create(string name)
        {
            var item = new GameObject(name);
            _objects.Add(item);
            return item;
        }

        protected T NewPopup<T>(string name = "Popup") where T : Popup
        {
            GameObject item = Create(name);
            item.transform.SetParent(Stack.transform);
            item.SetActive(false);
            return item.AddComponent<T>();
        }

        // 끝나지 않으면 멈추지 않고 실패합니다.
        protected static IEnumerator Finish<T>(Awaitable<T> awaitable, List<T> results)
        {
            Awaitable<T>.Awaiter awaiter = awaitable.GetAwaiter();
            for (int frame = 0; frame < 600 && !awaiter.IsCompleted; frame++)
            {
                yield return null;
            }

            Assert.IsTrue(awaiter.IsCompleted, "기다림이 끝나지 않았습니다.");
            results.Add(awaiter.GetResult());
        }
    }
}
