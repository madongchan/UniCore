using System;

namespace UniCore.Save
{
    /// <summary>SaveRunner가 쓰기 실패를 알리려고 읽습니다.</summary>
    internal interface ISaveErrorSource
    {
        Exception LastError { get; }
    }
}
