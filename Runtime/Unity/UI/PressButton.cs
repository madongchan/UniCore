using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UniCore.UI
{
    /// <summary>
    /// 누르는 동안 작아지고, 연달아 누르는 것을 막는 버튼.
    /// 다른 크기 애니메이션이 도는 중에 누르면 그때의 크기를 원래 크기로 보고 되돌립니다.
    /// </summary>
    [AddComponentMenu("UniCore/UI/Press Button")]
    public class PressButton : Button
    {
        [SerializeField, Min(0f)] private float _pressedScale = 0.94f;
        [SerializeField, Min(0f)] private float _scaleSeconds = 0.08f;
        [SerializeField, Min(0f)] private float _repeatBlockSeconds = 0.3f;

        private double _acceptedTime = double.NegativeInfinity;
        private Vector3 _originalScale;
        private bool _isScaled;
        private Coroutine _scaling;

        /// <summary>누른 동안의 크기 배율.</summary>
        public float PressedScale
        {
            get => _pressedScale;
            set => _pressedScale = NotNegative(value);
        }

        /// <summary>크기가 바뀌는 데 걸리는 시간.</summary>
        public float ScaleSeconds
        {
            get => _scaleSeconds;
            set => _scaleSeconds = NotNegative(value);
        }

        /// <summary>누름을 받은 뒤 다음 누름을 무시하는 시간. 0이면 끕니다.</summary>
        public float RepeatBlockSeconds
        {
            get => _repeatBlockSeconds;
            set => _repeatBlockSeconds = NotNegative(value);
        }

        /// <inheritdoc/>
        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && TryAccept())
            {
                base.OnPointerClick(eventData);
            }
        }

        /// <inheritdoc/>
        public override void OnSubmit(BaseEventData eventData)
        {
            if (TryAccept())
            {
                base.OnSubmit(eventData);
            }
        }

        /// <inheritdoc/>
        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (eventData.button != PointerEventData.InputButton.Left || !IsActive() || !IsInteractable())
            {
                return;
            }

            // 돌아가는 중에 다시 누르면 처음 크기를 그대로 둡니다.
            if (!_isScaled)
            {
                _originalScale = transform.localScale;
                _isScaled = true;
            }

            ScaleTo(_originalScale * _pressedScale, false);
        }

        /// <inheritdoc/>
        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                Release();
            }
        }

        /// <inheritdoc/>
        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            Release();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (state == SelectionState.Disabled)
            {
                Restore();
            }
        }

        protected override void OnDisable()
        {
            Restore();
            base.OnDisable();
        }

        private bool TryAccept()
        {
            if (!IsActive() || !IsInteractable())
            {
                return false;
            }

            double now = Time.unscaledTimeAsDouble;
            if (now - _acceptedTime < _repeatBlockSeconds)
            {
                return false;
            }

            _acceptedTime = now;
            return true;
        }

        private void Release()
        {
            if (_isScaled)
            {
                ScaleTo(_originalScale, true);
            }
        }

        private void Restore()
        {
            if (!_isScaled)
            {
                return;
            }

            StopScaling();
            transform.localScale = _originalScale;
            _isScaled = false;
        }

        private void StopScaling()
        {
            if (_scaling != null)
            {
                StopCoroutine(_scaling);
                _scaling = null;
            }
        }

        private void ScaleTo(Vector3 target, bool isReturn)
        {
            StopScaling();
            if (_scaleSeconds > 0f)
            {
                _scaling = StartCoroutine(Scale(target, isReturn));
                return;
            }

            transform.localScale = target;
            _isScaled = !isReturn;
        }

        private IEnumerator Scale(Vector3 target, bool isReturn)
        {
            Vector3 start = transform.localScale;
            float elapsed = 0f;
            while (elapsed < _scaleSeconds)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                transform.localScale = Vector3.Lerp(start, target, elapsed / _scaleSeconds);
            }

            transform.localScale = target;
            _isScaled = !isReturn;
            _scaling = null;
        }

        private static float NotNegative(float value)
        {
            if (!(value >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            return value;
        }
    }
}
