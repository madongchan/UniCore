namespace UniCore.UI
{
    // 기본 OnDestroy를 가려 스택에서 빠지지 않은 채 없어지게 합니다.
    internal sealed class UnreleasedPopup : Popup
    {
        private new void OnDestroy()
        {
        }
    }
}
