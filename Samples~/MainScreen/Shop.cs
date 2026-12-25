using System;
using UniCore.Formatting;
using UniCore.UI;
using UnityEngine;
using UnityEngine.UI;

namespace UniCore.Samples
{
    /// <summary>상점 팝업. 살지 묻는 팝업의 답을 기다렸다가 삽니다.</summary>
    public sealed class Shop : MonoBehaviour
    {
        [SerializeField] private MainScreen _main;
        [SerializeField] private PopupStack _stack;
        [SerializeField] private Popup _shop;
        [SerializeField] private Popup _confirm;
        [SerializeField] private Text _owned;
        [SerializeField] private Text _question;
        [SerializeField] private PressButton _openShop;
        [SerializeField] private PressButton _buyCarrot;
        [SerializeField] private PressButton _buySeed;
        [SerializeField] private PressButton _close;
        [SerializeField] private PressButton _yes;
        [SerializeField] private PressButton _no;

        private void Awake()
        {
            _openShop.onClick.AddListener(Open);
            _buyCarrot.onClick.AddListener(() => Buy("당근", 300, () => _main.Data.carrots++));
            _buySeed.onClick.AddListener(() => Buy("해바라기씨", 1200, () => _main.Data.seeds++));
            _close.onClick.AddListener(_shop.Close);
            _yes.onClick.AddListener(_confirm.Confirm);
            _no.onClick.AddListener(_confirm.Close);
        }

        private void Open()
        {
            RefreshOwned();
            _stack.Open(_shop);
        }

        private async void Buy(string item, long price, Action receive)
        {
            // 받침에 따라 "당근을", "해바라기씨를"로 붙습니다.
            _question.text = $"{KoreanParticle.Attach(item, ParticlePair.Object)} 코인 {price}개에 살까요?";
            bool isYes = await _stack.OpenForResultAsync(_confirm);
            // 기다리는 동안 씬이 바뀌어 없어졌을 수 있습니다.
            if (this == null || !isYes)
            {
                return;
            }

            // 먼저 받아 두어야 값을 치를 때 함께 저장됩니다.
            if (_main.Data.coins < price)
            {
                _main.Say("코인이 모자랍니다.");
                _shop.Close();
                return;
            }

            receive();
            _main.TryChangeCoins(-price);
            RefreshOwned();
        }

        private void RefreshOwned()
        {
            _owned.text = $"가진 당근 {_main.Data.carrots}개, 해바라기씨 {_main.Data.seeds}개";
        }
    }
}
