using System;
using System.Collections.Concurrent;
using System.Threading;
using UnityEngine;

namespace UniCore.Ads
{
    /// <summary>
    /// 광고 SDK를 붙일 때 상속하는 보상형 광고. 결과를 한 번만 정하고, 닫힌 뒤의 대기 시간도 스스로 잽니다.
    /// 상속한 클래스는 Load, IsReady, ShowAd를 만들고 SDK 알림을 Notify 메서드로 넘깁니다.
    /// Notify 메서드는 어느 스레드에서 불러도 됩니다. 다른 스레드의 알림은 다음 Update에서 메인 스레드로 옮겨 순서대로 적용합니다.
    /// </summary>
    public abstract class RewardedAdBehaviour : MonoBehaviour, IRewardedAd
    {
        private static readonly Action<RewardedAdSettlement> Earn = ad => ad.OnRewardEarned();
        private static readonly Action<RewardedAdSettlement> Close = ad => ad.OnClosed(Time.realtimeSinceStartupAsDouble);
        private static readonly Action<RewardedAdSettlement> Fail = ad => ad.OnFailed();

        // 알림마다 부른 때의 광고를 함께 담아, 그 사이에 다시 보여 준 광고에는 적용하지 않습니다.
        private readonly ConcurrentQueue<(RewardedAdSettlement, Action<RewardedAdSettlement>)> _queued =
            new ConcurrentQueue<(RewardedAdSettlement, Action<RewardedAdSettlement>)>();

        private volatile RewardedAdSettlement _showing;
        private int _mainThreadId;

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
            Notify(Earn);
        }

        /// <summary>광고가 닫혔을 때 부릅니다. 보상이 아직이면 1초 더 기다립니다.</summary>
        protected void NotifyClosed()
        {
            Notify(Close);
        }

        /// <summary>광고 표시가 실패했을 때 부릅니다.</summary>
        protected void NotifyFailed()
        {
            Notify(Fail);
        }

        /// <summary>보여 주는 중에 없어지면 결과를 확정해, 광고를 기다리던 게임이 멈춘 채 남지 않게 합니다. 재정의하면 먼저 부르세요.</summary>
        protected virtual void OnDestroy()
        {
            ApplyQueued();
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
            _mainThreadId = Thread.CurrentThread.ManagedThreadId;
            _showing = settlement;

            try
            {
                ShowAd();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                ApplyQueued();
                settlement.OnFailed();
            }
        }

        private void Notify(Action<RewardedAdSettlement> notice)
        {
            RewardedAdSettlement showing = _showing;
            if (showing == null)
            {
                return;
            }

            if (Thread.CurrentThread.ManagedThreadId != _mainThreadId)
            {
                _queued.Enqueue((showing, notice));
                return;
            }

            ApplyQueued();
            notice(showing);
        }

        private void ApplyQueued()
        {
            while (_queued.TryDequeue(out (RewardedAdSettlement Ad, Action<RewardedAdSettlement> Notice) queued))
            {
                try
                {
                    queued.Notice(queued.Ad);
                }
                catch (Exception exception)
                {
                    // 넘겨받을 호출자가 없고, 남은 알림은 마저 적용해야 합니다.
                    Debug.LogException(exception, this);
                }
            }
        }

        // timeScale이 0이어도 흘러야 하므로 실제 시간을 씁니다.
        private void Update()
        {
            ApplyQueued();
            _showing?.Tick(Time.realtimeSinceStartupAsDouble);
        }
    }
}
