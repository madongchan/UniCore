using UnityEngine;

namespace UniCore.Save
{
    /// <summary>
    /// JsonUtility를 쓰는 직렬화기. JsonUtility가 다루는 필드만 저장됩니다.
    /// T는 [Serializable]을 붙인 일반 클래스여야 합니다. List를 바로 넣으면 내용이 사라지고, ScriptableObject는 불러올 수 없습니다.
    /// </summary>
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
