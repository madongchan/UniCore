namespace UniCore.Save
{
    /// <summary>데이터 종류와 상관없이 저장 시점을 다루는 저장소.</summary>
    public interface ISaveStore
    {
        bool IsDirty { get; }
        void Tick(double now);
        bool Flush();
    }
}
