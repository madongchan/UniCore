using UniCore.UI;
using UnityEngine;
using UnityEngine.UI;

namespace UniCore.Samples
{
    /// <summary>예, 아니요를 묻는 팝업. 상점과 처음부터 버튼이 함께 씁니다.</summary>
    public sealed class ConfirmDialog : MonoBehaviour
    {
        [SerializeField] private PopupStack _stack;
        [SerializeField] private Popup _popup;
        [SerializeField] private Text _question;
        [SerializeField] private PressButton _yes;
        [SerializeField] private PressButton _no;

        private void Awake()
        {
            _yes.onClick.AddListener(_popup.Confirm);
            _no.onClick.AddListener(_popup.Close);
        }

        /// <summary>"예"를 누르면 true. 아니요, 뒤로 가기는 false입니다.</summary>
        public Awaitable<bool> AskAsync(string question)
        {
            _question.text = question;
            return _stack.OpenForResultAsync(_popup);
        }
    }
}
