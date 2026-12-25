namespace UniCore.Save
{
    /// <summary>저장 데이터와 글자 사이를 바꿉니다.</summary>
    public interface ISaveSerializer<T>
    {
        /// <summary>데이터를 파일에 쓸 글자로 바꿉니다.</summary>
        string Serialize(T data);

        /// <summary>글자를 데이터로 바꿉니다. null이나 예외면 읽지 못한 저장(Unreadable)으로 보고 파일을 그대로 둡니다.</summary>
        T Deserialize(string text);
    }
}
