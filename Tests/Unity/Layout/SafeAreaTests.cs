using System;
using NUnit.Framework;
using UniCore.Layout;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace UniCore.Unity.Tests.Layout
{
    public class SafeAreaTests
    {
        private static readonly Rect Notched = new Rect(100f, 200f, 800f, 1600f);

        private GameObject _owner;
        private SafeArea _safeArea;
        private RectTransform _rect;

        [SetUp]
        public void SetUp()
        {
            _owner = new GameObject("SafeArea", typeof(RectTransform));
            _safeArea = _owner.AddComponent<SafeArea>();
            _rect = (RectTransform)_owner.transform;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_owner);
        }

        private void AssertAnchors(float minX, float minY, float maxX, float maxY)
        {
            Assert.That(_rect.anchorMin.x, NUnit.Framework.Is.EqualTo(minX).Within(1e-5f));
            Assert.That(_rect.anchorMin.y, NUnit.Framework.Is.EqualTo(minY).Within(1e-5f));
            Assert.That(_rect.anchorMax.x, NUnit.Framework.Is.EqualTo(maxX).Within(1e-5f));
            Assert.That(_rect.anchorMax.y, NUnit.Framework.Is.EqualTo(maxY).Within(1e-5f));
        }

        private void Refresh(Rect area, int width = 1000, int height = 2000, ScreenOrientation orientation = ScreenOrientation.Portrait)
        {
            _safeArea.Refresh(area, width, height, orientation);
        }

        [Test]
        public void CalculateAnchors_AllEdges()
        {
            Assert.That(SafeArea.TryCalculateAnchors(Notched, 1000, 2000, true, true, true, true, out Vector2 min, out Vector2 max), NUnit.Framework.Is.True);
            Assert.That(min, NUnit.Framework.Is.EqualTo(new Vector2(0.1f, 0.1f)));
            Assert.That(max, NUnit.Framework.Is.EqualTo(new Vector2(0.9f, 0.9f)));
        }

        [TestCase(true, false, false, false, 0.1f, 0f, 1f, 1f)]
        [TestCase(false, true, false, false, 0f, 0f, 0.9f, 1f)]
        [TestCase(false, false, true, false, 0f, 0.1f, 1f, 1f)]
        [TestCase(false, false, false, true, 0f, 0f, 1f, 0.9f)]
        public void CalculateAnchors_OneEdge(bool left, bool right, bool bottom, bool top, float minX, float minY, float maxX, float maxY)
        {
            SafeArea.TryCalculateAnchors(Notched, 1000, 2000, left, right, bottom, top, out Vector2 min, out Vector2 max);
            Assert.That(min, NUnit.Framework.Is.EqualTo(new Vector2(minX, minY)));
            Assert.That(max, NUnit.Framework.Is.EqualTo(new Vector2(maxX, maxY)));
        }

        [Test]
        public void CalculateAnchors_OutsideScreen_IsClamped()
        {
            SafeArea.TryCalculateAnchors(new Rect(-10f, -10f, 2000f, 3000f), 1000, 2000, true, true, true, true, out Vector2 min, out Vector2 max);
            Assert.That(min, NUnit.Framework.Is.EqualTo(Vector2.zero));
            Assert.That(max, NUnit.Framework.Is.EqualTo(Vector2.one));
        }

        [TestCase(0, 2000)]
        [TestCase(1000, 0)]
        public void ZeroSizeScreen_IsIgnored(int width, int height)
        {
            Refresh(Notched);
            Refresh(new Rect(0f, 0f, 1f, 1f), width, height);
            AssertAnchors(0.1f, 0.1f, 0.9f, 0.9f);
        }

        [Test]
        public void Refresh_ReappliesOnAreaSizeAndOrientationChange()
        {
            Refresh(Notched);
            AssertAnchors(0.1f, 0.1f, 0.9f, 0.9f);

            Refresh(new Rect(0f, 0f, 1000f, 1000f));
            AssertAnchors(0f, 0f, 1f, 0.5f);

            Refresh(new Rect(0f, 0f, 1000f, 1000f), 2000, 1000);
            AssertAnchors(0f, 0f, 0.5f, 1f);
        }

        [Test]
        public void Refresh_OrientationAloneReapplies()
        {
            Refresh(Notched);
            _rect.anchorMin = Vector2.zero;
            _rect.anchorMax = Vector2.one;

            Refresh(Notched);
            AssertAnchors(0f, 0f, 1f, 1f);

            Refresh(Notched, orientation: ScreenOrientation.PortraitUpsideDown);
            AssertAnchors(0.1f, 0.1f, 0.9f, 0.9f);
        }

        [Test]
        public void OnEnable_ReappliesWithoutScreenChange()
        {
            _safeArea.Update();
            Vector2 applied = _rect.anchorMin;
            var moved = new Vector2(0.5f, 0.5f);
            _rect.anchorMin = moved;

            _safeArea.Update();
            Assert.That(_rect.anchorMin, NUnit.Framework.Is.EqualTo(moved));

            _safeArea.OnEnable();
            Assert.That(_rect.anchorMin, NUnit.Framework.Is.EqualTo(applied));
        }

        [Test]
        public void ToggledOffEdge_IsNotApplied()
        {
            var serialized = new SerializedObject(_safeArea);
            serialized.FindProperty("_isBottomApplied").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Refresh(Notched);
            AssertAnchors(0.1f, 0f, 0.9f, 0.9f);
        }

        [Test]
        public void Update_AllocatesNothing()
        {
            _safeArea.Update();
            Assert.That(() => _safeArea.Update(), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Reset_ZeroesOffsets()
        {
            _rect.offsetMin = new Vector2(10f, 20f);
            _rect.offsetMax = new Vector2(30f, 40f);

            _safeArea.Reset();

            Assert.AreEqual(Vector2.zero, _rect.offsetMin);
            Assert.AreEqual(Vector2.zero, _rect.offsetMax);
        }

        [TestCase("_isBottomApplied", "아래를")]
        [TestCase("_isTopApplied", "위를")]
        public void Tooltip_UsesRightParticle(string name, string expected)
        {
            var field = typeof(SafeArea).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            var tooltip = (TooltipAttribute)Attribute.GetCustomAttribute(field, typeof(TooltipAttribute));

            StringAssert.StartsWith(expected, tooltip.tooltip);
        }
    }
}
