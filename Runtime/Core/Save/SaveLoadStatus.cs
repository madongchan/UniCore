namespace UniCore.Save
{
    /// <summary>불러오기 결과.</summary>
    public enum SaveLoadStatus
    {
        /// <summary>저장이 없어 기본값으로 시작합니다.</summary>
        New,

        /// <summary>저장을 불러왔습니다.</summary>
        Loaded,

        /// <summary>본 파일이 없거나 깨져 직전 저장(백업)을 불러왔습니다.</summary>
        RecoveredFromBackup,

        /// <summary>저장 흔적은 있지만 쓸 수 있는 파일이 없어 기본값으로 시작합니다.</summary>
        Lost,

        /// <summary>더 새 버전의 저장입니다. Data는 기본값이고 아무것도 쓰지 않습니다.</summary>
        TooNew,

        /// <summary>
        /// 검사값은 맞지만 게임 코드(Migrations, Deserialize, IsValid)가 데이터로 바꾸지 못했습니다.
        /// 파일은 그대로 두고 아무것도 쓰지 않습니다. 고친 버전에서 다시 읽을 수 있습니다. Data는 기본값입니다.
        /// </summary>
        Unreadable
    }
}
