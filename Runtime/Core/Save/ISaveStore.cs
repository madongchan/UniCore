namespace UniCore.Save
{
    /// <summary>데이터 종류와 상관없이 저장 시점을 다루는 저장소.</summary>
    public interface ISaveStore
    {
        /// <summary>아직 파일에 쓰지 않은 변경이 있는지 알려 줍니다.</summary>
        bool IsDirty { get; }

        /// <summary>때가 됐으면 씁니다. 매 프레임 지금 시각(초)을 넣어 부릅니다.</summary>
        void Tick(double now);

        /// <summary>변경을 바로 씁니다. 저장 안 된 것이 없으면 true입니다.</summary>
        bool Flush();
    }
}
