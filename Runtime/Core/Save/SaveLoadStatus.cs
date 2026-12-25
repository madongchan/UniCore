namespace UniCore.Save
{
    /// <summary>불러오기 결과.</summary>
    public enum SaveLoadStatus
    {
        New,
        Loaded,
        RecoveredFromBackup,
        Lost,
        TooNew
    }
}
