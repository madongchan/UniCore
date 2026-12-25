namespace UniCore.Save
{
    /// <summary><see cref="SaveStore{T}.TryImport"/>의 결과. Imported가 아니면 파일과 Data가 그대로입니다.</summary>
    public enum SaveImportResult
    {
        /// <summary>가져와서 저장했습니다.</summary>
        Imported,

        /// <summary>저장 파일이 아니거나 내용이 깨졌습니다.</summary>
        Damaged,

        /// <summary>더 새 버전에서 만든 저장입니다. 앱 업데이트를 안내하세요.</summary>
        TooNew,

        /// <summary>검사값은 맞지만 게임 코드가 데이터로 바꾸지 못했습니다. 원인은 ImportError에 있습니다.</summary>
        Unreadable,

        /// <summary>지금 저장이 TooNew나 Unreadable이라 덮어쓰지 않았습니다.</summary>
        ReadOnly,

        /// <summary>파일에 쓰지 못했습니다. 원인은 LastError에 있습니다.</summary>
        WriteFailed
    }
}
