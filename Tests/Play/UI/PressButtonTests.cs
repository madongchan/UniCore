using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace UniCore.UI
{
    public class PressButtonTests
    {
        private PressButton _button;
        private int _clicks;

        [SetUp]
        public void SetUp()
        {
            _button = new GameObject("Button", typeof(RectTransform)).AddComponent<PressButton>();
            _button.transform.localScale = new Vector3(2f, 2f, 2f);
            _clicks = 0;
            _button.onClick.AddListener(() => _clicks++);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            UnityEngine.Object.DestroyImmediate(_button.gameObject);
        }

        private static PointerEventData Pointer()
        {
            return new PointerEventData(null) { button = PointerEventData.InputButton.Left };
        }

        private float Scale => _button.transform.localScale.x;

        [Test]
        public void Defaults_AndInvalidValues()
        {
            Assert.AreEqual(0.94f, _button.PressedScale);
            Assert.AreEqual(0.08f, _button.ScaleSeconds);
            Assert.AreEqual(0.3f, _button.RepeatBlockSeconds);
            Assert.Throws<ArgumentOutOfRangeException>(() => _button.PressedScale = -1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => _button.ScaleSeconds = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => _button.RepeatBlockSeconds = -1f);
        }

        [TestCase("_pressedScale")]
        [TestCase("_scaleSeconds")]
        [TestCase("_repeatBlockSeconds")]
        public void SerializedValue_HasMinimumZero(string name)
        {
            var field = typeof(PressButton).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            var min = (MinAttribute)Attribute.GetCustomAttribute(field, typeof(MinAttribute));

            Assert.IsNotNull(min);
            Assert.AreEqual(0f, min.min);
        }

        [UnityTest]
        public IEnumerator Click_InsideBlockTime_IgnoredByUnscaledTime()
        {
            Time.timeScale = 0f;
            _button.OnPointerClick(Pointer());
            _button.OnPointerClick(Pointer());
            _button.OnSubmit(new BaseEventData(null));
            Assert.AreEqual(1, _clicks);

            yield return new WaitForSecondsRealtime(0.4f);
            _button.OnSubmit(new BaseEventData(null));
            _button.OnPointerClick(Pointer());

            Assert.AreEqual(2, _clicks);
        }

        [Test]
        public void Click_BlockZero_AcceptsAll()
        {
            _button.RepeatBlockSeconds = 0f;

            _button.OnPointerClick(Pointer());
            _button.OnPointerClick(Pointer());

            Assert.AreEqual(2, _clicks);
        }

        [Test]
        public void Click_NotInteractable_DoesNotStartBlock()
        {
            _button.interactable = false;
            _button.OnPointerClick(Pointer());
            _button.interactable = true;
            _button.OnPointerClick(Pointer());

            Assert.AreEqual(1, _clicks);
        }

        [UnityTest]
        public IEnumerator Press_ScalesThenReturnsOnReleaseAndExit()
        {
            Time.timeScale = 0f;
            _button.OnPointerDown(Pointer());
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(1.88f, Scale, 0.001f);

            _button.OnPointerUp(Pointer());
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(2f, Scale, 0.001f);

            _button.OnPointerDown(Pointer());
            yield return new WaitForSecondsRealtime(0.3f);
            _button.OnPointerExit(Pointer());
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(2f, Scale, 0.001f);
        }

        [UnityTest]
        public IEnumerator Interrupted_Halfway_KeepsOriginalScale()
        {
            _button.ScaleSeconds = 1f;
            _button.OnPointerDown(Pointer());
            yield return new WaitForSecondsRealtime(0.2f);
            _button.OnPointerUp(Pointer());
            yield return null;
            _button.OnPointerDown(Pointer());
            yield return null;
            _button.enabled = false;

            Assert.AreEqual(2f, Scale, 0.0001f);
        }

        [UnityTest]
        public IEnumerator DisableOrNotInteractable_RestoresAtOnce()
        {
            _button.ScaleSeconds = 0f;
            _button.OnPointerDown(Pointer());
            Assert.AreEqual(1.88f, Scale, 0.001f);
            _button.gameObject.SetActive(false);
            Assert.AreEqual(2f, Scale, 0.001f);
            _button.gameObject.SetActive(true);
            yield return null;

            _button.OnPointerDown(Pointer());
            _button.interactable = false;
            Assert.AreEqual(2f, Scale, 0.001f);

            _button.OnPointerDown(Pointer());
            Assert.AreEqual(2f, Scale, 0.001f);
        }

        [UnityTest]
        public IEnumerator Submit_ShowsPressThenReturns()
        {
            Time.timeScale = 0f;
            _button.ScaleSeconds = 0f;

            _button.OnSubmit(new BaseEventData(null));
            Assert.AreEqual(1.88f, Scale, 0.001f);

            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(2f, Scale, 0.001f);
        }

        [UnityTest]
        public IEnumerator Submit_Animated_ReachesPressedScaleThenReturns()
        {
            _button.ScaleSeconds = 0.1f;
            float smallest = Scale;

            _button.OnSubmit(new BaseEventData(null));
            float end = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < end)
            {
                smallest = Mathf.Min(smallest, Scale);
                yield return null;
            }

            Assert.AreEqual(1.88f, smallest, 0.001f);
            Assert.AreEqual(2f, Scale, 0.001f);
        }

        [Test]
        public void Submit_DisabledWhilePressed_RestoresAtOnce()
        {
            _button.ScaleSeconds = 0f;

            _button.OnSubmit(new BaseEventData(null));
            _button.gameObject.SetActive(false);

            Assert.AreEqual(2f, Scale, 0.001f);
        }

        [Test]
        public void Submit_ClickHidesButton_NoPress()
        {
            _button.ScaleSeconds = 0f;
            _button.onClick.AddListener(() => _button.gameObject.SetActive(false));

            _button.OnSubmit(new BaseEventData(null));

            Assert.AreEqual(1, _clicks);
            Assert.AreEqual(2f, Scale, 0.001f);
        }

        [UnityTest]
        public IEnumerator Submit_WhilePointerHeld_StaysPressed()
        {
            _button.ScaleSeconds = 0f;
            _button.OnPointerDown(Pointer());

            _button.OnSubmit(new BaseEventData(null));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(1.88f, Scale, 0.001f);

            _button.OnPointerUp(Pointer());
            Assert.AreEqual(2f, Scale, 0.001f);
        }

        [Test]
        public void Submit_PointerExit_DoesNotCutPulse()
        {
            _button.ScaleSeconds = 0f;
            _button.OnSubmit(new BaseEventData(null));

            _button.OnPointerExit(Pointer());

            Assert.AreEqual(1.88f, Scale, 0.001f);
        }
    }
}
