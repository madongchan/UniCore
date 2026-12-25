using UnityEngine;
using UnityEngine.UI;

namespace UniCore.UI
{
    // 화면 전체를 덮고 포인터를 가로채는 캔버스를 코드로 만듭니다.
    internal static class OverlayCanvas
    {
        public static GameObject Create(Transform parent, string name, int sortingOrder, Color color)
        {
            GameObject root = CreateStretched(name, parent, typeof(Canvas), typeof(GraphicRaycaster));
            root.SetActive(false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            CreateStretched("Image", root.transform, typeof(Image)).GetComponent<Image>().color = color;
            return root;
        }

        private static GameObject CreateStretched(string name, Transform parent, params System.Type[] components)
        {
            var item = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)item.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            foreach (System.Type component in components)
            {
                item.AddComponent(component);
            }

            return item;
        }
    }
}
