using System;
using UniCore.Badges;
using UniCore.Formatting;
using UniCore.Picking;
using UniCore.Save;
using UniCore.Timing;
using UniCore.Transition;
using UniCore.UI;
using UnityEngine;
using UnityEngine.UI;

namespace UniCore.Samples
{
    /// <summary>저장, 차는 하트, 선물과 알림 점, 꺼 둔 시간 보상, 화면 덮기를 한 화면에서 씁니다.</summary>
    public sealed class MainScreen : MonoBehaviour
    {
        private const string FileName = "unicore-sample.sav";
        private const long CoinsPerOfflineSecond = 1;
        private const long GiftCoins = 500;

        [SerializeField] private Text _coins;
        [SerializeField] private Text _hearts;
        [SerializeField] private Text _gift;
        [SerializeField] private Text _message;
        [SerializeField] private GameObject _giftDot;
        [SerializeField] private PressButton _play;
        [SerializeField] private PressButton _openGift;
        [SerializeField] private PressButton _reset;
        [SerializeField] private ScreenTransition _transition;
        [SerializeField] private ConfirmDialog _confirm;

        private readonly RefillTimer _heartTimer = new RefillTimer(capacity: 5, intervalSeconds: 10);
        private readonly RefillTimer _giftTimer = new RefillTimer(capacity: 1, intervalSeconds: 30);
        private readonly OfflineTimer _offlineTimer = new OfflineTimer(maxSeconds: 8 * 60 * 60);
        private readonly RedDotTree _redDots = new RedDotTree("main/gift");
        private readonly WeightedPicker<long> _rewards = new WeightedPicker<long>(
            new long[] { 100, 500, 12000 },
            coins => coins == 100 ? 70 : coins == 500 ? 25 : 5);
        private readonly System.Random _random = new System.Random();

        private SaveStore<SampleData> _store;
        private IDisposable _dotWatch;

        // 화면에 쓴 값. 달라질 때만 글자를 다시 만들어 매 프레임 할당하지 않습니다.
        private (int, int, int, int) _shown;

        public SampleData Data => _store.Data;

        private void Awake()
        {
            _store = SaveStores.Create<SampleData>(FileName);
            SaveLoadStatus status = _store.Load();

            SaveRunner runner = gameObject.AddComponent<SaveRunner>();
            runner.BeforeFlush += RememberLastSeen;
            runner.Add(_store);

            _dotWatch = _redDots.Watch("main/gift", count => _giftDot.SetActive(count > 0));
            _play.onClick.AddListener(Play);
            _openGift.onClick.AddListener(OpenGift);
            _reset.onClick.AddListener(Restart);

            _message.text = Greet(status);
            RefreshCoins();
        }

        private void OnDestroy() => _dotWatch?.Dispose();

        private void Update()
        {
            DateTime now = DateTime.UtcNow;
            int heartsBefore = Data.hearts.Count;
            int giftBefore = Data.gift.Count;
            int heartSeconds = (int)Math.Ceiling(_heartTimer.GetSecondsToNext(ref Data.hearts, now));
            int giftSeconds = (int)Math.Ceiling(_giftTimer.GetSecondsToNext(ref Data.gift, now));
            if (Data.hearts.Count != heartsBefore || Data.gift.Count != giftBefore)
            {
                _store.MarkDirty();
            }

            _redDots.Set("main/gift", Data.gift.Count);

            var values = (Data.hearts.Count, heartSeconds, Data.gift.Count, giftSeconds);
            if (values == _shown)
            {
                return;
            }

            _shown = values;
            _hearts.text = heartSeconds > 0
                ? $"하트 {Data.hearts.Count}/5  ({DurationText.FormatClock(heartSeconds)})"
                : "하트 5/5";
            _gift.text = giftSeconds > 0 ? $"선물 {DurationText.FormatClock(giftSeconds)}" : "선물 받기";
        }

        /// <summary>코인을 쓰거나 얻습니다. 모자라면 false.</summary>
        public bool TryChangeCoins(long amount)
        {
            if (Data.coins + amount < 0)
            {
                return false;
            }

            Data.coins += amount;
            _store.MarkDirty();
            RefreshCoins();
            return true;
        }

        public void Say(string message) => _message.text = message;

        private void Play()
        {
            if (!_heartTimer.TrySpend(ref Data.hearts, 1, DateTime.UtcNow))
            {
                Say("하트가 없습니다. 잠시 기다려 주세요.");
                return;
            }

            long reward = _rewards.Pick(_random);
            TryChangeCoins(reward);
            Say($"모험에서 코인 {Format(reward)}개를 찾았습니다.");
        }

        private void OpenGift()
        {
            if (!_giftTimer.TrySpend(ref Data.gift, 1, DateTime.UtcNow))
            {
                Say("선물은 아직 준비 중입니다.");
                return;
            }

            TryChangeCoins(GiftCoins);
            Say($"선물로 코인 {Format(GiftCoins)}개를 받았습니다.");
        }

        // 지우면 되돌릴 수 없고 더 새 버전의 저장도 사라지므로 먼저 묻습니다.
        // 지우는 것은 화면을 덮은 동안 합니다. 덮여 있는 동안에는 입력도 막힙니다.
        private async void Restart()
        {
            bool isYes = await _confirm.AskAsync("저장을 지우고 처음부터 시작할까요?");
            // 기다리는 동안 씬이 바뀌어 없어졌을 수 있습니다.
            if (this == null || !isYes)
            {
                return;
            }

            await _transition.TryRunAsync(async () =>
            {
                if (!_store.TryDelete())
                {
                    Say("저장을 지우지 못했습니다. 다시 눌러 주세요.");
                    return;
                }

                _shown = default;
                RefreshCoins();
                Say("처음부터 다시 시작합니다.");
                await Awaitable.WaitForSecondsAsync(0.3f);
            });
        }

        private string Greet(SaveLoadStatus status)
        {
            if (status == SaveLoadStatus.TooNew || status == SaveLoadStatus.Unreadable)
            {
                return "저장을 읽지 못해 이번에는 저장하지 않습니다. 게임을 업데이트해 주세요.";
            }

            if (status == SaveLoadStatus.Lost)
            {
                return "저장 파일이 손상되어 처음부터 시작합니다.";
            }

            return GiveOfflineCoins() ?? "어서 오세요!";
        }

        // 백그라운드에서 돌아올 때도 줍니다.
        private void OnApplicationPause(bool paused)
        {
            string message = paused ? null : GiveOfflineCoins();
            if (message != null)
            {
                Say(message);
            }
        }

        // 줄 것이 없으면 null. 준 뒤에는 마지막 시각을 새로 적어 두 번 주지 않습니다.
        private string GiveOfflineCoins()
        {
            OfflineResult away = _offlineTimer.Measure(Data.lastSeenUtcTicks, DateTime.UtcNow);
            long reward = (long)away.ElapsedSeconds * CoinsPerOfflineSecond;
            if (reward <= 0)
            {
                return null;
            }

            TryChangeCoins(reward);
            RememberLastSeen();
            string time = DurationText.FormatLargest(away.ElapsedSeconds, DurationWords.Korean);
            return $"{time} 동안 코인 {Format(reward)}개가 모였습니다.";
        }

        // 일시정지, 포커스 잃음, 종료 직전에 SaveRunner가 부릅니다.
        private void RememberLastSeen()
        {
            Data.lastSeenUtcTicks = DateTime.UtcNow.Ticks;
            _store.MarkDirty();
        }

        private void RefreshCoins() => _coins.text = $"코인 {Format(Data.coins)}";

        private static string Format(long coins) => AmountText.Format(coins, AmountUnits.Korean);
    }
}
