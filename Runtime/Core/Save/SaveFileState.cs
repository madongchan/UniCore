namespace UniCore.Save
{
    /// <summary>저장 파일 하나를 읽어 본 결과.</summary>
    internal enum SaveFileState
    {
        Missing,
        Good,
        TooNew,
        Bad
    }
}
