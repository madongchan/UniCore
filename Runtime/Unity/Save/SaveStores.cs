using System;
using UnityEngine;

namespace UniCore.Save
{
    /// <summary>흔히 쓰는 설정으로 <see cref="SaveStore{T}"/>를 만듭니다.</summary>
    public static class SaveStores
    {
        /// <summary>
        /// Application.persistentDataPath, 버전 1, JsonUtility, new T()로 만듭니다. 다른 값은 configure에서 바꿉니다.
        /// Load는 부르지 않습니다. 모든 값을 직접 정하려면 SaveStore 생성자를 쓰세요.
        /// </summary>
        public static SaveStore<T> Create<T>(string fileName, Action<SaveOptions<T>> configure = null) where T : class, new()
        {
            var options = new SaveOptions<T>
            {
                Folder = Application.persistentDataPath,
                FileName = fileName,
                Version = 1,
                Serializer = new JsonUtilitySerializer<T>(),
                CreateDefault = () => new T()
            };
            configure?.Invoke(options);
            return new SaveStore<T>(options);
        }
    }
}
