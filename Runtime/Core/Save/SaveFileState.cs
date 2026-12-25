namespace UniCore.Save
{
    /// <summary>저장 파일 하나를 읽어 본 결과.</summary>
    internal enum SaveFileState
    {
        Missing,
        Good,
        TooNew,
        Bad,

        /// <summary>검사값은 맞지만 게임 코드가 데이터로 바꾸지 못했습니다. 파일은 멀쩡합니다.</summary>
        Rejected
    }
}
