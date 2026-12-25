using System;
using System.Collections.Generic;

namespace UniCore.Save
{
    /// <summary><see cref="SaveStore{T}"/>의 설정.</summary>
    public sealed class SaveOptions<T> where T : class
    {
        public string Folder { get; set; }
        public string FileName { get; set; }
        public int Version { get; set; }
        public ISaveSerializer<T> Serializer { get; set; }
        public Func<T> CreateDefault { get; set; }

        /// <summary>키 n의 함수는 버전 n 글자를 버전 n+1 글자로 바꿉니다.</summary>
        public IReadOnlyDictionary<int, Func<string, string>> Migrations { get; set; }

        /// <summary>
        /// 불러올 때와 쓰기 직전에 검사합니다. false거나 예외면 불러올 때는 깨진 파일로 보고, 쓸 때는 쓰지 않습니다.
        /// </summary>
        public Func<T, bool> IsValid { get; set; }
        public double DelaySeconds { get; set; } = 1;
    }
}
