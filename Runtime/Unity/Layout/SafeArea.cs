using UnityEngine;

namespace UniCore.Layout
{
    /// <summary>
    /// RectTransform의 앵커를 화면의 안전 영역에 맞춥니다. 오프셋은 건드리지 않으므로 0으로 두세요.
    /// 모바일에서 씁니다. 안전 영역이 화면 전체인 환경에서는 화면 전체에 맞춥니다.
    /// </summary>
    [AddComponentMenu("UniCore/Layout/Safe Area")]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        [Tooltip("왼쪽을 안전 영역에 맞춥니다. 끄면 부모의 왼쪽 끝까지 씁니다.")]
        [SerializeField] private bool _isLeftApplied = true;
        [Tooltip("오른쪽을 안전 영역에 맞춥니다. 끄면 부모의 오른쪽 끝까지 씁니다.")]
        [SerializeField] private bool _isRightApplied = true;
        [Tooltip("아래를 안전 영역에 맞춥니다. 끄면 부모의 아래 끝까지 씁니다.")]
        [SerializeField] private bool _isBottomApplied = true;
        [Tooltip("위를 안전 영역에 맞춥니다. 끄면 부모의 위 끝까지 씁니다.")]
        [SerializeField] private bool _isTopApplied = true;

        private bool _isApplied;
        private Rect _area;
        private int _width;
        private int _height;
        private ScreenOrientation _orientation;

        internal static bool TryCalculateAnchors(Rect safeArea, int screenWidth, int screenHeight, bool isLeftApplied, bool isRightApplied, bool isBottomApplied, bool isTopApplied, out Vector2 anchorMin, out Vector2 anchorMax)
        {
            anchorMin = Vector2.zero;
            anchorMax = Vector2.one;
            if (screenWidth <= 0 || screenHeight <= 0)
            {
                return false;
            }

            if (isLeftApplied)
            {
                anchorMin.x = Mathf.Clamp01(safeArea.xMin / screenWidth);
            }

            if (isRightApplied)
            {
                anchorMax.x = Mathf.Clamp01(safeArea.xMax / screenWidth);
            }

            if (isBottomApplied)
            {
                anchorMin.y = Mathf.Clamp01(safeArea.yMin / screenHeight);
            }

            if (isTopApplied)
            {
                anchorMax.y = Mathf.Clamp01(safeArea.yMax / screenHeight);
            }

            return true;
        }

        // Inspector에서 붙일 때 부릅니다. 오프셋이 남아 있으면 안전 영역에서 어긋납니다.
        internal void Reset()
        {
            var rect = (RectTransform)transform;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal void OnEnable()
        {
            _isApplied = false;
            Update();
        }

        internal void OnValidate()
        {
            _isApplied = false;
        }

        internal void Update()
        {
            Refresh(Screen.safeArea, Screen.width, Screen.height, Screen.orientation);
        }

        internal void Refresh(Rect safeArea, int screenWidth, int screenHeight, ScreenOrientation orientation)
        {
            if (_isApplied && safeArea == _area && screenWidth == _width && screenHeight == _height && orientation == _orientation)
            {
                return;
            }

            if (!TryCalculateAnchors(safeArea, screenWidth, screenHeight, _isLeftApplied, _isRightApplied, _isBottomApplied, _isTopApplied, out Vector2 anchorMin, out Vector2 anchorMax))
            {
                return;
            }

            var rect = (RectTransform)transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            _isApplied = true;
            _area = safeArea;
            _width = screenWidth;
            _height = screenHeight;
            _orientation = orientation;
        }
    }
}
