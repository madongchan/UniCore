using UnityEngine;

namespace UniCore.Save
{
    /// <summary>JsonUtility를 쓰는 직렬화기. JsonUtility가 다루는 필드만 저장됩니다.</summary>
    public sealed class JsonUtilitySerializer<T> : ISaveSerializer<T>
    {
        public string Serialize(T data)
        {
            return JsonUtility.ToJson(data);
        }

        public T Deserialize(string text)
        {
            return JsonUtility.FromJson<T>(text);
        }
    }
}
