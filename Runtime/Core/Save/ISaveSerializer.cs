namespace UniCore.Save
{
    /// <summary>저장 데이터와 글자 사이를 바꿉니다.</summary>
    public interface ISaveSerializer<T>
    {
        string Serialize(T data);
        T Deserialize(string text);
    }
}
