namespace UniCore.Pooling
{
    /// <summary>풀에서 꺼내고 돌려받을 때 알림을 받습니다. T와 같은 게임 오브젝트의 컴포넌트에 붙이세요.</summary>
    public interface IPoolable
    {
        void OnTaken();
        void OnReturned();
    }
}
