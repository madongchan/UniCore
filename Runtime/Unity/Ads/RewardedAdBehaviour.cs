using System;
using UnityEngine;

namespace UniCore.Ads
{
    /// <summary>
    /// 광고 SDK를 붙일 때 상속하는 보상형 광고. 결과를 한 번만 정하고, 닫힌 뒤의 대기 시간도 스스로 잽니다.
    /// 상속한 클래스는 Load, IsReady, ShowAd를 만들고 SDK 알림을 Notify 메서드로 넘깁니다.
    /// Notify 메서드는 메인 스레드에서 부르세요. SDK가 다른 스레드로 알려 주면 옮겨서 부릅니다.
    /// </summary>
    public abstract class RewardedAdBehaviour : MonoBehaviour, IRewardedAd
    {
        private RewardedAdSettlement _showing;

        /// <summary>지금 보여 줄 광고가 준비됐는지 알려 줍니다.</summary>
        public abstract bool IsReady { get; }

        /// <summary>광고를 보여 주는 중이라 결과가 아직인지 알려 줍니다.</summary>
        public bool IsShowing => _showing != null;

        /// <summary>다음에 보여 줄 광고를 불러옵니다.</summary>
        public abstract void Load();

        /// <summary>
        /// 준비가 안 됐거나 이미 보여 주는 중이면 false이며 콜백은 불리지 않습니다.
        /// ShowAd가 예외를 던지면 콘솔에 남기고 Failed로 알립니다.
        /// 이 컴포넌트가 꺼져 있으면 대기 시간을 잴 수 없어 InvalidOperationException.
        /// </summary>
        public bool TryShow(Action<AdOutcome> onSettled)
        {
            if (!isActiveAndEnabled)
            {
                throw new InvalidOperationException($"'{name}'의 {GetType().Name}이(가) 꺼져 있습니다. 게임 오브젝트와 컴포넌트를 켜 두세요.");
            }

            if (!IsReady || IsShowing)
            {
                return false;
            }

            Show(onSettled);
            return true;
        }

        /// <summary>SDK 광고를 띄웁니다. TryShow가 부릅니다.</summary>
        protected abstract void ShowAd();

        /// <summary>SDK가 보상 조건을 채웠다고 알릴 때 부릅니다.</summary>
        protected void NotifyRewardEarned()
        {
            _showing?.OnRewardEarned();
        }

        /// <summary>광고가 닫혔을 때 부릅니다. 보상이 아직이면 1초 더 기다립니다.</summary>
        protected void NotifyClosed()
        {
            _showing?.OnClosed(Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>광고 표시가 실패했을 때 부릅니다.</summary>
        protected void NotifyFailed()
        {
            _showing?.OnFailed();
        }

        /// <summary>보여 주는 중에 없어지면 결과를 확정해, 광고를 기다리던 게임이 멈춘 채 남지 않게 합니다. 재정의하면 먼저 부르세요.</summary>
        protected virtual void OnDestroy()
        {
            _showing?.OnFailed();
        }

        private void Show(Action<AdOutcome> onSettled)
        {
            var settlement = new RewardedAdSettlement();
            settlement.Settled += outcome =>
            {
                // 콜백 안에서 다시 보여 줄 수 있게 먼저 끝냅니다.
                _showing = null;
                onSettled?.Invoke(outcome);
            };
            _showing = settlement;

            try
            {
                ShowAd();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                settlement.OnFailed();
            }
        }

        // timeScale이 0이어도 흘러야 하므로 실제 시간을 씁니다.
        private void Update()
        {
            _showing?.Tick(Time.realtimeSinceStartupAsDouble);
        }
    }
}
